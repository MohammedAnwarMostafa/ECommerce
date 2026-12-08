using ECommerce.DAL.Entities;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace ECommerce.DAL.Configurations.Inventory;

public class InventoryTransactionConfiguration : IEntityTypeConfiguration<InventoryTransaction>
{
    public void Configure(EntityTypeBuilder<InventoryTransaction> builder)
    {
        builder.ToTable("InventoryTransactions");

        builder.HasKey(it => it.Id);

        builder.Property(it => it.InventoryId)
            .IsRequired();

        builder.Property(it => it.TransactionType)
            .IsRequired()
            .HasConversion<byte>();

        builder.Property(it => it.Quantity)
            .IsRequired();

        builder.Property(it => it.ReferenceType)
            .IsRequired(false)
            .HasConversion<byte?>();

        builder.Property(it => it.ReferenceId)
            .IsRequired(false);

        builder.Property(it => it.Notes)
            .IsRequired(false)
            .HasMaxLength(500);

        builder.Property(it => it.CreatedAt)
            .IsRequired()
            .HasColumnType("datetime2")
            .HasDefaultValueSql("GETUTCDATE()");

        builder.Property(it => it.CreatedByUserId)
            .IsRequired(false)
            .HasMaxLength(450);

        builder.HasIndex(it => new { it.InventoryId, it.CreatedAt });

        builder.HasOne(it => it.Inventory)
            .WithMany(i => i.Transactions)
            .HasForeignKey(it => it.InventoryId)
            .OnDelete(DeleteBehavior.Restrict);
    }
}
