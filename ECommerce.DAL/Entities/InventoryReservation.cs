using ECommerce.DAL.Enums;
using ECommerce.DAL.Identity;

namespace ECommerce.DAL.Entities;

public class InventoryReservation
{
    public long Id { get; set; }
    public string UserId { get; set; } = string.Empty;
    public ReservationStatus Status { get; set; }
    public DateTime? ExpiresAt { get; set; }
    public DateTime CreatedAt { get; set; }
    public DateTime? ConvertedAt { get; set; }
    public long? OrderId { get; set; }

    public AppUser User { get; set; } = null!;
    public Order? Order { get; set; }
    public ICollection<InventoryReservationItem> Items { get; set; } = new List<InventoryReservationItem>();
}
