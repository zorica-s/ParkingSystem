using Parking.Api.Dtos;
using Parking.Api.Entities;
using Parking.Api.Repositories;

namespace Parking.Api.Services;

// Parking session activation and extension
// (specification: the session is activated / extended only after a confirmed payment).
public class PaymentStatusService : IPaymentStatusService
{
    // How long after the end time an extension payment is still accepted.
    // It is the same as the lifetime of the bank payment link (see system design 1.5).
    public const int ExtensionGraceMinutes = 10;

    private readonly IOrderRepository orderRepository;
    private readonly ISessionRepository sessionRepository;
    private readonly ILogger<PaymentStatusService> logger;

    public PaymentStatusService(
        IOrderRepository orderRepository,
        ISessionRepository sessionRepository,
        ILogger<PaymentStatusService> logger)
    {
        this.orderRepository = orderRepository;
        this.sessionRepository = sessionRepository;
        this.logger = logger;
    }

    public async Task<PaymentStatusResult> HandleAsync(PaymentStatusRequest request)
    {
        var order = await orderRepository.GetByMerchantOrderIdAsync(request.MerchantOrderId);
        if (order == null)
        {
            return PaymentStatusResult.OrderNotFound;
        }

        // An order that is already PAID, FAILED or REFUNDED is not changed again,
        // so the same status sent twice does nothing the second time.
        if (order.Status != OrderStatus.PENDING)
        {
            return PaymentStatusResult.Handled;
        }

        if (request.Status != "SUCCESS")
        {
            // FAILED or EXPIRED: no session is created and an extended session stays as it was.
            order.Status = OrderStatus.FAILED;
            await orderRepository.SaveAsync();
            return PaymentStatusResult.Handled;
        }

        // Sessions whose end time has passed are set to EXPIRED first (and written to the history),
        // so the rules below see the real state of the session.
        await sessionRepository.ExpireEndedSessionsAsync();

        order.Status = OrderStatus.PAID;
        order.GlobalTransactionId = request.GlobalTransactionId;
        // The time the bank took the money, not the time this message arrived.
        order.PaidAt = request.AcquirerTimestamp ?? DateTime.UtcNow;

        if (order.Type == OrderType.INITIAL)
        {
            await StartSessionAsync(order);
        }
        else
        {
            await ExtendSessionAsync(order);
        }

        return PaymentStatusResult.Handled;
    }

    private async Task StartSessionAsync(ParkingOrder order)
    {
        if (await sessionRepository.HasActiveSessionAsync(order.VehicleId))
        {
            // Can happen only if two orders for the same vehicle were paid at the same time.
            // The money should be refunded (refund is a KO task), so it is logged for now.
            logger.LogWarning("Order {OrderId} is paid, but vehicle {VehicleId} already has an active session. Refund needed.",
                order.Id, order.VehicleId);
            await orderRepository.SaveAsync();
            return;
        }

        var start = DateTime.UtcNow;
        var end = start.AddMinutes(order.Minutes);
        var session = new ParkingSession
        {
            Id = Guid.NewGuid(),
            UserId = order.UserId,
            VehicleId = order.VehicleId,
            ZoneId = order.ZoneId,
            StartTime = start,
            EndTime = end,
            Status = SessionStatus.ACTIVE,
            ExtensionCount = 0,
            NotifyAt = end.AddMinutes(-order.User!.NotifyMinutesBefore),
            NotificationSent = false
        };
        order.SessionId = session.Id;

        await sessionRepository.AddAsync(session, new SessionStatusHistory
        {
            SessionId = session.Id,
            OldStatus = "",
            NewStatus = SessionStatus.ACTIVE.ToString(),
            Note = $"Started after payment {order.GlobalTransactionId}",
            CreatedAt = start
        });
    }

    // Rule for an extension (system design 1.5, special case 7):
    // - the session is still ACTIVE: the minutes are added to the end time;
    // - the session expired while the user was paying: the extension is accepted only if the money
    //   was taken at most 10 minutes after the old end time. The minutes are added to the old end time,
    //   so the user gets exactly the time they paid for;
    // - otherwise the session stays as it is and the money has to be refunded.
    // Every case is written to SessionStatusHistory.
    private async Task ExtendSessionAsync(ParkingOrder order)
    {
        var session = order.Session!;
        var now = DateTime.UtcNow;
        var oldStatus = session.Status;
        var oldEnd = session.EndTime;
        var paidInTime = order.PaidAt <= oldEnd.AddMinutes(ExtensionGraceMinutes);

        string note;
        if (oldStatus == SessionStatus.ACTIVE)
        {
            AddMinutes(session, order);
            note = $"Extended by {order.Minutes} min after payment {order.GlobalTransactionId}";
        }
        else if (!paidInTime)
        {
            logger.LogWarning("Extension order {OrderId} was paid at {PaidAt}, more than {Grace} min after the end of session {SessionId}. Refund needed.",
                order.Id, order.PaidAt, ExtensionGraceMinutes, session.Id);
            note = $"Extension {order.GlobalTransactionId} paid at {order.PaidAt:HH:mm:ss} UTC, too late after the end time {oldEnd:HH:mm:ss}. Not extended, refund needed";
        }
        else if (await sessionRepository.HasActiveSessionAsync(session.VehicleId))
        {
            // Meanwhile the user started a new parking for the same vehicle.
            logger.LogWarning("Extension order {OrderId} is paid, but vehicle {VehicleId} already has a new active session. Refund needed.",
                order.Id, session.VehicleId);
            note = $"Extension {order.GlobalTransactionId} paid in time, but the vehicle already has a new parking. Not extended, refund needed";
        }
        else
        {
            AddMinutes(session, order);
            // If the confirmation came so late that even the new end time has passed, it stays EXPIRED.
            if (session.EndTime > now)
            {
                session.Status = SessionStatus.ACTIVE;
            }
            note = $"Extension {order.GlobalTransactionId} paid at {order.PaidAt:HH:mm:ss} UTC (within {ExtensionGraceMinutes} min after the end time), confirmed late. Extended by {order.Minutes} min";
        }

        // Saves the history together with the changed session and order.
        await sessionRepository.AddHistoryAsync(new SessionStatusHistory
        {
            SessionId = session.Id,
            OldStatus = oldStatus.ToString(),
            NewStatus = session.Status.ToString(),
            Note = note,
            CreatedAt = now
        });
    }

    private static void AddMinutes(ParkingSession session, ParkingOrder order)
    {
        session.EndTime = session.EndTime.AddMinutes(order.Minutes);
        session.ExtensionCount++;
        // The "parking expires soon" e-mail is planned again for the new end time.
        session.NotifyAt = session.EndTime.AddMinutes(-order.User!.NotifyMinutesBefore);
        session.NotificationSent = false;
    }
}
