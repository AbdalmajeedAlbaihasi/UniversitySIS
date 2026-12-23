using Microsoft.Data.SqlClient;
using Microsoft.EntityFrameworkCore;
using UniversitySIS.Domain.Organization.Entities;
using UniversitySIS.Infrastructure.Persistence;
using UniversitySIS.IntegrationTests.Common;
using Xunit;

namespace UniversitySIS.IntegrationTests.Infrastructure.Organization;

[Trait("Category", "SqlServer")]
public sealed class BranchConstraintsSqlTests
{
    private static Task<int> InsertBranchAsync(UniversityDbContext context, string code, bool isMain,
        long universityId, DateTime? effectiveTo, CancellationToken token)
    {
        return context.Database.ExecuteSqlInterpolatedAsync($"""
            INSERT INTO dbo.Branches
            (UniversityId, Code, NameAr, NameEn, City, IsMain, EffectiveFrom, EffectiveTo, CreatedAt, CreatedBy)
            VALUES
            ({universityId}, {code}, N'فرع تجريبي', N'Test Branch', N'عدن',
             {isMain}, '20200101', {effectiveTo}, SYSDATETIMEOFFSET(), N'1001')
            """, token);
    }

    [Fact]
    public async Task InsertBranch_WithValidData_ShouldSucceed()
    {
        var token = TestContext.Current.CancellationToken;

        await using var database = await SqlServerTestDatabase.CreateAsync(token);
        await OrganizationTestData.InitializeAsync(database, token);

        await using var context = database.CreateContext();

        var affected = await InsertBranchAsync(context, "ADEN", false, 1, null, token);

        Assert.Equal(1, affected);
        Assert.Equal(2, await context.Set<Branch>().CountAsync(token));
    }

    [Theory]
    [InlineData("MAIN")]
    [InlineData("main")]
    [InlineData("Main")]
    public async Task InsertBranch_WithDuplicateCode_ShouldFail(string code)
    {
        var token = TestContext.Current.CancellationToken;

        await using var database = await SqlServerTestDatabase.CreateAsync(token);
        await OrganizationTestData.InitializeAsync(database, token);

        await using var context = database.CreateContext();

        var exception = await Assert.ThrowsAsync<SqlException>(
            () => InsertBranchAsync(context, code, false, 1, null, token));

        Assert.Contains(exception.Number, new[] { 2601, 2627 });
        Assert.Contains("UX_Branches_UniversityId_Code", exception.Message);

        Assert.Equal(1, await context.Set<Branch>().CountAsync(token));
    }

    [Fact]
    public async Task InsertSecondMainBranch_ShouldFail()
    {
        var token = TestContext.Current.CancellationToken;

        await using var database = await SqlServerTestDatabase.CreateAsync(token);
        await OrganizationTestData.InitializeAsync(database, token);

        await using var context = database.CreateContext();

        var exception = await Assert.ThrowsAsync<SqlException>(
            () => InsertBranchAsync(context, "ADEN", true, 1, null, token));

        Assert.Contains(exception.Number, new[] { 2601, 2627 });
        Assert.Contains("UX_Branches_Main", exception.Message);

        Assert.Equal(1, await context.Set<Branch>().CountAsync(x => x.IsMain, token));
    }

    [Fact]
    public async Task InsertBranch_WithUnknownUniversity_ShouldFail()
    {
        var token = TestContext.Current.CancellationToken;

        await using var database = await SqlServerTestDatabase.CreateAsync(token);
        await OrganizationTestData.InitializeAsync(database, token);

        await using var context = database.CreateContext();

        var exception = await Assert.ThrowsAsync<SqlException>(
            () => InsertBranchAsync(context, "ADEN", false, 999, null, token));

        Assert.Equal(547, exception.Number);
        Assert.Contains("FK_Branches_Universities_UniversityId", exception.Message);
    }

    [Fact]
    public async Task InsertBranch_WithInvalidDates_ShouldFail()
    {
        var token = TestContext.Current.CancellationToken;

        await using var database = await SqlServerTestDatabase.CreateAsync(token);
        await OrganizationTestData.InitializeAsync(database, token);

        await using var context = database.CreateContext();

        var invalidDate = new DateTime(2019, 1, 1);

        var exception = await Assert.ThrowsAsync<SqlException>(
            () => InsertBranchAsync(context, "ADEN", false, 1, invalidDate, token));

        Assert.Equal(547, exception.Number);
        Assert.Contains("CK_Branches_EffectiveDates", exception.Message);
    }

    [Fact]
    public async Task CloseMainBranch_ShouldFail()
    {
        var token = TestContext.Current.CancellationToken;

        await using var database = await SqlServerTestDatabase.CreateAsync(token);
        await OrganizationTestData.InitializeAsync(database, token);

        await using var context = database.CreateContext();

        var exception = await Assert.ThrowsAsync<SqlException>(() =>
            context.Database.ExecuteSqlRawAsync(
                "UPDATE dbo.Branches SET EffectiveTo = '20300101' WHERE IsMain = 1", token));

        Assert.Equal(547, exception.Number);
        Assert.Contains("CK_Branches_MainWithoutClosure", exception.Message);

        var branch = await context.Set<Branch>().AsNoTracking().SingleAsync(token);

        Assert.Null(branch.EffectiveTo);
    }
}
