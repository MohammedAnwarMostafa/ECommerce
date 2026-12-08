using ECommerce.DAL.Entities;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace ECommerce.DAL.Configurations.Inventory;

public class InventoryConfiguration : IEntityTypeConfiguration<Entities.Inventory>
{
    public void Configure(EntityTypeBuilder<Entities.Inventory> builder)
    {
        builder.ToTable("Inventories", t =>
        {
            t.HasCheckConstraint("CK_Inventories_OnHandQuantity_NonNegative", "[OnHandQuantity] >= 0");
            t.HasCheckConstraint("CK_Inventories_ReservedQuantity_NonNegative", "[ReservedQuantity] >= 0");
            t.HasCheckConstraint("CK_Inventories_Reserved_Le_OnHand", "[ReservedQuantity] <= [OnHandQuantity]");
        });

        builder.HasKey(i => i.Id);

        builder.Property(i => i.VariantId)
            .IsRequired();

        builder.Property(i => i.OnHandQuantity)
            .IsRequired()
            .HasDefaultValue(0);

        builder.Property(i => i.ReservedQuantity)
            .IsRequired()
            .HasDefaultValue(0);

        builder.Property(i => i.UpdatedAt)
            .IsRequired()
            .HasColumnType("datetime2")
            .HasDefaultValueSql("GETUTCDATE()");

        builder.Property(i => i.RowVersion)
            .IsRowVersion()
            .IsConcurrencyToken();

        builder.HasIndex(i => i.VariantId)
            .IsUnique();

        builder.HasOne(i => i.Variant)
            .WithOne(v => v.Inventory)
            .HasForeignKey<Entities.Inventory>(i => i.VariantId)
            .OnDelete(DeleteBehavior.Restrict);
    }
}
