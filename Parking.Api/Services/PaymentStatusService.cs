using Parking.Api.Dtos;
using Parking.Api.Entities;
using Parking.Api.Repositories;

namespace Parking.Api.Services;

// Parking session activation (specification: the session is activated only after a confirmed payment).
public class PaymentStatusService : IPaymentStatusService
{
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
            // FAILED or EXPIRED: no session is created.
            order.Status = OrderStatus.FAILED;
            await orderRepository.SaveAsync();
            return PaymentStatusResult.Handled;
        }

        order.Status = OrderStatus.PAID;
        order.GlobalTransactionId = request.GlobalTransactionId;
        order.PaidAt = request.AcquirerTimestamp ?? DateTime.UtcNow;

        // Extension orders are handled in the extension task (KO).
        if (order.Type == OrderType.INITIAL)
        {
            await sessionRepository.ExpireEndedSessionsAsync();

            if (await sessionRepository.HasActiveSessionAsync(order.VehicleId))
            {
                // Can happen only if two orders for the same vehicle were paid at the same time.
                // The money should be refunded (refund is a KO task), so it is logged for now.
                logger.LogWarning("Order {OrderId} is paid, but vehicle {VehicleId} already has an active session. Refund needed.",
                    order.Id, order.VehicleId);
                await orderRepository.SaveAsync();
                return PaymentStatusResult.Handled;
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
                Note = $"Started after payment {request.GlobalTransactionId}",
                CreatedAt = start
            });
        }
        else
        {
            await orderRepository.SaveAsync();
        }

        return PaymentStatusResult.Handled;
    }
}
