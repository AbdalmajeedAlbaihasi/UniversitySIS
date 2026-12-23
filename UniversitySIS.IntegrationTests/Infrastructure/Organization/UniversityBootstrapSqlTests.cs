using Microsoft.EntityFrameworkCore;
using UniversitySIS.Domain.Organization.Entities;
using UniversitySIS.Infrastructure.Persistence.Initializations;
using UniversitySIS.IntegrationTests.Common;
using Xunit;
using static UniversitySIS.IntegrationTests.Infrastructure.Organization.OrganizationTestData;

namespace UniversitySIS.IntegrationTests.Infrastructure.Organization;

[Trait("Category", "SqlServer")]
public sealed class UniversityBootstrapSqlTests
{
    

    [Fact]
    public async Task Migrations_ShouldApplySuccessfully()
    {
        var token = TestContext.Current.CancellationToken;

        await using var database = await SqlServerTestDatabase.CreateAsync(token);
        await using var context = database.CreateContext();

        var applied = await context.Database.GetAppliedMigrationsAsync(token);
        var pending = await context.Database.GetPendingMigrationsAsync(token);

        Assert.Contains("20261223194054_InitialOrganization", applied);
        Assert.Empty(pending);
    }

    [Fact]
    public async Task InitializeAsync_ShouldCreateUniversitySettingsAndMainBranch()
    {
        var token = TestContext.Current.CancellationToken;

        await using var database = await SqlServerTestDatabase.CreateAsync(token);

        var initializer = new UniversityDatabaseInitializer(database.ConnectionString, TimeProvider.System);
        var created = await initializer.InitializeAsync(CreateOptions(), token);

        Assert.True(created);

        await using var context = database.CreateContext();

        var university = await context.Set<University>().AsNoTracking().SingleAsync(token);
        var settings = await context.Set<UniversitySettings>().AsNoTracking().SingleAsync(token);
        var branch = await context.Set<Branch>().AsNoTracking().SingleAsync(token);

        Assert.Equal(1L, university.Id);
        Assert.Equal("DEMO", university.Code);
        Assert.Equal("الجامعة التجريبية", university.NameAr);
        Assert.Equal("Demo University", university.NameEn);
        Assert.True(university.IsActive);

        Assert.Equal(university.Id, settings.Id);
        Assert.Equal("ar", settings.DefaultLanguage);
        Assert.Equal("Asia/Aden", settings.TimeZoneId);

        Assert.Equal(university.Id, branch.UniversityId);
        Assert.Equal("MAIN", branch.Code);
        Assert.Equal("الفرع الرئيسي", branch.NameAr);
        Assert.Equal("Main Branch", branch.NameEn);
        Assert.Equal("صنعاء", branch.City);
        Assert.True(branch.IsMain);
        Assert.Equal(new DateOnly(2020, 1, 1), branch.EffectiveFrom);
        Assert.Null(branch.EffectiveTo);
    }

    [Fact]
    public async Task InitializeAsync_WhenCalledTwice_ShouldNotDuplicateData()
    {
        var token = TestContext.Current.CancellationToken;

        await using var database = await SqlServerTestDatabase.CreateAsync(token);

        var initializer = new UniversityDatabaseInitializer(database.ConnectionString, TimeProvider.System);

        var firstResult = await initializer.InitializeAsync(CreateOptions(), token);
        var secondResult = await initializer.InitializeAsync(CreateOptions(), token);

        Assert.True(firstResult);
        Assert.False(secondResult);

        await using var context = database.CreateContext();

        Assert.Equal(1, await context.Set<University>().CountAsync(token));
        Assert.Equal(1, await context.Set<UniversitySettings>().CountAsync(token));
        Assert.Equal(1, await context.Set<Branch>().CountAsync(token));
        Assert.Equal(1, await context.Set<Branch>().CountAsync(x => x.IsMain, token));
    }

    [Fact]
    public async Task InitializeAsync_ShouldPersistBootstrapAuditInformation()
    {
        var token = TestContext.Current.CancellationToken;

        await using var database = await SqlServerTestDatabase.CreateAsync(token);

        var initializer = new UniversityDatabaseInitializer(database.ConnectionString, TimeProvider.System);

        var before = DateTimeOffset.UtcNow;

        await initializer.InitializeAsync(CreateOptions(), token);

        var after = DateTimeOffset.UtcNow;

        await using var context = database.CreateContext();

        var university = await context.Set<University>().AsNoTracking().SingleAsync(token);
        var settings = await context.Set<UniversitySettings>().AsNoTracking().SingleAsync(token);
        var branch = await context.Set<Branch>().AsNoTracking().SingleAsync(token);

        Assert.Equal("system:bootstrap", university.CreatedBy);
        Assert.Equal("system:bootstrap", settings.CreatedBy);
        Assert.Equal("system:bootstrap", branch.CreatedBy);

        Assert.InRange(university.CreatedAt, before, after);
        Assert.InRange(settings.CreatedAt, before, after);
        Assert.InRange(branch.CreatedAt, before, after);

        Assert.Null(university.UpdatedAt);
        Assert.Null(university.UpdatedBy);

        Assert.Null(settings.UpdatedAt);
        Assert.Null(settings.UpdatedBy);

        Assert.Null(branch.UpdatedAt);
        Assert.Null(branch.UpdatedBy);
    }
}
