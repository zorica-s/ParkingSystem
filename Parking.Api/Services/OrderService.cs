using Parking.Api.Dtos;
using Parking.Api.Entities;
using Parking.Api.Repositories;

namespace Parking.Api.Services;

public class OrderService : IOrderService
{
    private readonly IOrderRepository orderRepository;
    private readonly IZoneRepository zoneRepository;
    private readonly IVehicleRepository vehicleRepository;
    private readonly ISessionRepository sessionRepository;
    private readonly IPriceService priceService;
    private readonly IPspClient pspClient;

    public OrderService(
        IOrderRepository orderRepository,
        IZoneRepository zoneRepository,
        IVehicleRepository vehicleRepository,
        ISessionRepository sessionRepository,
        IPriceService priceService,
        IPspClient pspClient)
    {
        this.orderRepository = orderRepository;
        this.zoneRepository = zoneRepository;
        this.vehicleRepository = vehicleRepository;
        this.sessionRepository = sessionRepository;
        this.priceService = priceService;
        this.pspClient = pspClient;
    }

    public async Task<(string? CheckoutUrl, string? Error)> StartPaymentAsync(Guid userId, Guid orderId)
    {
        var order = await orderRepository.GetByIdAsync(orderId);
        if (order == null || order.UserId != userId)
        {
            return (null, "Order not found.");
        }

        // A repeated click on Pay finds the order already PENDING and sends the same
        // MerchantOrderId again, so the PSP returns the existing transaction.
        if (order.Status != OrderStatus.CREATED && order.Status != OrderStatus.PENDING)
        {
            return (null, "This order is already finished.");
        }

        // The order may have been made earlier, so the rules are checked again before the payment:
        // a vehicle can have only one active parking, and the second payment would be for nothing.
        if (order.Type == OrderType.INITIAL)
        {
            await sessionRepository.ExpireEndedSessionsAsync();
            var startError = await sessionRepository.HasActiveSessionAsync(order.VehicleId)
                ? "This vehicle already has an active parking."
                : null;

            // A PENDING order is not cancelled here, because its payment may already be in progress.
            if (order.Status == OrderStatus.CREATED)
            {
                startError ??= priceService.CheckZoneRules(order.Zone!, order.Minutes, DateTime.Now);
                if (startError != null)
                {
                    order.Status = OrderStatus.FAILED;
                    await orderRepository.TrySaveAsync();
                }
            }

            if (startError != null)
            {
                return (null, startError);
            }
        }

        // The order is set to PENDING before the PSP is called (see system design 1.5).
        order.PaymentStartedAt = DateTime.UtcNow;
        if (order.Status == OrderStatus.CREATED)
        {
            // An extension is sent to the PSP only while the parking is still active.
            if (order.Type == OrderType.EXTENSION
                && (order.Session!.Status != SessionStatus.ACTIVE || order.Session.EndTime <= DateTime.UtcNow))
            {
                order.Status = OrderStatus.FAILED;
                await orderRepository.TrySaveAsync();
                return (null, "This parking has already expired, so it can't be extended. Please start a new parking.");
            }

            order.Status = OrderStatus.PENDING;
        }

        if (!await orderRepository.TrySaveAsync())
        {
            // Another request changed the order at the same moment. After a double click it is
            // already PENDING and we continue, otherwise it was cancelled or finished.
            order = (await orderRepository.GetByIdAsync(orderId))!;
            if (order.Status != OrderStatus.PENDING)
            {
                return (null, "This order is already finished.");
            }
        }

        var checkoutUrl = await pspClient.CreateTransactionAsync(order);
        if (checkoutUrl == null)
        {
            return (null, "Payment service is not available at the moment. Please try again.");
        }

        return (checkoutUrl, null);
    }

