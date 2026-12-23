using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using UniversitySIS.Domain.Organization.Entities;
using UniversitySIS.Infrastructure.Persistence.Configurations.Common;

namespace UniversitySIS.Infrastructure.Persistence.Organization.Configurations;

internal sealed class BranchConfiguration
    : IEntityTypeConfiguration<Branch>
{
    public void Configure(
        EntityTypeBuilder<Branch> builder)
    {
        builder.ToTable("Branches", table =>
        {
            table.HasCheckConstraint(
                "CK_Branches_EffectiveDates",
                "[EffectiveTo] IS NULL OR [EffectiveTo] > [EffectiveFrom]");

            table.HasCheckConstraint(
                "CK_Branches_MainWithoutClosure",
                "[IsMain] = 0 OR [EffectiveTo] IS NULL");
        });

        builder.HasKey(x => x.Id);

        builder.Property(x => x.Id)
            .UseIdentityColumn();

        builder.Property(x => x.UniversityId)
            .IsRequired();

        builder.Property(x => x.Code)
            .HasMaxLength(Branch.CodeMaxLength)
            .UseCollation(DatabaseCollations.Code)
            .IsRequired();

        builder.Property(x => x.NameAr)
            .HasMaxLength(Branch.NameMaxLength)
            .IsRequired();

        builder.Property(x => x.NameEn)
            .HasMaxLength(Branch.NameMaxLength)
            .IsRequired();

        builder.Property(x => x.City)
            .HasMaxLength(Branch.CityMaxLength)
            .IsRequired();

        builder.Property(x => x.Address)
            .HasMaxLength(Branch.AddressMaxLength);

        builder.Property(x => x.PhoneNumber)
            .HasMaxLength(Branch.PhoneNumberMaxLength);

        builder.Property(x => x.Email)
            .HasMaxLength(Branch.EmailMaxLength);

        builder.Property(x => x.IsMain)
            .IsRequired();

        builder.Property(x => x.EffectiveFrom)
            .HasColumnType("date")
            .IsRequired();

        builder.Property(x => x.EffectiveTo)
            .HasColumnType("date")
            .IsRequired(false);

        builder.HasOne<University>()
            .WithMany()
            .HasForeignKey(x => x.UniversityId)
            .OnDelete(DeleteBehavior.Restrict);

        builder.HasIndex(x => new
        {
            x.UniversityId,
            x.Code
        })
            .IsUnique()
            .HasDatabaseName(
                "UX_Branches_UniversityId_Code");

        builder.HasIndex(x => x.UniversityId)
            .IsUnique()
            .HasFilter("[IsMain] = 1")
            .HasDatabaseName(
                "UX_Branches_Main");

        builder.Property(x => x.RowVersion)
            .IsRowVersion();

        builder.ConfigureAuditFields();
    }
}
