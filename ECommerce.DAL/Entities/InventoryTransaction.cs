using ECommerce.DAL.Enums;

namespace ECommerce.DAL.Entities;

public class InventoryTransaction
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

    public Inventory Inventory { get; set; } = null!;
}
