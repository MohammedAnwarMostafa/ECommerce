using ECommerce.DAL.Entities;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace ECommerce.DAL.Configurations.Catalog;

public class ProductOptionConfiguration : IEntityTypeConfiguration<ProductOption>
{
    public void Configure(EntityTypeBuilder<ProductOption> builder)
    {
        builder.ToTable("ProductOptions", t =>
        {
            t.HasCheckConstraint("CK_ProductOptions_DisplayOrder_NonNegative", "[DisplayOrder] >= 0");
        });

        builder.HasKey(po => po.Id);

        builder.Property(po => po.ProductId)
            .IsRequired();

        builder.Property(po => po.Name)
            .IsRequired()
            .HasMaxLength(100);

        builder.Property(po => po.DisplayOrder)
            .IsRequired()
            .HasDefaultValue(0);

        builder.HasIndex(po => new { po.ProductId, po.Name })
            .IsUnique();

        builder.HasOne(po => po.Product)
            .WithMany(p => p.Options)
            .HasForeignKey(po => po.ProductId)
            .OnDelete(DeleteBehavior.Restrict);
    }
}
