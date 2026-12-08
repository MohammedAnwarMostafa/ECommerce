using ECommerce.DAL.Data;
using ECommerce.DAL.Entities;
using ECommerce.DAL.Enums;
using ECommerce.DAL.Repositories.Abstraction;
using Microsoft.EntityFrameworkCore;

namespace ECommerce.DAL.Repositories.Implementation;

public class InventoryRepository : IInventoryRepository
{
    private readonly AppDbContext _context;

    public InventoryRepository(AppDbContext context)
    {
        _context = context;
    }

    public async Task<Inventory?> GetByVariantIdAsync(int variantId, CancellationToken cancellationToken = default)
    {
        return await _context.Inventories
            .AsNoTracking()
            .FirstOrDefaultAsync(i => i.VariantId == variantId, cancellationToken);
    }

    public async Task<int?> GetAvailableQuantityAsync(int variantId, CancellationToken cancellationToken = default)
    {
        return await _context.Inventories
            .AsNoTracking()
            .Where(i => i.VariantId == variantId)
            .Select(i => (int?)(i.OnHandQuantity - i.ReservedQuantity))
            .FirstOrDefaultAsync(cancellationToken);
    }

    public async Task<bool> IncreaseStockAsync(
        int variantId,
        int quantity,
        InventoryReferenceType? referenceType = null,
        long? referenceId = null,
        string? notes = null,
        string? userId = null,
        CancellationToken cancellationToken = default)
    {
        if (quantity <= 0)
        {
            return false;
        }

        var inventoryId = await _context.Inventories
            .AsNoTracking()
            .Where(i => i.VariantId == variantId)
            .Select(i => (int?)i.Id)
            .FirstOrDefaultAsync(cancellationToken);

        if (!inventoryId.HasValue)
        {
            return false;
        }

        var affectedRows = await _context.Inventories
            .Where(i => i.Id == inventoryId.Value)
            .ExecuteUpdateAsync(setters => setters
                .SetProperty(i => i.OnHandQuantity, i => i.OnHandQuantity + quantity)
                .SetProperty(i => i.UpdatedAt, DateTime.UtcNow),
                cancellationToken);

        if (affectedRows != 1)
        {
            return false;
        }

        _context.InventoryTransactions.Add(new InventoryTransaction
        {
            InventoryId = inventoryId.Value,
            TransactionType = InventoryTransactionType.StockIn,
            Quantity = quantity,
            ReferenceType = referenceType,
            ReferenceId = referenceId,
            Notes = notes,
            CreatedAt = DateTime.UtcNow,
            CreatedByUserId = userId
        });

        return true;
    }

    public async Task<bool> AdjustStockAsync(
        int variantId,
        int quantityDelta,
        string? notes = null,
        string? userId = null,
        CancellationToken cancellationToken = default)
    {
        if (quantityDelta == 0)
        {
            return false;
        }

        var inventoryId = await _context.Inventories
            .AsNoTracking()
            .Where(i => i.VariantId == variantId)
            .Select(i => (int?)i.Id)
            .FirstOrDefaultAsync(cancellationToken);

        if (!inventoryId.HasValue)
        {
            return false;
        }

        var affectedRows = await _context.Inventories
            .Where(i => i.Id == inventoryId.Value &&
                        (i.OnHandQuantity + quantityDelta) >= i.ReservedQuantity &&
                        (i.OnHandQuantity + quantityDelta) >= 0)
            .ExecuteUpdateAsync(setters => setters
                .SetProperty(i => i.OnHandQuantity, i => i.OnHandQuantity + quantityDelta)
                .SetProperty(i => i.UpdatedAt, DateTime.UtcNow),
                cancellationToken);

        if (affectedRows != 1)
        {
            return false;
        }

        _context.InventoryTransactions.Add(new InventoryTransaction
        {
            InventoryId = inventoryId.Value,
            TransactionType = quantityDelta > 0
                ? InventoryTransactionType.AdjustmentIncrease
                : InventoryTransactionType.AdjustmentDecrease,
            Quantity = Math.Abs(quantityDelta),
            ReferenceType = InventoryReferenceType.ManualAdjustment,
            Notes = notes,
            CreatedAt = DateTime.UtcNow,
            CreatedByUserId = userId
        });

        return true;
    }

    public async Task<bool> TryReserveAsync(int variantId, int quantity, CancellationToken cancellationToken = default)
    {
        if (quantity <= 0)
        {
            return false;
        }

        var affectedRows = await _context.Inventories
            .Where(i => i.VariantId == variantId && (i.OnHandQuantity - i.ReservedQuantity) >= quantity)
            .ExecuteUpdateAsync(setters => setters
                .SetProperty(i => i.ReservedQuantity, i => i.ReservedQuantity + quantity)
                .SetProperty(i => i.UpdatedAt, DateTime.UtcNow),
                cancellationToken);

        return affectedRows == 1;
    }

    public async Task<bool> ReleaseReservedStockAsync(int variantId, int quantity, CancellationToken cancellationToken = default)
    {
        if (quantity <= 0)
        {
            return false;
        }

        var affectedRows = await _context.Inventories
            .Where(i => i.VariantId == variantId && i.ReservedQuantity >= quantity)
            .ExecuteUpdateAsync(setters => setters
                .SetProperty(i => i.ReservedQuantity, i => i.ReservedQuantity - quantity)
                .SetProperty(i => i.UpdatedAt, DateTime.UtcNow),
                cancellationToken);

        return affectedRows == 1;
    }

    public async Task<bool> CompleteSaleAsync(
        int variantId,
        int quantity,
        long orderId,
        string? userId = null,
        CancellationToken cancellationToken = default)
    {
        if (quantity <= 0)
        {
            return false;
        }

        var inventoryId = await _context.Inventories
            .AsNoTracking()
            .Where(i => i.VariantId == variantId)
            .Select(i => (int?)i.Id)
            .FirstOrDefaultAsync(cancellationToken);

        if (!inventoryId.HasValue)
        {
            return false;
        }

        var affectedRows = await _context.Inventories
            .Where(i => i.Id == inventoryId.Value &&
                        i.OnHandQuantity >= quantity &&
                        i.ReservedQuantity >= quantity)
            .ExecuteUpdateAsync(setters => setters
                .SetProperty(i => i.OnHandQuantity, i => i.OnHandQuantity - quantity)
                .SetProperty(i => i.ReservedQuantity, i => i.ReservedQuantity - quantity)
                .SetProperty(i => i.UpdatedAt, DateTime.UtcNow),
                cancellationToken);

        if (affectedRows != 1)
        {
            return false;
        }

        _context.InventoryTransactions.Add(new InventoryTransaction
        {
            InventoryId = inventoryId.Value,
            TransactionType = InventoryTransactionType.Sale,
            Quantity = quantity,
            ReferenceType = InventoryReferenceType.Order,
            ReferenceId = orderId,
            CreatedAt = DateTime.UtcNow,
            CreatedByUserId = userId
        });

        return true;
    }
}
