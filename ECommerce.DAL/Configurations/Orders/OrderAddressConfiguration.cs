using ECommerce.DAL.Entities;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace ECommerce.DAL.Configurations.Orders;

public class OrderAddressConfiguration : IEntityTypeConfiguration<OrderAddress>
{
    public void Configure(EntityTypeBuilder<OrderAddress> builder)
    {
        builder.ToTable("OrderAddresses");

        builder.HasKey(oa => oa.Id);

        builder.Property(oa => oa.OrderId)
            .IsRequired();

        builder.Property(oa => oa.FullName)
            .IsRequired()
            .HasMaxLength(150);

        builder.Property(oa => oa.PhoneNumber)
            .IsRequired()
            .HasMaxLength(20);

        builder.Property(oa => oa.Country)
            .IsRequired()
            .HasMaxLength(100);

        builder.Property(oa => oa.City)
            .IsRequired()
            .HasMaxLength(100);

        builder.Property(oa => oa.District)
            .IsRequired(false)
            .HasMaxLength(100);

        builder.Property(oa => oa.Street)
            .IsRequired()
            .HasMaxLength(200);

        builder.Property(oa => oa.BuildingNumber)
            .IsRequired(false)
            .HasMaxLength(50);

        builder.Property(oa => oa.ApartmentNumber)
            .IsRequired(false)
            .HasMaxLength(50);

        builder.Property(oa => oa.PostalCode)
            .IsRequired(false)
            .HasMaxLength(20);

        builder.Property(oa => oa.AdditionalInfo)
            .IsRequired(false)
            .HasMaxLength(500);

        builder.HasIndex(oa => oa.OrderId)
            .IsUnique();

        builder.HasOne(oa => oa.Order)
            .WithOne(o => o.OrderAddress)
            .HasForeignKey<OrderAddress>(oa => oa.OrderId)
            .OnDelete(DeleteBehavior.Restrict);
    }
}