    public async Task<(OrderResponse? Order, string? Error)> CreateAsync(Guid userId, CreateOrderRequest request)
    {
        var zone = await zoneRepository.GetByIdAsync(request.ZoneId);
        if (zone == null)
        {
            return (null, "Zone not found.");
        }

        var vehicle = await vehicleRepository.GetByIdAsync(request.VehicleId);
        if (vehicle == null || vehicle.UserId != userId)
        {
            return (null, "Vehicle not found.");
        }

        // Charging hours are local time (Serbia), so the server's local time is used here.
        var ruleError = priceService.CheckZoneRules(zone, request.Minutes, DateTime.Now);
        if (ruleError != null)
        {
            return (null, ruleError);
        }

        // Sessions whose end time has passed are set to EXPIRED first, so they don't block a new parking.
        await sessionRepository.ExpireEndedSessionsAsync();
        if (await sessionRepository.HasActiveSessionAsync(vehicle.Id))
        {
            return (null, "This vehicle already has an active parking.");
        }

        var order = new ParkingOrder
        {
            Id = Guid.NewGuid(),
            MerchantOrderId = Guid.NewGuid(),
            UserId = userId,
            ZoneId = zone.Id,
            VehicleId = vehicle.Id,
            Type = OrderType.INITIAL,
            Minutes = request.Minutes,
            Amount = priceService.CalculatePrice(zone, request.Minutes),
            Currency = zone.Currency,
            Status = OrderStatus.CREATED,
            CreatedAt = DateTime.UtcNow
        };

        await orderRepository.AddAsync(order);

        order.Zone = zone;
        order.Vehicle = vehicle;
        return (ToResponse(order), null);
    }

    // Extension = a new order (new payment) linked to the existing session
    public async Task<(OrderResponse? Order, string? Error)> CreateExtensionAsync(Guid userId, CreateExtensionRequest request)
    {
        // Sessions whose end time has passed are set to EXPIRED first, so an ended parking can't be extended.
        await sessionRepository.ExpireEndedSessionsAsync();

        var session = await sessionRepository.GetByIdAsync(request.SessionId);
        if (session == null || session.UserId != userId)
        {
            return (null, "Parking not found.");
        }

        var ruleError = priceService.CheckExtensionRules(session.Zone!, session, request.Minutes, DateTime.Now);
        if (ruleError != null)
        {
            return (null, ruleError);
        }

        // Only one extension at a time (special case 6).
        var openExtension = await orderRepository.GetOpenExtensionAsync(session.Id);
        if (openExtension != null)
        {
            if (openExtension.Status == OrderStatus.PENDING)
            {
                return (null, "An extension of this parking is already being paid. Please wait for its result.");
            }

            // CREATED = the user never clicked Pay, so the PSP doesn't know about it: it is cancelled.
            openExtension.Status = OrderStatus.FAILED;
            if (!await orderRepository.TrySaveAsync())
            {
                // The user clicked Pay on it at the same moment, so it must not be cancelled.
                return (null, "An extension of this parking is already being paid. Please wait for its result.");
            }
        }

        var order = new ParkingOrder
        {
            Id = Guid.NewGuid(),
            MerchantOrderId = Guid.NewGuid(),
            UserId = userId,
            ZoneId = session.ZoneId,
            VehicleId = session.VehicleId,
            SessionId = session.Id,
            Type = OrderType.EXTENSION,
            Minutes = request.Minutes,
            Amount = priceService.CalculatePrice(session.Zone!, request.Minutes),
            Currency = session.Zone!.Currency,
            Status = OrderStatus.CREATED,
            CreatedAt = DateTime.UtcNow
        };

        // Two requests at the same moment can both pass the check above.
        // The unique index (one open extension per session) lets only one of them be saved.
        if (!await orderRepository.TryAddAsync(order))
        {
            return (null, "An extension of this parking is already in progress.");
        }

        order.Zone = session.Zone;
        order.Vehicle = session.Vehicle;
        order.Session = session;
        return (ToResponse(order), null);
    }

    public async Task<OrderResponse?> GetAsync(Guid userId, Guid orderId)
    {
        var order = await orderRepository.GetByIdAsync(orderId);
        if (order == null || order.UserId != userId)
        {
            return null;
        }
        return ToResponse(order);
    }

    public async Task<OrderResponse?> GetByMerchantOrderIdAsync(Guid userId, Guid merchantOrderId)
    {
        var order = await orderRepository.GetByMerchantOrderIdAsync(merchantOrderId);
        if (order == null || order.UserId != userId)
        {
            return null;
        }
        return ToResponse(order);
    }

    private static OrderResponse ToResponse(ParkingOrder order)
    {
        return new OrderResponse
        {
            Id = order.Id,
            Type = order.Type.ToString(),
            Status = order.Status.ToString(),
            ZoneName = order.Zone!.Name,
            PlateNumber = order.Vehicle!.PlateNumber,
            Minutes = order.Minutes,
            Amount = order.Amount,
            Currency = order.Currency,
            CreatedAt = order.CreatedAt,
            ParkingEndTime = order.Session?.EndTime
        };
    }
}
