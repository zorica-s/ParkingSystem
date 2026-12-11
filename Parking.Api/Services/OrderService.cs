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

        // The order is set to PENDING before the PSP is called (see system design 1.5).
        if (order.Status == OrderStatus.CREATED)
        {
            order.Status = OrderStatus.PENDING;
            await orderRepository.SaveAsync();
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
