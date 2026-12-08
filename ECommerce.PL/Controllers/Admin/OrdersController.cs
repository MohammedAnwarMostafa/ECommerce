using ECommerce.BLL.DTOs.Order;
using ECommerce.BLL.Results;
using ECommerce.BLL.Services.Abstraction;
using ECommerce.DAL.Enums;
using ECommerce.PL.Configuration;
using ECommerce.PL.Extensions;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.RateLimiting;

namespace ECommerce.PL.Controllers.Admin;

[ApiController]
[Route("api/v1/admin/orders")]
[Authorize(Policy = AuthorizationExtensions.ManageOrders)]
[EnableRateLimiting(RateLimitingExtensions.AdminApiPolicy)]
public class AdminOrdersController : ControllerBase
{
    private readonly IOrderService _orderService;

    public AdminOrdersController(IOrderService orderService)
    {
        _orderService = orderService;
    }

    /// <summary>Gets a paginated list of orders, optionally filtered by status.</summary>
    [HttpGet]
    public async Task<ActionResult<ApiResponse<PagedResult<OrderDto>>>> GetAll(
        [FromQuery] int page = 1,
        [FromQuery] int pageSize = 20,
        [FromQuery] OrderStatus? status = null,
        CancellationToken cancellationToken = default)
    {
        var result = await _orderService.GetOrdersAsync(page, pageSize, status, cancellationToken);
        return Ok(ApiResponse<PagedResult<OrderDto>>.Ok(result));
    }

    /// <summary>Gets order details by order identifier.</summary>
    [HttpGet("{id:long}")]
    public async Task<ActionResult<ApiResponse<OrderDetailsDto>>> GetById(long id, CancellationToken cancellationToken)
    {
        var order = await _orderService.GetOrderByIdAsync(id, cancellationToken);
        return Ok(ApiResponse<OrderDetailsDto>.Ok(order));
    }

    /// <summary>Changes an order's status.</summary>
    [HttpPatch("{id:long}/status")]
    public async Task<ActionResult<ApiResponse<OrderDetailsDto>>> ChangeStatus(
        long id,
        [FromBody] UpdateOrderStatusDto dto,
        CancellationToken cancellationToken)
    {
        var adminUserId = User.GetRequiredUserId();
        var updated = await _orderService.ChangeOrderStatusAsync(id, dto, adminUserId, cancellationToken);
        return Ok(ApiResponse<OrderDetailsDto>.Ok(updated, "Order status updated."));
    }

    /// <summary>Gets the status history for an order.</summary>
    [HttpGet("{id:long}/history")]
    public async Task<ActionResult<ApiResponse<IReadOnlyList<OrderStatusHistoryDto>>>> GetHistory(
        long id,
        CancellationToken cancellationToken)
    {
        var order = await _orderService.GetOrderByIdAsync(id, cancellationToken);
        return Ok(ApiResponse<IReadOnlyList<OrderStatusHistoryDto>>.Ok(order.StatusHistory));
    }
}
