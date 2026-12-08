using ECommerce.DAL.Entities;
using ECommerce.DAL.Enums;

namespace ECommerce.DAL.Repositories.Abstraction;

public interface IInventoryRepository
{
    Task<Inventory?> GetByVariantIdAsync(int variantId, CancellationToken cancellationToken = default);
    Task<int?> GetAvailableQuantityAsync(int variantId, CancellationToken cancellationToken = default);
    Task<bool> IncreaseStockAsync(
        int variantId,
        int quantity,
        InventoryReferenceType? referenceType = null,
        long? referenceId = null,
        string? notes = null,
        string? userId = null,
        CancellationToken cancellationToken = default);
    Task<bool> AdjustStockAsync(
        int variantId,
        int quantityDelta,
        string? notes = null,
        string? userId = null,
        CancellationToken cancellationToken = default);
    Task<bool> TryReserveAsync(int variantId, int quantity, CancellationToken cancellationToken = default);
    Task<bool> ReleaseReservedStockAsync(int variantId, int quantity, CancellationToken cancellationToken = default);
    Task<bool> CompleteSaleAsync(
        int variantId,
        int quantity,
        long orderId,
        string? userId = null,
        CancellationToken cancellationToken = default);
}
