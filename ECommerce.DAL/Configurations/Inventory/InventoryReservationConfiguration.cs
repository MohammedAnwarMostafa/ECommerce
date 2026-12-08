using ECommerce.DAL.Entities;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace ECommerce.DAL.Configurations.Inventory;

public class InventoryReservationConfiguration : IEntityTypeConfiguration<InventoryReservation>
{
    public void Configure(EntityTypeBuilder<InventoryReservation> builder)
    {
        builder.ToTable("InventoryReservations");

        builder.HasKey(ir => ir.Id);

        builder.Property(ir => ir.UserId)
            .IsRequired()
            .HasMaxLength(450);

        builder.Property(ir => ir.Status)
            .IsRequired()
            .HasConversion<byte>();

        builder.Property(ir => ir.ExpiresAt)
            .IsRequired(false)
            .HasColumnType("datetime2");

        builder.Property(ir => ir.CreatedAt)
            .IsRequired()
            .HasColumnType("datetime2")
            .HasDefaultValueSql("GETUTCDATE()");

        builder.Property(ir => ir.ConvertedAt)
            .IsRequired(false)
            .HasColumnType("datetime2");

        builder.Property(ir => ir.OrderId)
            .IsRequired(false);

        builder.HasIndex(ir => new { ir.Status, ir.ExpiresAt });

        builder.HasIndex(ir => ir.OrderId)
            .IsUnique()
            .HasFilter("[OrderId] IS NOT NULL");

        builder.HasOne(ir => ir.User)
            .WithMany(u => u.Reservations)
            .HasForeignKey(ir => ir.UserId)
            .OnDelete(DeleteBehavior.Restrict);
    }
}
