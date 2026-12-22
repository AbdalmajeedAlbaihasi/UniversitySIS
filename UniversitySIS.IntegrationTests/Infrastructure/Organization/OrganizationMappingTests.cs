using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata;
using UniversitySIS.Domain.Organization.Entities;
using UniversitySIS.Infrastructure.Persistence;
using Xunit;

namespace UniversitySIS.IntegrationTests
    .Infrastructure.Organization;

public sealed class OrganizationMappingTests
{
    private static UniversityDbContext CreateContext()
    {
        var options =
            new DbContextOptionsBuilder<UniversityDbContext>()
                .UseSqlServer(
                    "Server=127.0.0.1,1;" +
                    "Database=UniversitySIS_MappingTests;" +
                    "Integrated Security=True;" +
                    "Encrypt=True;" +
                    "Connect Timeout=1;")
                .Options;

        return new UniversityDbContext(options);
    }

    [Fact]
    public void Model_ShouldContainOrganizationEntities()
    {
        using var context = CreateContext();

        Assert.NotNull(
            context.Model.FindEntityType(typeof(University)));

        Assert.NotNull(
            context.Model.FindEntityType(typeof(UniversitySettings)));

        Assert.NotNull(
            context.Model.FindEntityType(typeof(Branch)));
    }

    [Theory]
    [InlineData(typeof(University), "Universities")]
    [InlineData(typeof(UniversitySettings), "UniversitySettings")]
    [InlineData(typeof(Branch), "Branches")]
    public void Entity_ShouldMapToExpectedTable(
        Type entityType,
        string expectedTable)
    {
        using var context = CreateContext();

        var entity = context.Model.FindEntityType(entityType)!;

        Assert.Equal(expectedTable, entity.GetTableName());
    }

    [Fact]
    public void University_Id_ShouldNotBeGenerated()
    {
        using var context = CreateContext();

        var entity =
            context.Model.FindEntityType(typeof(University))!;

        var property =
            entity.FindProperty(nameof(University.Id))!;

        Assert.Equal(
            ValueGenerated.Never,
            property.ValueGenerated);
    }

    [Fact]
    public void University_ShouldHaveUniqueCode()
    {
        using var context = CreateContext();

        var entity =
            context.Model.FindEntityType(typeof(University))!;

        Assert.Contains(
            entity.GetIndexes(),
            index => index.IsUnique &&
                     index.GetDatabaseName() ==
                     "UX_Universities_Code");
    }

    [Fact]
    public void UniversitySettings_ShouldUseSharedPrimaryKey()
    {
        using var context = CreateContext();

        var entity = context.Model.FindEntityType(
            typeof(UniversitySettings))!;

        var primaryKey = entity.FindPrimaryKey()!;

        var foreignKey =
            Assert.Single(entity.GetForeignKeys());

        Assert.True(foreignKey.IsUnique);

        Assert.Equal(
            typeof(University),
            foreignKey.PrincipalEntityType.ClrType);

        Assert.Same(
            Assert.Single(primaryKey.Properties),
            Assert.Single(foreignKey.Properties));

        Assert.Equal(
            DeleteBehavior.Restrict,
            foreignKey.DeleteBehavior);
    }

    [Fact]
    public void UniversitySettings_Id_ShouldMapToUniversityId()
    {
        using var context = CreateContext();

        var entity = context.Model.FindEntityType(
            typeof(UniversitySettings))!;

        var property =
            entity.FindProperty(nameof(UniversitySettings.Id))!;

        var table = StoreObjectIdentifier.Table(
            entity.GetTableName()!,
            entity.GetSchema());

        Assert.Equal(
            "UniversityId",
            property.GetColumnName(table));
    }

