using Microsoft.EntityFrameworkCore;
using UniversitySIS.Domain.Organization.Entities;
using UniversitySIS.IntegrationTests.Common;
using Xunit;

namespace UniversitySIS.IntegrationTests.Infrastructure.Organization;

[Trait("Category", "SqlServer")]
public sealed class BranchConcurrencySqlTests
{
    [Fact]
    public async Task Update_ShouldGenerateNewRowVersion()
    {
        var token = TestContext.Current.CancellationToken;

        await using var database = await SqlServerTestDatabase.CreateAsync(token);
        await OrganizationTestData.InitializeAsync(database, token);

        await using var context = database.CreateContext("1001");

        var branch = await context.Set<Branch>().SingleAsync(token);
        var originalVersion = branch.RowVersion.ToArray();

        Assert.Equal(8, originalVersion.Length);

        context.Entry(branch).Property(x => x.City).CurrentValue = "عدن";

        await context.SaveChangesAsync(token);

        Assert.Equal(8, branch.RowVersion.Length);
        Assert.False(originalVersion.SequenceEqual(branch.RowVersion));

        await using var verification = database.CreateContext();

        var saved = await verification.Set<Branch>().AsNoTracking().SingleAsync(token);

        Assert.Equal(branch.RowVersion, saved.RowVersion);
    }

    [Fact]
    public async Task ConcurrentUpdates_ShouldRejectSecondEmployee()
    {
        var token = TestContext.Current.CancellationToken;

        await using var database = await SqlServerTestDatabase.CreateAsync(token);
        await OrganizationTestData.InitializeAsync(database, token);

        await using var firstContext = database.CreateContext("1001");
        await using var secondContext = database.CreateContext("1002");

        var firstBranch = await firstContext.Set<Branch>().SingleAsync(token);
        var secondBranch = await secondContext.Set<Branch>().SingleAsync(token);

        Assert.Equal(firstBranch.RowVersion, secondBranch.RowVersion);

        firstContext.Entry(firstBranch).Property(x => x.City).CurrentValue = "عدن";
        secondContext.Entry(secondBranch).Property(x => x.City).CurrentValue = "تعز";

        await firstContext.SaveChangesAsync(token);

        await Assert.ThrowsAsync<DbUpdateConcurrencyException>(
            () => secondContext.SaveChangesAsync(token));

        await using var verification = database.CreateContext();

        var saved = await verification.Set<Branch>().AsNoTracking().SingleAsync(token);

        Assert.Equal("عدن", saved.City);
        Assert.Equal("1001", saved.UpdatedBy);
        Assert.Equal(firstBranch.RowVersion, saved.RowVersion);
    }

    [Fact]
    public async Task ConcurrentUpdates_OnDifferentProperties_ShouldStillDetectConflict()
    {
        var token = TestContext.Current.CancellationToken;

        await using var database = await SqlServerTestDatabase.CreateAsync(token);
        await OrganizationTestData.InitializeAsync(database, token);

        await using var firstContext = database.CreateContext("1001");
        await using var secondContext = database.CreateContext("1002");

        var firstBranch = await firstContext.Set<Branch>().SingleAsync(token);
        var secondBranch = await secondContext.Set<Branch>().SingleAsync(token);

        firstContext.Entry(firstBranch).Property(x => x.City).CurrentValue = "عدن";
        secondContext.Entry(secondBranch).Property(x => x.NameAr).CurrentValue = "المقر الجامعي";

        await firstContext.SaveChangesAsync(token);

        await Assert.ThrowsAsync<DbUpdateConcurrencyException>(
            () => secondContext.SaveChangesAsync(token));

        await using var verification = database.CreateContext();

        var saved = await verification.Set<Branch>().AsNoTracking().SingleAsync(token);

        Assert.Equal("عدن", saved.City);
        Assert.Equal("الفرع الرئيسي", saved.NameAr);
        Assert.Equal("1001", saved.UpdatedBy);
    }
}
