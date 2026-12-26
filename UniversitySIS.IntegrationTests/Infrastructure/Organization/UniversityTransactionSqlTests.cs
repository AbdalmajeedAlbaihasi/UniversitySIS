using Microsoft.Data.SqlClient;
using Microsoft.EntityFrameworkCore;
using UniversitySIS.Domain.Organization.Entities;
using UniversitySIS.Infrastructure.Persistence.Initializations;
using UniversitySIS.IntegrationTests.Common;
using Xunit;

namespace UniversitySIS.IntegrationTests.Infrastructure.Organization;

[Trait("Category", "SqlServer")]
public sealed class UniversityTransactionSqlTests
{
    [Fact]
    public async Task InitializeAsync_WhenBranchInsertFails_ShouldRollbackEverything()
    {
        var token = TestContext.Current.CancellationToken;

        await using var database = await SqlServerTestDatabase.CreateAsync(token);

        await using (var context = database.CreateContext())
        {
            await context.Database.ExecuteSqlRawAsync(
                "ALTER TABLE dbo.Branches ADD CONSTRAINT CK_Test_RejectMain CHECK (IsMain = 0)", token);
        }

        var initializer = new UniversityDatabaseInitializer(database.ConnectionString, TimeProvider.System);

        var exception = await Assert.ThrowsAsync<DbUpdateException>(
            () => initializer.InitializeAsync(OrganizationTestData.CreateOptions(), token));

        var sqlException = Assert.IsType<SqlException>(exception.InnerException);

        Assert.Equal(547, sqlException.Number);
        Assert.Contains("CK_Test_RejectMain", sqlException.Message);

        await using var verification = database.CreateContext();

        Assert.Equal(0, await verification.Set<University>().CountAsync(token));
        Assert.Equal(0, await verification.Set<UniversitySettings>().CountAsync(token));
        Assert.Equal(0, await verification.Set<Branch>().CountAsync(token));
    }

    [Fact]
    public async Task InitializeAsync_AfterFailure_ShouldAllowSuccessfulRetry()
    {
        var token = TestContext.Current.CancellationToken;

        await using var database = await SqlServerTestDatabase.CreateAsync(token);

        var initializer = new UniversityDatabaseInitializer(database.ConnectionString, TimeProvider.System);

        await using (var context = database.CreateContext())
        {
            await context.Database.ExecuteSqlRawAsync(
                "ALTER TABLE dbo.Branches ADD CONSTRAINT CK_Test_RejectMain CHECK (IsMain = 0)", token);

            await Assert.ThrowsAsync<DbUpdateException>(
                () => initializer.InitializeAsync(OrganizationTestData.CreateOptions(), token));

            await context.Database.ExecuteSqlRawAsync(
                "ALTER TABLE dbo.Branches DROP CONSTRAINT CK_Test_RejectMain", token);
        }

        var created = await initializer.InitializeAsync(OrganizationTestData.CreateOptions(), token);

        Assert.True(created);

        await using var verification = database.CreateContext();

        Assert.Equal(1, await verification.Set<University>().CountAsync(token));
        Assert.Equal(1, await verification.Set<UniversitySettings>().CountAsync(token));
        Assert.Equal(1, await verification.Set<Branch>().CountAsync(token));
    }
}
