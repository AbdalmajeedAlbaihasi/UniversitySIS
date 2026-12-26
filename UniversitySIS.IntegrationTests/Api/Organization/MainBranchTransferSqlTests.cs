using System.Net;
using System.Net.Http.Json;
using Microsoft.EntityFrameworkCore;
using UniversitySIS.Application.Organization.DTOs.Branches;
using UniversitySIS.Domain.Organization.Entities;
using UniversitySIS.Infrastructure.Persistence;
using UniversitySIS.Infrastructure.Persistence.Organization.Repositories;
using UniversitySIS.IntegrationTests.Common;
using UniversitySIS.IntegrationTests.Infrastructure.Organization;
using Xunit;

namespace UniversitySIS.IntegrationTests.Api.Organization;

[Trait("Category", "SqlServer")]
public sealed class MainBranchTransferSqlTests(CustomWebApplicationFactory factory) : IClassFixture<CustomWebApplicationFactory>
{
    private const string Url = "/api/v1/branches/main/transfer";

    private static async Task<TransferMainBranchDto> SeedAsync(UniversityDbContext db, CancellationToken token)
    {
        var main = await db.Set<Branch>().AsNoTracking().SingleAsync(b => b.IsMain, token);
        var target = Branch.Create("TR05", "فرع عدن", "Aden", "Aden", new DateOnly(2020, 1, 1));
        db.Set<Branch>().Add(target);
        await db.SaveChangesAsync(token);
        return new(main.Id, target.Id, Convert.ToBase64String(main.RowVersion), Convert.ToBase64String(target.RowVersion));
    }

    [Fact]
    public async Task Transfer_PersistsBothUpdates_AndRejectsReplay()
    {
        var token = TestContext.Current.CancellationToken;
        await using var database = await SqlServerTestDatabase.CreateAsync(token);
        await OrganizationTestData.InitializeAsync(database, token);
        await using var seed = database.CreateContext("1001");
        var request = await SeedAsync(seed, token);
        using var identity = factory.WithPermissions("branch.main.transfer.all");
        using var host = identity.WithTestDatabase(database);
        using var client = host.CreateHttpsClient();
        using var response = await client.PostAsJsonAsync(Url, request, token);
        Assert.Equal(HttpStatusCode.NoContent, response.StatusCode);
        using var replay = await client.PostAsJsonAsync(Url, request, token);
        Assert.Equal(HttpStatusCode.Conflict, replay.StatusCode);

        await using var reader = database.CreateContext("1001");
        var rows = reader.Set<Branch>().AsNoTracking();
        var main = await rows.SingleAsync(b => b.IsMain, token);
        var previous = await rows.SingleAsync(b => b.Id == request.CurrentBranchId, token);
        Assert.Equal(request.TargetBranchId, main.Id);
        Assert.False(previous.IsMain);
        Assert.NotEqual(request.CurrentRowVersion, Convert.ToBase64String(previous.RowVersion));
        Assert.NotEqual(request.TargetRowVersion, Convert.ToBase64String(main.RowVersion));
        Assert.False(string.IsNullOrWhiteSpace(main.UpdatedBy));
        Assert.False(string.IsNullOrWhiteSpace(previous.UpdatedBy));
    }

    [Fact]
    public async Task SecondWriteFails_RestoresOriginalMainAndVersions()
    {
        var token = TestContext.Current.CancellationToken;
        await using var database = await SqlServerTestDatabase.CreateAsync(token);
        await OrganizationTestData.InitializeAsync(database, token);
        await using var seed = database.CreateContext("1001");
        var request = await SeedAsync(seed, token);
        const string sql = "ALTER TABLE [dbo].[Branches] ADD CONSTRAINT [CK_Test_BlockPromotion05] CHECK ([IsMain] = 0 OR [Code] <> N'TR05')";
        await seed.Database.ExecuteSqlRawAsync(sql, token);
        await using var writer = database.CreateContext("1001");
        var store = new MainBranchTransferStore(writer, TimeProvider.System);
        var error = await Assert.ThrowsAsync<DbUpdateException>(() => store.TransferAsync(request, token));
        Assert.Contains("CK_Test_BlockPromotion05", error.ToString());

        await using var reader = database.CreateContext("1001");
        var rows = reader.Set<Branch>().AsNoTracking();
        var main = await rows.SingleAsync(b => b.IsMain, token);
        var target = await rows.SingleAsync(b => b.Id == request.TargetBranchId, token);
        Assert.Equal(request.CurrentBranchId, main.Id);
        Assert.False(target.IsMain);
        Assert.Equal(request.CurrentRowVersion, Convert.ToBase64String(main.RowVersion));
        Assert.Equal(request.TargetRowVersion, Convert.ToBase64String(target.RowVersion));
    }
}
