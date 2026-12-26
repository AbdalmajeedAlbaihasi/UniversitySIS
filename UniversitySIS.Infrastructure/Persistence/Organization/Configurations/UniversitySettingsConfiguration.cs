using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using UniversitySIS.Domain.Organization.Entities;
using UniversitySIS.Infrastructure.Persistence.Configurations.Common;

namespace UniversitySIS.Infrastructure.Persistence.Organization.Configurations;

internal sealed class UniversitySettingsConfiguration
    : IEntityTypeConfiguration<UniversitySettings>
{
    public void Configure(
        EntityTypeBuilder<UniversitySettings> builder)
    {
        builder.ToTable("UniversitySettings");

        builder.HasKey(x => x.Id);

        builder.Property(x => x.Id)
            .HasColumnName("UniversityId")
            .ValueGeneratedNever();

        builder.Property(x => x.DefaultLanguage)
            .HasMaxLength(UniversitySettings.LanguageMaxLength)
            .IsUnicode(false)
            .IsRequired();

        builder.Property(x => x.TimeZoneId)
            .HasMaxLength(UniversitySettings.TimeZoneMaxLength)
            .IsRequired();

        builder.HasOne<University>()
            .WithOne()
            .HasForeignKey<UniversitySettings>(x => x.Id)
            .OnDelete(DeleteBehavior.Restrict);

        builder.Property(x => x.RowVersion)
            .IsRowVersion();

        builder.ConfigureAuditFields();
    }
}
