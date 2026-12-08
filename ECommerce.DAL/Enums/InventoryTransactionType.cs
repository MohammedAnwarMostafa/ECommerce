namespace ECommerce.DAL.Enums;

public enum InventoryTransactionType : byte
{
    StockIn = 1,
    StockOut = 2,
    AdjustmentIncrease = 3,
    AdjustmentDecrease = 4,
    Sale = 5,
    Return = 6
}
