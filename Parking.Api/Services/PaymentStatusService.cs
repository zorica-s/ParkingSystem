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

    private const int MaxAttempts = 3;

    private readonly IOrderRepository orderRepository;
    private readonly ISessionRepository sessionRepository;
    private readonly IPspClient pspClient;
    private readonly IConfiguration config;
    private readonly ILogger<PaymentStatusService> logger;

    public PaymentStatusService(
        IOrderRepository orderRepository,
        ISessionRepository sessionRepository,
        IPspClient pspClient,
        IConfiguration config,
        ILogger<PaymentStatusService> logger)
    {
        this.orderRepository = orderRepository;
        this.sessionRepository = sessionRepository;
        this.pspClient = pspClient;
        this.config = config;
        this.logger = logger;
    }

    public async Task<PaymentStatusResult> HandleAsync(PaymentStatusRequest request)
    {
        // If another request changes the same order or session at the same moment, nothing is saved here
        // and everything is checked again with fresh data (usually the order is then already PAID).
        for (var attempt = 1; attempt <= MaxAttempts; attempt++)
        {
            var result = await TryHandleAsync(request);
            if (result != null)
            {
                return result.Value;
            }
        }

        throw new InvalidOperationException($"Status of order {request.MerchantOrderId} was not saved after {MaxAttempts} attempts.");
    }

    public async Task CheckPendingAsync()
    {
        // The PSP's message normally arrives in a few seconds, so only older payments are checked.
        var startedBefore = DateTime.UtcNow.AddSeconds(-config.GetValue("PaymentCheck:AfterSeconds", 60));

        foreach (var order in await orderRepository.GetPendingAsync(startedBefore, 50))
        {
            var status = await pspClient.GetStatusAsync(order.MerchantOrderId);

            // null = the PSP is not reachable, CREATED / PENDING = not finished yet: try again next time.
            if (status == null || status.Status is "CREATED" or "PENDING")
            {
                continue;
            }

            // The same code as for the PSP's message. NOT_FOUND = the payment never started, the order becomes FAILED.
            logger.LogInformation("Status check: order {OrderId} is {Status} in the PSP", order.Id, status.Status);
            await HandleAsync(status);
        }
    }

    // Returns null if the changes were not saved because of another request at the same moment.
    private async Task<PaymentStatusResult?> TryHandleAsync(PaymentStatusRequest request)
    {
        // Sessions whose end time has passed are set to EXPIRED first (and written to the history),
        // so the rules below see the real state of the session.
        await sessionRepository.ExpireEndedSessionsAsync();

        var order = await orderRepository.GetByMerchantOrderIdAsync(request.MerchantOrderId);
        if (order == null)
        {
            return PaymentStatusResult.OrderNotFound;
        }

        // An order that is already PAID, FAILED or REFUNDED is not changed again,
        // so the same status sent twice does nothing the second time.
        if (order.Status != OrderStatus.PENDING)
        {
            if (order.Status == OrderStatus.FAILED && request.Status == "SUCCESS")
            {
                // The order was given up, but the payment passed after all.
                SetPaid(order, request);
                return await SaveForRefundAsync(order, "the order was already FAILED") ? PaymentStatusResult.Handled : null;
            }
            return PaymentStatusResult.Handled;
        }

        if (request.Status != "SUCCESS")
        {
            // FAILED or EXPIRED: no session is created and an extended session stays as it was.
            order.Status = OrderStatus.FAILED;
            return await orderRepository.TrySaveAsync() ? PaymentStatusResult.Handled : null;
        }

        SetPaid(order, request);

        // Both return the reason if the money has to be refunded.
        var refundReason = order.Type == OrderType.INITIAL
            ? await StartSessionAsync(order)
            : await ExtendSessionAsync(order);

        // The order, the session and the history are saved together.
        var saved = refundReason == null
            ? await orderRepository.TrySaveAsync()
            : await SaveForRefundAsync(order, refundReason);
        return saved ? PaymentStatusResult.Handled : null;
    }

    private static void SetPaid(ParkingOrder order, PaymentStatusRequest request)
    {
        order.Status = OrderStatus.PAID;
        order.GlobalTransactionId = request.GlobalTransactionId;
        // The time the bank took the money, not the time this message arrived.
        order.PaidAt = request.AcquirerTimestamp ?? DateTime.UtcNow;
    }

    // The order is paid, but the user didn't get the parking. The refund is sent by PaymentCheckJob (SendRefundsAsync).
    private async Task<bool> SaveForRefundAsync(ParkingOrder order, string reason)
    {
        order.Status = OrderStatus.REFUND_PENDING;
        if (!await orderRepository.TrySaveAsync())
        {
            return false;
        }
        logger.LogWarning("Order {OrderId} is paid, refund needed: {Reason}", order.Id, reason);
        return true;
    }

    public async Task SendRefundsAsync()
    {
        foreach (var order in await orderRepository.GetToRefundAsync(50))
        {
            // The PSP and the bank refund an order only once, so it is safe to send the same request again.
            if (await pspClient.RefundAsync(order.MerchantOrderId))
            {
                await orderRepository.MarkRefundedAsync(order.Id);
                logger.LogInformation("Order {OrderId} is refunded", order.Id);
            }
        }
    }

    private async Task<string?> StartSessionAsync(ParkingOrder order)
    {
        if (await sessionRepository.HasActiveSessionAsync(order.VehicleId))
        {
            // Can happen only if two orders for the same vehicle were paid at the same time.
            return "the vehicle already has an active session";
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

        sessionRepository.Add(session);
        sessionRepository.AddHistory(new SessionStatusHistory
        {
            SessionId = session.Id,
            OldStatus = "",
            NewStatus = SessionStatus.ACTIVE.ToString(),
            Note = $"Started after payment {order.GlobalTransactionId}",
            CreatedAt = start
        });
        return null;
    }

    // Rule for an extension (system design 1.5, special case 7):
    // - the session is still ACTIVE: the minutes are added to the end time;
    // - the session expired while the user was paying: the extension is accepted only if the money
    //   was taken at most 10 minutes after the old end time. The minutes are added to the old end time,
    //   so the user gets exactly the time they paid for;
    // - otherwise the session stays as it is and the money has to be refunded.
    // Every case is written to SessionStatusHistory.
    private async Task<string?> ExtendSessionAsync(ParkingOrder order)
    {
        var session = order.Session!;
        var now = DateTime.UtcNow;
        var oldStatus = session.Status;
        var oldEnd = session.EndTime;
        var paidInTime = order.PaidAt <= oldEnd.AddMinutes(ExtensionGraceMinutes);

        string note;
        string? refundReason = null;
        if (oldStatus == SessionStatus.ACTIVE)
        {
            AddMinutes(session, order);
            note = $"Extended by {order.Minutes} min after payment {order.GlobalTransactionId}";
        }
        else if (!paidInTime)
        {
            refundReason = $"extension paid more than {ExtensionGraceMinutes} min after the end of the session";
            note = $"Extension {order.GlobalTransactionId} paid at {order.PaidAt:HH:mm:ss} UTC, too late after the end time {oldEnd:HH:mm:ss}. Not extended, refund needed";
        }
        else if (await sessionRepository.HasActiveSessionAsync(session.VehicleId))
        {
            // Meanwhile the user started a new parking for the same vehicle.
            refundReason = "the vehicle already has a new active session";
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

        sessionRepository.AddHistory(new SessionStatusHistory
        {
            SessionId = session.Id,
            OldStatus = oldStatus.ToString(),
            NewStatus = session.Status.ToString(),
            Note = note,
            CreatedAt = now
        });
        return refundReason;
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
