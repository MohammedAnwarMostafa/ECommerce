using ECommerce.BLL.DTOs.Inventory;

namespace ECommerce.BLL.Services.Abstraction;

public interface IInventoryService
{
    Task<InventoryDto> GetInventoryAsync(int variantId, CancellationToken cancellationToken = default);
    Task<int> GetAvailableStockAsync(int variantId, CancellationToken cancellationToken = default);
    Task<InventoryDto> AddStockAsync(AddStockDto dto, string? adminUserId = null, CancellationToken cancellationToken = default);
    Task<InventoryDto> AdjustStockAsync(AdjustStockDto dto, string? adminUserId = null, CancellationToken cancellationToken = default);
    Task<IReadOnlyList<InventoryTransactionDto>> GetStockHistoryAsync(int variantId, CancellationToken cancellationToken = default);
}
