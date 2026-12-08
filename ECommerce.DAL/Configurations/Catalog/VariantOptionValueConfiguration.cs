using ECommerce.DAL.Entities;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace ECommerce.DAL.Configurations.Catalog;

public class VariantOptionValueConfiguration : IEntityTypeConfiguration<VariantOptionValue>
{
    public void Configure(EntityTypeBuilder<VariantOptionValue> builder)
    {
        builder.ToTable("VariantOptionValues");

        builder.HasKey(vov => new { vov.VariantId, vov.ProductOptionValueId });

        builder.HasOne(vov => vov.Variant)
            .WithMany(v => v.VariantOptionValues)
            .HasForeignKey(vov => vov.VariantId)
            .OnDelete(DeleteBehavior.Restrict);

        builder.HasOne(vov => vov.ProductOptionValue)
            .WithMany(pov => pov.VariantOptionValues)
            .HasForeignKey(vov => vov.ProductOptionValueId)
            .OnDelete(DeleteBehavior.Restrict);
    }
}
