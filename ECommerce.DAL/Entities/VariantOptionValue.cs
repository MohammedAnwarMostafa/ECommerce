namespace ECommerce.DAL.Entities;

public class VariantOptionValue
{
    public int VariantId { get; set; }
    public int ProductOptionValueId { get; set; }

    public ProductVariant Variant { get; set; } = null!;
    public ProductOptionValue ProductOptionValue { get; set; } = null!;
}
