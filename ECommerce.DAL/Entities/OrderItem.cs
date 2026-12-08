namespace ECommerce.DAL.Entities;

public class OrderItem
{
    public long Id { get; set; }
    public long OrderId { get; set; }
    public int? VariantId { get; set; }
    public string ProductName { get; set; } = string.Empty;
    public string SKU { get; set; } = string.Empty;
    public string? VariantDescription { get; set; }
    public decimal UnitPrice { get; set; }
    public int Quantity { get; set; }
    public decimal TotalPrice { get; set; }

    public Order Order { get; set; } = null!;
    public ProductVariant? Variant { get; set; }
}
