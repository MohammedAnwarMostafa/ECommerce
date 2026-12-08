namespace ECommerce.DAL.Entities;

public class ProductOptionValue
{
    public int Id { get; set; }
    public int ProductOptionId { get; set; }
    public string Value { get; set; } = string.Empty;
    public int DisplayOrder { get; set; }

    public ProductOption ProductOption { get; set; } = null!;
    public ICollection<VariantOptionValue> VariantOptionValues { get; set; } = new List<VariantOptionValue>();
}
