namespace ECommerce.DAL.Entities;

public class CartItem
{
    public long Id { get; set; }
    public long CartId { get; set; }
    public int VariantId { get; set; }
    public int Quantity { get; set; }
    public DateTime AddedAt { get; set; }
    public DateTime? UpdatedAt { get; set; }

    public Cart Cart { get; set; } = null!;
    public ProductVariant Variant { get; set; } = null!;
}
