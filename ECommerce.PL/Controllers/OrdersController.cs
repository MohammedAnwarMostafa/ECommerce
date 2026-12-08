using ECommerce.BLL.DTOs.Order;
using ECommerce.BLL.Results;
using ECommerce.BLL.Services.Abstraction;
using ECommerce.PL.Configuration;
using ECommerce.PL.Extensions;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace ECommerce.PL.Controllers;

[ApiController]
[Route("api/v1/orders")]
[Authorize(Policy = AuthorizationExtensions.AccessCustomerResources)]
public class OrdersController : ControllerBase
{
    private readonly IOrderService _orderService;

    public OrdersController(IOrderService orderService)
    {
        _orderService = orderService;
    }

    /// <summary>Confirms a checkout reservation and creates the customer's order.</summary>
    [HttpPost]
    public async Task<ActionResult<ApiResponse<OrderDetailsDto>>> ConfirmOrder(
        [FromBody] ConfirmOrderDto dto,
        CancellationToken cancellationToken)
    {
        var userId = User.GetRequiredUserId();
        var order = await _orderService.ConfirmOrderAsync(userId, dto, cancellationToken);
        return CreatedAtAction(nameof(GetById), new { id = order.Id }, ApiResponse<OrderDetailsDto>.Ok(order, "Order confirmed."));
    }

    /// <summary>Gets the authenticated customer's orders as a paginated list.</summary>
    [HttpGet]
    public async Task<ActionResult<ApiResponse<PagedResult<OrderDto>>>> GetMyOrders(
        [FromQuery] int page = 1,
        [FromQuery] int pageSize = 20,
        CancellationToken cancellationToken = default)
    {
        var userId = User.GetRequiredUserId();
        var result = await _orderService.GetMyOrdersAsync(userId, page, pageSize, cancellationToken);
        return Ok(ApiResponse<PagedResult<OrderDto>>.Ok(result));
    }

    /// <summary>Gets the details of an order belonging to the authenticated customer.</summary>
    [HttpGet("{id:long}")]
    public async Task<ActionResult<ApiResponse<OrderDetailsDto>>> GetById(long id, CancellationToken cancellationToken)
    {
        var userId = User.GetRequiredUserId();
        var order = await _orderService.GetMyOrderDetailsAsync(userId, id, cancellationToken);
        return Ok(ApiResponse<OrderDetailsDto>.Ok(order));
    }

    /// <summary>Cancels an eligible order belonging to the authenticated customer.</summary>
    [HttpPost("{id:long}/cancel")]
    public async Task<ActionResult<ApiResponse<OrderDetailsDto>>> Cancel(
        long id,
        [FromQuery] string? reason = null,
        CancellationToken cancellationToken = default)
    {
        var userId = User.GetRequiredUserId();
        var order = await _orderService.CancelOrderAsync(id, userId, isAdmin: false, reason, cancellationToken);
        return Ok(ApiResponse<OrderDetailsDto>.Ok(order, "Order cancelled."));
    }
}
