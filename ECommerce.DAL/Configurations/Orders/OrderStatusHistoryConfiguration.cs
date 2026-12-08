using ECommerce.DAL.Entities;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace ECommerce.DAL.Configurations.Orders;

public class OrderStatusHistoryConfiguration : IEntityTypeConfiguration<OrderStatusHistory>
{
    public void Configure(EntityTypeBuilder<OrderStatusHistory> builder)
    {
        builder.ToTable("OrderStatusHistory");

        builder.HasKey(osh => osh.Id);

        builder.Property(osh => osh.OrderId)
            .IsRequired();

        builder.Property(osh => osh.OldStatus)
            .IsRequired(false)
            .HasConversion<byte?>();

        builder.Property(osh => osh.NewStatus)
            .IsRequired()
            .HasConversion<byte>();

        builder.Property(osh => osh.ChangedByUserId)
            .IsRequired(false)
            .HasMaxLength(450);

        builder.Property(osh => osh.Notes)
            .IsRequired(false)
            .HasMaxLength(500);

        builder.Property(osh => osh.CreatedAt)
            .IsRequired()
            .HasColumnType("datetime2")
            .HasDefaultValueSql("GETUTCDATE()");

        builder.HasIndex(osh => new { osh.OrderId, osh.CreatedAt });

        builder.HasOne(osh => osh.Order)
            .WithMany(o => o.StatusHistory)
            .HasForeignKey(osh => osh.OrderId)
            .OnDelete(DeleteBehavior.Restrict);
    }
}
