using Parking.Api.Dtos;

namespace Parking.Api.Services;

public interface IOrderService
{
    // Returns the new order, or an error message if the order is not allowed.
    Task<(OrderResponse? Order, string? Error)> CreateAsync(Guid userId, CreateOrderRequest request);

    // Returns null if the order doesn't exist or belongs to another user.
    Task<OrderResponse?> GetAsync(Guid userId, Guid orderId);
}
