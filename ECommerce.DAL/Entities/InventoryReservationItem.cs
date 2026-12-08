namespace ECommerce.DAL.Entities;

public class InventoryReservationItem
{
    public long Id { get; set; }
    public long ReservationId { get; set; }
    public int VariantId { get; set; }
    public int Quantity { get; set; }

    public InventoryReservation Reservation { get; set; } = null!;
    public ProductVariant Variant { get; set; } = null!;
}
