using ECommerce.DAL.Enums;

namespace ECommerce.BLL.DTOs.Reservation;

public class ReservationItemDto
{
    public int VariantId { get; set; }
    public int Quantity { get; set; }
}

public class ReservationDto
{
    public long Id { get; set; }
    public string UserId { get; set; } = string.Empty;
    public ReservationStatus Status { get; set; }
    public DateTime? ExpiresAt { get; set; }
    public DateTime CreatedAt { get; set; }
    public DateTime? ConvertedAt { get; set; }
    public long? OrderId { get; set; }
    public List<ReservationItemDto> Items { get; set; } = new();
}
