using ECommerce.DAL.Entities;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace ECommerce.DAL.Configurations.Inventory;

public class InventoryReservationItemConfiguration : IEntityTypeConfiguration<InventoryReservationItem>
{
    public void Configure(EntityTypeBuilder<InventoryReservationItem> builder)
    {
        builder.ToTable("InventoryReservationItems", t =>
        {
            t.HasCheckConstraint("CK_InventoryReservationItems_Quantity_Positive", "[Quantity] > 0");
        });

        builder.HasKey(iri => iri.Id);

        builder.Property(iri => iri.ReservationId)
            .IsRequired();

        builder.Property(iri => iri.VariantId)
            .IsRequired();

        builder.Property(iri => iri.Quantity)
            .IsRequired();

        builder.HasIndex(iri => new { iri.ReservationId, iri.VariantId })
            .IsUnique();

        builder.HasOne(iri => iri.Reservation)
            .WithMany(r => r.Items)
            .HasForeignKey(iri => iri.ReservationId)
            .OnDelete(DeleteBehavior.Restrict);

        builder.HasOne(iri => iri.Variant)
            .WithMany(v => v.ReservationItems)
            .HasForeignKey(iri => iri.VariantId)
            .OnDelete(DeleteBehavior.Restrict);
    }
}
