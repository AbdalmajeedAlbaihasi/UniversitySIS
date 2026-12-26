using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using UniversitySIS.Domain.Organization.Entities;
using UniversitySIS.Infrastructure.Persistence.Configurations.Common;


namespace UniversitySIS.Infrastructure.Persistence.Organization.Configurations;

internal sealed class UniversityConfiguration
    : IEntityTypeConfiguration<University>
{
    public void Configure(
        EntityTypeBuilder<University> builder)
    {
        builder.ToTable("Universities", table =>
        {
            table.HasCheckConstraint(
                "CK_Universities_SingleUniversity",
                "[Id] = 1");
        });

        builder.HasKey(x => x.Id);

        builder.Property(x => x.Id)
            .ValueGeneratedNever();

        builder.Property(x => x.Code)
            .HasMaxLength(University.CodeMaxLength)
            .UseCollation(DatabaseCollations.Code)
            .IsRequired();

        builder.HasIndex(x => x.Code)
            .IsUnique()
            .HasDatabaseName("UX_Universities_Code");

        builder.Property(x => x.NameAr)
            .HasMaxLength(University.NameMaxLength)
            .IsRequired();

        builder.Property(x => x.NameEn)
            .HasMaxLength(University.NameMaxLength)
            .IsRequired();

        builder.Property(x => x.LogoPath)
            .HasMaxLength(University.LogoPathMaxLength);

        builder.Property(x => x.Email)
            .HasMaxLength(University.EmailMaxLength);

        builder.Property(x => x.PhoneNumber)
            .HasMaxLength(University.PhoneNumberMaxLength);

        builder.Property(x => x.Website)
            .HasMaxLength(University.WebsiteMaxLength);

        builder.Property(x => x.Address)
            .HasMaxLength(University.AddressMaxLength);

        builder.Property(x => x.IsActive)
            .IsRequired();

        builder.Property(x => x.RowVersion)
            .IsRowVersion();

        builder.ConfigureAuditFields();
    }
}
