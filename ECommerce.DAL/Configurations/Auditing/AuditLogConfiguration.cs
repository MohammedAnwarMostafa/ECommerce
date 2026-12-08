using ECommerce.DAL.Entities;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace ECommerce.DAL.Configurations.Auditing;

public class AuditLogConfiguration : IEntityTypeConfiguration<AuditLog>
{
    public void Configure(EntityTypeBuilder<AuditLog> builder)
    {
        builder.ToTable("AuditLogs");

        builder.HasKey(al => al.Id);

        builder.Property(al => al.UserId)
            .IsRequired(false)
            .HasMaxLength(450);

        builder.Property(al => al.Action)
            .IsRequired()
            .HasMaxLength(100);

        builder.Property(al => al.EntityName)
            .IsRequired()
            .HasMaxLength(100);

        builder.Property(al => al.EntityId)
            .IsRequired(false)
            .HasMaxLength(100);

        builder.Property(al => al.OldValues)
            .IsRequired(false)
            .HasColumnType("nvarchar(max)");

        builder.Property(al => al.NewValues)
            .IsRequired(false)
            .HasColumnType("nvarchar(max)");

        builder.Property(al => al.IpAddress)
            .IsRequired(false)
            .HasMaxLength(45);

        builder.Property(al => al.CreatedAt)
            .IsRequired()
            .HasColumnType("datetime2")
            .HasDefaultValueSql("GETUTCDATE()");
    }
}
