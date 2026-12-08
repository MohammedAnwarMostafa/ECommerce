namespace ECommerce.BLL.DTOs.Cart;

public class AddCartItemDto
{
    public int VariantId { get; set; }
    public int Quantity { get; set; }
}

public class UpdateCartItemDto
{
    public int Quantity { get; set; }
}

public class CartItemDto
{
    public long Id { get; set; }
    public int VariantId { get; set; }
    public string ProductName { get; set; } = string.Empty;
    public string SKU { get; set; } = string.Empty;
    public decimal UnitPrice { get; set; }
    public int Quantity { get; set; }
    public decimal LineTotal => UnitPrice * Quantity;
    public int AvailableStock { get; set; }
    public bool IsVariantActive { get; set; }
}

public class CartDto
{
    public long Id { get; set; }
    public string UserId { get; set; } = string.Empty;
    public List<CartItemDto> Items { get; set; } = new();
    public decimal SubTotal => Items.Sum(i => i.LineTotal);
}
