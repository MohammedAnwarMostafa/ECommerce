using ECommerce.DAL.Entities;
using ECommerce.DAL.Enums;

namespace ECommerce.DAL.Repositories.Abstraction;

public interface IOrderRepository
{
    Task<Order?> GetByIdAsync(long id, CancellationToken cancellationToken = default);
    Task<Order?> GetByOrderNumberAsync(string orderNumber, CancellationToken cancellationToken = default);
    Task<(IReadOnlyList<Order> Items, int TotalCount)> GetByUserIdAsync(
        string userId,
        int pageNumber,
        int pageSize,
        CancellationToken cancellationToken = default);
    Task<Order?> GetWithDetailsAsync(long id, CancellationToken cancellationToken = default);
    Task<(IReadOnlyList<Order> Items, int TotalCount)> GetPagedAsync(
        int pageNumber,
        int pageSize,
        OrderStatus? status = null,
        CancellationToken cancellationToken = default);
    Task AddAsync(Order order, CancellationToken cancellationToken = default);
    Task UpdateStatusAsync(long orderId, OrderStatus newStatus, CancellationToken cancellationToken = default);
    Task AddStatusHistoryAsync(OrderStatusHistory history, CancellationToken cancellationToken = default);
}
