using ECommerce.DAL.Enums;

namespace ECommerce.BLL.DTOs.Order;

public class CheckoutRequestDto
{
    public long AddressId { get; set; }
    public string? CustomerNotes { get; set; }
}

public class CheckoutItemDto
{
    public int VariantId { get; set; }
    public string ProductName { get; set; } = string.Empty;
    public string SKU { get; set; } = string.Empty;
    public decimal UnitPrice { get; set; }
    public int Quantity { get; set; }
    public decimal TotalPrice => UnitPrice * Quantity;
}

public class CheckoutResponseDto
{
    public long ReservationId { get; set; }
    public DateTime ExpiresAt { get; set; }
    public List<CheckoutItemDto> Items { get; set; } = new();
    public decimal SubTotal { get; set; }
    public decimal ShippingCost { get; set; }
    public decimal DiscountAmount { get; set; }
    public decimal TotalAmount { get; set; }
}

public class ConfirmOrderDto
{
    public long ReservationId { get; set; }
    public long AddressId { get; set; }
    public string? CustomerNotes { get; set; }
}

public class OrderItemDto
{
    public long Id { get; set; }
    public int? VariantId { get; set; }
    public string ProductName { get; set; } = string.Empty;
    public string SKU { get; set; } = string.Empty;
    public string? VariantDescription { get; set; }
    public decimal UnitPrice { get; set; }
    public int Quantity { get; set; }
    public decimal TotalPrice { get; set; }
}

public class OrderAddressDto
{
    public string FullName { get; set; } = string.Empty;
    public string PhoneNumber { get; set; } = string.Empty;
    public string Country { get; set; } = string.Empty;
    public string City { get; set; } = string.Empty;
    public string? District { get; set; }
    public string Street { get; set; } = string.Empty;
    public string? BuildingNumber { get; set; }
    public string? ApartmentNumber { get; set; }
    public string? PostalCode { get; set; }
    public string? AdditionalInfo { get; set; }
}

public class OrderStatusHistoryDto
{
    public OrderStatus? OldStatus { get; set; }
    public OrderStatus NewStatus { get; set; }
    public string? ChangedByUserId { get; set; }
    public string? Notes { get; set; }
    public DateTime CreatedAt { get; set; }
}

public class OrderDto
{
    public long Id { get; set; }
    public string OrderNumber { get; set; } = string.Empty;
    public OrderStatus Status { get; set; }
    public PaymentMethod PaymentMethod { get; set; }
    public PaymentStatus PaymentStatus { get; set; }
    public decimal SubTotal { get; set; }
    public decimal ShippingCost { get; set; }
    public decimal DiscountAmount { get; set; }
    public decimal TotalAmount { get; set; }
    public DateTime CreatedAt { get; set; }
}

public class OrderDetailsDto : OrderDto
{
    public string? CustomerNotes { get; set; }
    public OrderAddressDto Address { get; set; } = null!;
    public List<OrderItemDto> Items { get; set; } = new();
    public List<OrderStatusHistoryDto> StatusHistory { get; set; } = new();
}

public class UpdateOrderStatusDto
{
    public OrderStatus NewStatus { get; set; }
    public string? Notes { get; set; }
}
