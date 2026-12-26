using Microsoft.EntityFrameworkCore;
using UniversitySIS.Domain.Organization.Entities;
using UniversitySIS.Infrastructure.Persistence.Initializations;
using UniversitySIS.IntegrationTests.Common;
using Xunit;

namespace UniversitySIS.IntegrationTests.Infrastructure.Organization;

[Trait("Category", "SqlServer")]
public sealed class BranchAuditingSqlTests
{
    private sealed class TestClock(DateTimeOffset now) : TimeProvider
    {
        public override DateTimeOffset GetUtcNow() => now;
    }

    private static async Task InitializeAsync(SqlServerTestDatabase database, CancellationToken token)
    {
        var options = OrganizationTestData.CreateOptions();

        var clock = new TestClock(new DateTimeOffset(2026, 1, 1, 8, 0, 0, TimeSpan.Zero));
        var initializer = new UniversityDatabaseInitializer(database.ConnectionString, clock);

        await initializer.InitializeAsync(options, token);
    }

    [Fact]
    public async Task Update_ShouldPersistEditorAndPreserveCreationInformation()
    {
        var token = TestContext.Current.CancellationToken;

        await using var database = await SqlServerTestDatabase.CreateAsync(token);
        await InitializeAsync(database, token);

        var updateTime = new DateTimeOffset(2026, 2, 1, 10, 0, 0, TimeSpan.Zero);
        var clock = new TestClock(updateTime);

        await using (var context = database.CreateContext("1001", clock))
        {
            var branch = await context.Set<Branch>().SingleAsync(token);

            context.Entry(branch).Property(x => x.City).CurrentValue = "عدن";

            await context.SaveChangesAsync(token);
        }

        await using var verification = database.CreateContext();

        var saved = await verification.Set<Branch>().AsNoTracking().SingleAsync(token);

        Assert.Equal("عدن", saved.City);
        Assert.Equal("system:bootstrap", saved.CreatedBy);
        Assert.Equal(new DateTimeOffset(2026, 1, 1, 8, 0, 0, TimeSpan.Zero), saved.CreatedAt);
        Assert.Equal("1001", saved.UpdatedBy);
        Assert.Equal(updateTime, saved.UpdatedAt);
    }

    [Fact]
    public async Task Update_ShouldPreventModificationOfCreationInformation()
    {
        var token = TestContext.Current.CancellationToken;

        await using var database = await SqlServerTestDatabase.CreateAsync(token);
        await InitializeAsync(database, token);

        DateTimeOffset originalCreatedAt;
        string? originalCreatedBy;

        await using (var context = database.CreateContext("1001"))
        {
            var branch = await context.Set<Branch>().SingleAsync(token);

            originalCreatedAt = branch.CreatedAt;
            originalCreatedBy = branch.CreatedBy;

            var entry = context.Entry(branch);

            entry.Property(x => x.City).CurrentValue = "عدن";
            entry.Property(x => x.CreatedBy).CurrentValue = "9999";
            entry.Property(x => x.CreatedAt).CurrentValue = DateTimeOffset.UnixEpoch;

            await context.SaveChangesAsync(token);
        }

        await using var verification = database.CreateContext();

        var saved = await verification.Set<Branch>().AsNoTracking().SingleAsync(token);

        Assert.Equal("عدن", saved.City);
        Assert.Equal(originalCreatedBy, saved.CreatedBy);
        Assert.Equal(originalCreatedAt, saved.CreatedAt);
        Assert.Equal("1001", saved.UpdatedBy);
        Assert.NotNull(saved.UpdatedAt);
    }

    [Fact]
    public async Task MultipleUpdates_ShouldRecordTheLastEditor()
    {
        var token = TestContext.Current.CancellationToken;

        await using var database = await SqlServerTestDatabase.CreateAsync(token);
        await InitializeAsync(database, token);

        var firstTime = new DateTimeOffset(2026, 2, 1, 10, 0, 0, TimeSpan.Zero);
        var secondTime = firstTime.AddDays(1);

        await using (var context = database.CreateContext("1001", new TestClock(firstTime)))
        {
            var branch = await context.Set<Branch>().SingleAsync(token);

            context.Entry(branch).Property(x => x.City).CurrentValue = "عدن";

            await context.SaveChangesAsync(token);
        }

        await using (var context = database.CreateContext("1002", new TestClock(secondTime)))
        {
            var branch = await context.Set<Branch>().SingleAsync(token);

            Assert.Equal("1001", branch.UpdatedBy);
            Assert.Equal(firstTime, branch.UpdatedAt);

            context.Entry(branch).Property(x => x.City).CurrentValue = "تعز";

            await context.SaveChangesAsync(token);
        }

        await using var verification = database.CreateContext();

        var saved = await verification.Set<Branch>().AsNoTracking().SingleAsync(token);

        Assert.Equal("تعز", saved.City);
        Assert.Equal("system:bootstrap", saved.CreatedBy);
        Assert.Equal("1002", saved.UpdatedBy);
        Assert.Equal(secondTime, saved.UpdatedAt);
    }

    [Fact]
    public async Task SaveWithoutChanges_ShouldNotUpdateAuditInformation()
    {
        var token = TestContext.Current.CancellationToken;

        await using var database = await SqlServerTestDatabase.CreateAsync(token);
        await InitializeAsync(database, token);

        await using (var context = database.CreateContext("1001"))
        {
            var branch = await context.Set<Branch>().SingleAsync(token);

            Assert.Equal(EntityState.Unchanged, context.Entry(branch).State);

            var affectedRows = await context.SaveChangesAsync(token);

            Assert.Equal(0, affectedRows);
        }

        await using var verification = database.CreateContext();

        var saved = await verification.Set<Branch>().AsNoTracking().SingleAsync(token);

        Assert.Equal("صنعاء", saved.City);
        Assert.Equal("system:bootstrap", saved.CreatedBy);
        Assert.Null(saved.UpdatedBy);
        Assert.Null(saved.UpdatedAt);
    }
}
