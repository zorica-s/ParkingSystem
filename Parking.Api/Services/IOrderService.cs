using Parking.Api.Dtos;

namespace Parking.Api.Services;

public interface IOrderService
{
    // Returns the new order, or an error message if the order is not allowed.
    Task<(OrderResponse? Order, string? Error)> CreateAsync(Guid userId, CreateOrderRequest request);

    // Extension of an active session: a new order linked to the session.
    Task<(OrderResponse? Order, string? Error)> CreateExtensionAsync(Guid userId, CreateExtensionRequest request);

    // Starts the payment: returns the PSP checkout link, or an error message.
    Task<(string? CheckoutUrl, string? Error)> StartPaymentAsync(Guid userId, Guid orderId);

    // Used by the payment result page: the PSP sends the user back with MERCHANT_ORDER_ID.
    Task<OrderResponse?> GetByMerchantOrderIdAsync(Guid userId, Guid merchantOrderId);

    // Returns null if the order doesn't exist or belongs to another user.
    Task<OrderResponse?> GetAsync(Guid userId, Guid orderId);
}
