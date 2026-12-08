using ECommerce.DAL.Data;
using ECommerce.DAL.Entities;
using ECommerce.DAL.Enums;
using ECommerce.DAL.Repositories.Abstraction;
using Microsoft.EntityFrameworkCore;

namespace ECommerce.DAL.Repositories.Implementation;

public class ReservationRepository : IReservationRepository
{
    private readonly AppDbContext _context;

    public ReservationRepository(AppDbContext context)
    {
        _context = context;
    }

    public async Task<InventoryReservation?> GetByIdAsync(long id, CancellationToken cancellationToken = default)
    {
        return await _context.InventoryReservations
            .AsNoTracking()
            .Include(r => r.Items)
            .FirstOrDefaultAsync(r => r.Id == id, cancellationToken);
    }

    public async Task<IReadOnlyList<InventoryReservation>> GetActiveByUserIdAsync(string userId, CancellationToken cancellationToken = default)
    {
        return await _context.InventoryReservations
            .AsNoTracking()
            .Include(r => r.Items)
            .Where(r => r.UserId == userId && r.Status == ReservationStatus.Active)
            .OrderByDescending(r => r.CreatedAt)
            .ToListAsync(cancellationToken);
    }

    public async Task<IReadOnlyList<InventoryReservation>> GetExpiredReservationsAsync(
        DateTime utcNow,
        int batchSize = 100,
        CancellationToken cancellationToken = default)
    {
        return await _context.InventoryReservations
            .AsNoTracking()
            .Include(r => r.Items)
            .Where(r => r.Status == ReservationStatus.Active && r.ExpiresAt != null && r.ExpiresAt <= utcNow)
            .OrderBy(r => r.ExpiresAt)
            .Take(batchSize)
            .ToListAsync(cancellationToken);
    }

    public async Task AddAsync(InventoryReservation reservation, CancellationToken cancellationToken = default)
    {
        await _context.InventoryReservations.AddAsync(reservation, cancellationToken);
    }

    public async Task<bool> ConvertAsync(long reservationId, long orderId, DateTime convertedAt, CancellationToken cancellationToken = default)
    {
        var affectedRows = await _context.InventoryReservations
            .Where(r => r.Id == reservationId && r.Status == ReservationStatus.Active)
            .ExecuteUpdateAsync(setters => setters
                .SetProperty(r => r.Status, ReservationStatus.Converted)
                .SetProperty(r => r.OrderId, orderId)
                .SetProperty(r => r.ConvertedAt, convertedAt),
                cancellationToken);

        return affectedRows == 1;
    }

    public async Task<bool> ReleaseAsync(long reservationId, CancellationToken cancellationToken = default)
    {
        var affectedRows = await _context.InventoryReservations
            .Where(r => r.Id == reservationId && r.Status == ReservationStatus.Active)
            .ExecuteUpdateAsync(setters => setters
                .SetProperty(r => r.Status, ReservationStatus.Released),
                cancellationToken);

        return affectedRows == 1;
    }

    public async Task<bool> MarkAsExpiredAsync(long reservationId, CancellationToken cancellationToken = default)
    {
        var affectedRows = await _context.InventoryReservations
            .Where(r => r.Id == reservationId && r.Status == ReservationStatus.Active)
            .ExecuteUpdateAsync(setters => setters
                .SetProperty(r => r.Status, ReservationStatus.Expired),
                cancellationToken);

        return affectedRows == 1;
    }
}
