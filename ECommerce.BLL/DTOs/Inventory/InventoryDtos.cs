using ECommerce.DAL.Enums;

namespace ECommerce.BLL.DTOs.Inventory;

public class InventoryDto
{
    public int Id { get; set; }
    public int VariantId { get; set; }
    public int OnHandQuantity { get; set; }
    public int ReservedQuantity { get; set; }
    public int AvailableQuantity => OnHandQuantity - ReservedQuantity;
    public DateTime UpdatedAt { get; set; }
}

public class AddStockDto
{
    public int VariantId { get; set; }
    public int Quantity { get; set; }
    public string? Notes { get; set; }
}

public class AdjustStockDto
{
    public int VariantId { get; set; }
    public int QuantityDelta { get; set; }
    public string? Notes { get; set; }
}

public class InventoryTransactionDto
{
    public long Id { get; set; }
    public int InventoryId { get; set; }
    public InventoryTransactionType TransactionType { get; set; }
    public int Quantity { get; set; }
    public InventoryReferenceType? ReferenceType { get; set; }
    public long? ReferenceId { get; set; }
    public string? Notes { get; set; }
    public DateTime CreatedAt { get; set; }
    public string? CreatedByUserId { get; set; }
}
