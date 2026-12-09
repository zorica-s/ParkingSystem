using Microsoft.AspNetCore.Mvc;
using Parking.Api.Dtos;
using Parking.Api.Services;

namespace Parking.Api.Controllers;

[ApiController]
[Route("api/orders")]
public class OrdersController : ControllerBase
{
    private readonly IOrderService orderService;

    public OrdersController(IOrderService orderService)
    {
        this.orderService = orderService;
    }

    // Checks the zone rules, calculates the price and saves the order as CREATED.
    [HttpPost]
    public async Task<ActionResult<OrderResponse>> Create(CreateOrderRequest request)
    {
        var (order, error) = await orderService.CreateAsync(this.GetUserId(), request);
        if (error != null)
        {
            return BadRequest(error);
        }
        return Ok(order);
    }

    // Starts the payment in the PSP and returns the link to the PSP checkout page.
    [HttpPost("{id}/pay")]
    public async Task<ActionResult<StartPaymentResponse>> Pay(Guid id)
    {
        var (checkoutUrl, error) = await orderService.StartPaymentAsync(this.GetUserId(), id);
        if (error != null)
        {
            return BadRequest(error);
        }
        return Ok(new StartPaymentResponse { CheckoutUrl = checkoutUrl! });
    }

    [HttpGet("{id}")]
    public async Task<ActionResult<OrderResponse>> Get(Guid id)
    {
        var order = await orderService.GetAsync(this.GetUserId(), id);
        if (order == null)
        {
            return NotFound("Order not found.");
        }
        return Ok(order);
    }
}
