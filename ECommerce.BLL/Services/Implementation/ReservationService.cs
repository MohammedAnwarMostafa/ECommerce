using AutoMapper;
using ECommerce.BLL.DTOs.Reservation;
using ECommerce.BLL.Exceptions;
using ECommerce.BLL.Services.Abstraction;
using ECommerce.DAL.Data;
using ECommerce.DAL.Entities;
using ECommerce.DAL.Enums;
using ECommerce.DAL.Repositories.Abstraction;
using Microsoft.EntityFrameworkCore;

namespace ECommerce.BLL.Services.Implementation;

public class ReservationService : IReservationService
{
    private const int ReservationDurationMinutes = 10;

    private readonly IReservationRepository _reservationRepository;
    private readonly IInventoryRepository _inventoryRepository;
    private readonly AppDbContext _context;
    private readonly IMapper _mapper;

    public ReservationService(
        IReservationRepository reservationRepository,
        IInventoryRepository inventoryRepository,
        AppDbContext context,
        IMapper mapper)
    {
        _reservationRepository = reservationRepository;
        _inventoryRepository = inventoryRepository;
        _context = context;
        _mapper = mapper;
    }

    public async Task<ReservationDto> CreateReservationAsync(
        string userId,
        IReadOnlyList<ReservationItemDto> items,
        CancellationToken cancellationToken = default)
    {
        if (items.Count == 0)
        {
            throw new BusinessRuleException("Cannot create a reservation with no items.");
        }

        var mergedItems = items
            .GroupBy(i => i.VariantId)
            .Select(g => new { VariantId = g.Key, Quantity = g.Sum(x => x.Quantity) })
            .OrderBy(x => x.VariantId) // Consistent lock order to prevent deadlocks
            .ToList();

        if (mergedItems.Any(i => i.Quantity <= 0))
        {
            throw new BusinessRuleException("Reservation item quantity must be greater than zero.");
        }

        await using var transaction = await _context.Database.BeginTransactionAsync(cancellationToken);

        foreach (var item in mergedItems)
        {
            var variant = await _context.ProductVariants
                .AsNoTracking()
                .Include(v => v.Product)
                .FirstOrDefaultAsync(v => v.Id == item.VariantId, cancellationToken)
                ?? throw new NotFoundException($"Product variant {item.VariantId} was not found.");

            if (!variant.IsActive || !variant.Product.IsActive)
            {
                throw new BusinessRuleException($"Product variant '{variant.SKU}' is inactive and cannot be reserved.");
            }

            var reserved = await _inventoryRepository.TryReserveAsync(item.VariantId, item.Quantity, cancellationToken);
            if (!reserved)
            {
                throw new InsufficientStockException($"Insufficient stock for SKU '{variant.SKU}'.");
            }
        }

        var now = DateTime.UtcNow;
        var reservation = new InventoryReservation
        {
            UserId = userId,
            Status = ReservationStatus.Active,
            CreatedAt = now,
            ExpiresAt = now.AddMinutes(ReservationDurationMinutes),
            Items = mergedItems.Select(i => new InventoryReservationItem
            {
                VariantId = i.VariantId,
                Quantity = i.Quantity
            }).ToList()
        };

        await _reservationRepository.AddAsync(reservation, cancellationToken);
        await _context.SaveChangesAsync(cancellationToken);
        await transaction.CommitAsync(cancellationToken);

        return _mapper.Map<ReservationDto>(reservation);
    }

    public async Task<ReservationDto> GetReservationAsync(long reservationId, string userId, CancellationToken cancellationToken = default)
    {
        var reservation = await _reservationRepository.GetByIdAsync(reservationId, cancellationToken)
            ?? throw new NotFoundException($"Reservation {reservationId} was not found.");

        if (reservation.UserId != userId)
        {
            throw new UnauthorizedResourceException("You do not have permission to access this reservation.");
        }

        return _mapper.Map<ReservationDto>(reservation);
    }

    public async Task<IReadOnlyList<ReservationDto>> GetActiveReservationsAsync(string userId, CancellationToken cancellationToken = default)
    {
        var list = await _reservationRepository.GetActiveByUserIdAsync(userId, cancellationToken);
        return _mapper.Map<IReadOnlyList<ReservationDto>>(list);
    }

    public async Task ReleaseReservationAsync(long reservationId, string userId, CancellationToken cancellationToken = default)
    {
        var reservation = await _reservationRepository.GetByIdAsync(reservationId, cancellationToken)
            ?? throw new NotFoundException($"Reservation {reservationId} was not found.");

        if (reservation.UserId != userId)
        {
            throw new UnauthorizedResourceException("You do not have permission to release this reservation.");
        }

        if (reservation.Status != ReservationStatus.Active)
        {
            throw new ConflictException($"Reservation {reservationId} is already in '{reservation.Status}' status.");
        }

        await using var transaction = await _context.Database.BeginTransactionAsync(cancellationToken);

        // Atomic status transition guarantees idempotency
        var released = await _reservationRepository.ReleaseAsync(reservationId, cancellationToken);
        if (!released)
        {
            throw new ConflictException($"Reservation {reservationId} could not be released.");
        }

        foreach (var item in reservation.Items)
        {
            await _inventoryRepository.ReleaseReservedStockAsync(item.VariantId, item.Quantity, cancellationToken);
        }

        await transaction.CommitAsync(cancellationToken);
    }

    public async Task<int> ExpireReservationsAsync(CancellationToken cancellationToken = default)
    {
        var expiredList = await _reservationRepository.GetExpiredReservationsAsync(DateTime.UtcNow, 100, cancellationToken);
        var expiredCount = 0;

        foreach (var reservation in expiredList)
        {
            await using var transaction = await _context.Database.BeginTransactionAsync(cancellationToken);

            // Atomic guard prevents multiple workers from double-releasing the same reservation
            var marked = await _reservationRepository.MarkAsExpiredAsync(reservation.Id, cancellationToken);
            if (!marked)
            {
                await transaction.RollbackAsync(cancellationToken);
                continue;
            }

            foreach (var item in reservation.Items)
            {
                await _inventoryRepository.ReleaseReservedStockAsync(item.VariantId, item.Quantity, cancellationToken);
            }

            await transaction.CommitAsync(cancellationToken);
            expiredCount++;
        }

        return expiredCount;
    }
}
