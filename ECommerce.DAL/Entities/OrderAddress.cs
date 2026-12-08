namespace ECommerce.DAL.Entities;

public class OrderAddress
{
    public long Id { get; set; }
    public long OrderId { get; set; }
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

    public Order Order { get; set; } = null!;
}
