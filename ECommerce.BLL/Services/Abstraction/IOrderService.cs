using ECommerce.BLL.DTOs.Order;
using ECommerce.BLL.Results;
using ECommerce.DAL.Enums;

namespace ECommerce.BLL.Services.Abstraction;

public interface IOrderService
{
    Task<OrderDetailsDto> ConfirmOrderAsync(string userId, ConfirmOrderDto dto, CancellationToken cancellationToken = default);
    Task<PagedResult<OrderDto>> GetMyOrdersAsync(string userId, int pageNumber = 1, int pageSize = 20, CancellationToken cancellationToken = default);
    Task<OrderDetailsDto> GetMyOrderDetailsAsync(string userId, long orderId, CancellationToken cancellationToken = default);
    Task<OrderDetailsDto> GetOrderByIdAsync(long orderId, CancellationToken cancellationToken = default);
    Task<PagedResult<OrderDto>> GetOrdersAsync(int pageNumber = 1, int pageSize = 20, OrderStatus? status = null, CancellationToken cancellationToken = default);
    Task<OrderDetailsDto> CancelOrderAsync(long orderId, string actorUserId, bool isAdmin, string? reason = null, CancellationToken cancellationToken = default);
    Task<OrderDetailsDto> ChangeOrderStatusAsync(long orderId, UpdateOrderStatusDto dto, string adminUserId, CancellationToken cancellationToken = default);
}
