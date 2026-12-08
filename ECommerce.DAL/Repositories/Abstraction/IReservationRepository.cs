using ECommerce.DAL.Entities;

namespace ECommerce.DAL.Repositories.Abstraction;

public interface IReservationRepository
{
    Task<InventoryReservation?> GetByIdAsync(long id, CancellationToken cancellationToken = default);
    Task<IReadOnlyList<InventoryReservation>> GetActiveByUserIdAsync(string userId, CancellationToken cancellationToken = default);
    Task<IReadOnlyList<InventoryReservation>> GetExpiredReservationsAsync(DateTime utcNow, int batchSize = 100, CancellationToken cancellationToken = default);
    Task AddAsync(InventoryReservation reservation, CancellationToken cancellationToken = default);
    Task<bool> ConvertAsync(long reservationId, long orderId, DateTime convertedAt, CancellationToken cancellationToken = default);
    Task<bool> ReleaseAsync(long reservationId, CancellationToken cancellationToken = default);
    Task<bool> MarkAsExpiredAsync(long reservationId, CancellationToken cancellationToken = default);
}
