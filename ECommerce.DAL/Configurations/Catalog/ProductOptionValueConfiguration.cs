using ECommerce.DAL.Entities;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace ECommerce.DAL.Configurations.Catalog;

public class ProductOptionValueConfiguration : IEntityTypeConfiguration<ProductOptionValue>
{
    public void Configure(EntityTypeBuilder<ProductOptionValue> builder)
    {
        builder.ToTable("ProductOptionValues", t =>
        {
            t.HasCheckConstraint("CK_ProductOptionValues_DisplayOrder_NonNegative", "[DisplayOrder] >= 0");
        });

        builder.HasKey(pov => pov.Id);

        builder.Property(pov => pov.ProductOptionId)
            .IsRequired();

        builder.Property(pov => pov.Value)
            .IsRequired()
            .HasMaxLength(100);

        builder.Property(pov => pov.DisplayOrder)
            .IsRequired()
            .HasDefaultValue(0);

        builder.HasIndex(pov => new { pov.ProductOptionId, pov.Value })
            .IsUnique();

        builder.HasOne(pov => pov.ProductOption)
            .WithMany(po => po.Values)
            .HasForeignKey(pov => pov.ProductOptionId)
            .OnDelete(DeleteBehavior.Restrict);
    }
}
