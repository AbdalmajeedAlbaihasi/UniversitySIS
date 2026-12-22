using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using UniversitySIS.Domain.Common;

namespace UniversitySIS.Infrastructure.Persistence.Configurations.Common;

internal static class AuditableEntityConfiguration
{
    public static void ConfigureAuditFields<TEntity>(
        this EntityTypeBuilder<TEntity> builder)
        where TEntity : AuditableEntity
    {
        builder.Property(x => x.CreatedAt)
            .HasColumnType("datetimeoffset")
            .IsRequired();

        builder.Property(x => x.CreatedBy)
            .HasMaxLength(450)
            .IsRequired();

        builder.Property(x => x.UpdatedAt)
            .HasColumnType("datetimeoffset")
            .IsRequired(false);

        builder.Property(x => x.UpdatedBy)
            .HasMaxLength(450)
            .IsRequired(false);
    }
}