    [Fact]
    public void Branch_ShouldBelongToUniversity()
    {
        using var context = CreateContext();

        var entity =
            context.Model.FindEntityType(typeof(Branch))!;

        var foreignKey =
            Assert.Single(entity.GetForeignKeys());

        Assert.False(foreignKey.IsUnique);

        Assert.Equal(
            typeof(University),
            foreignKey.PrincipalEntityType.ClrType);

        Assert.Equal(
            nameof(Branch.UniversityId),
            Assert.Single(foreignKey.Properties).Name);

        Assert.Equal(
            DeleteBehavior.Restrict,
            foreignKey.DeleteBehavior);
    }

    [Fact]
    public void Branch_ShouldHaveUniqueCompositeCodeIndex()
    {
        using var context = CreateContext();

        var entity =
            context.Model.FindEntityType(typeof(Branch))!;

        var index = entity.GetIndexes().Single(
            x => x.GetDatabaseName() ==
                 "UX_Branches_UniversityId_Code");

        Assert.True(index.IsUnique);

        Assert.Equal(
            new[]
            {
                nameof(Branch.UniversityId),
                nameof(Branch.Code)
            },
            index.Properties.Select(x => x.Name));
    }

    [Fact]
    public void Branch_ShouldHaveFilteredMainIndex()
    {
        using var context = CreateContext();

        var entity =
            context.Model.FindEntityType(typeof(Branch))!;

        var index = entity.GetIndexes().Single(
            x => x.GetDatabaseName() ==
                 "UX_Branches_Main");

        Assert.True(index.IsUnique);

        Assert.Equal(
            "[IsMain] = 1",
            index.GetFilter());

        Assert.Equal(
            nameof(Branch.UniversityId),
            Assert.Single(index.Properties).Name);
    }

    [Theory]
    [InlineData(typeof(University))]
    [InlineData(typeof(UniversitySettings))]
    [InlineData(typeof(Branch))]
    public void Entity_ShouldConfigureRowVersion(
        Type entityType)
    {
        using var context = CreateContext();

        var entity = context.Model.FindEntityType(entityType)!;

        var property =
            entity.FindProperty("RowVersion")!;

        Assert.True(property.IsConcurrencyToken);

        Assert.Equal(
            ValueGenerated.OnAddOrUpdate,
            property.ValueGenerated);
    }

    [Theory]
    [InlineData(typeof(University))]
    [InlineData(typeof(UniversitySettings))]
    [InlineData(typeof(Branch))]
    public void Entity_ShouldRequireCreationAuditFields(
        Type entityType)
    {
        using var context = CreateContext();

        var entity = context.Model.FindEntityType(entityType)!;

        Assert.False(
            entity.FindProperty("CreatedAt")!.IsNullable);

        Assert.False(
            entity.FindProperty("CreatedBy")!.IsNullable);

        Assert.True(
            entity.FindProperty("UpdatedAt")!.IsNullable);

        Assert.True(
            entity.FindProperty("UpdatedBy")!.IsNullable);
    }

    [Fact]
    public void Branch_ShouldRespectConfiguredMaxLengths()
    {
        using var context = CreateContext();

        var entity =
            context.Model.FindEntityType(typeof(Branch))!;

        Assert.Equal(
            Branch.CodeMaxLength,
            entity.FindProperty(nameof(Branch.Code))!
                .GetMaxLength());

        Assert.Equal(
            Branch.NameMaxLength,
            entity.FindProperty(nameof(Branch.NameAr))!
                .GetMaxLength());

        Assert.Equal(
            Branch.CityMaxLength,
            entity.FindProperty(nameof(Branch.City))!
                .GetMaxLength());
    }

    [Fact]
    public void GeneratedSql_ShouldContainExpectedConstraints()
    {
        using var context = CreateContext();

        var sql = context.Database.GenerateCreateScript();

        Assert.Contains(
            "CK_Universities_SingleUniversity",
            sql);

        Assert.Contains(
            "CK_Branches_EffectiveDates",
            sql);

        Assert.Contains(
            "CK_Branches_MainWithoutClosure",
            sql);

        Assert.Contains("UX_Branches_Main", sql);
    }
}
