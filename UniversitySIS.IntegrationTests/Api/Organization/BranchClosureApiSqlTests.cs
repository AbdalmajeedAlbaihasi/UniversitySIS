using System.Net;
using System.Net.Http.Json;
using Microsoft.EntityFrameworkCore;
using UniversitySIS.Domain.Organization.Entities;
using UniversitySIS.IntegrationTests.Common;
using UniversitySIS.IntegrationTests.Infrastructure.Organization;
using Xunit;

namespace UniversitySIS.IntegrationTests.Api.Organization;

[Trait("Category", "SqlServer")]
public sealed class BranchClosureApiSqlTests(CustomWebApplicationFactory factory) : IClassFixture<CustomWebApplicationFactory>
{
    [Fact]
    public async Task Schedule_RejectOldVersion_ThenCancel()
    {
        var token = TestContext.Current.CancellationToken;
        await using var database = await SqlServerTestDatabase.CreateAsync(token);
        await OrganizationTestData.InitializeAsync(database, token);
        await using var db = database.CreateContext("1001");
        var branch = Branch.Create("TEST03", "فرع عدن", "Aden Branch", "Aden", new DateOnly(2020, 1, 1));
        db.Set<Branch>().Add(branch);
        await db.SaveChangesAsync(token);

        using var identity = factory.WithPermissions($"branch.closure.schedule:{branch.Id}", $"branch.closure.cancel:{branch.Id}");
        using var host = identity.WithTestDatabase(database);
        using var client = host.CreateHttpsClient();
        var url = $"/api/v1/branches/{branch.Id}/closure";
        var rowVersion = Convert.ToBase64String(branch.RowVersion);
        var effectiveTo = DateOnly.FromDateTime(DateTime.UtcNow.AddDays(14));
        using var scheduled = await client.PutAsJsonAsync(url, new { effectiveTo, rowVersion }, token);
        Assert.Equal(HttpStatusCode.NoContent, scheduled.StatusCode);

        await using var reader = database.CreateContext("1001");
        var query = reader.Set<Branch>().AsNoTracking().Where(b => b.Id == branch.Id);
        var saved = await query.SingleAsync(token);
        Assert.Equal<DateOnly?>(effectiveTo, saved.EffectiveTo);
        Assert.False(string.IsNullOrWhiteSpace(saved.UpdatedBy));
        Assert.NotEqual(rowVersion, Convert.ToBase64String(saved.RowVersion));

        using var stale = await client.PostAsJsonAsync(url + "/cancel", new { rowVersion }, token);
        Assert.Equal(HttpStatusCode.Conflict, stale.StatusCode);
        rowVersion = Convert.ToBase64String(saved.RowVersion);
        using var cancelled = await client.PostAsJsonAsync(url + "/cancel", new { rowVersion }, token);
        Assert.Equal(HttpStatusCode.NoContent, cancelled.StatusCode);
        Assert.Null((await query.SingleAsync(token)).EffectiveTo);
    }

    [Fact]
    public async Task MainBranch_CannotClose()
    {
        var token = TestContext.Current.CancellationToken;
        await using var database = await SqlServerTestDatabase.CreateAsync(token);
        await OrganizationTestData.InitializeAsync(database, token);
        await using var db = database.CreateContext("1001");
        var main = await db.Set<Branch>().AsNoTracking().SingleAsync(b => b.IsMain, token);
        using var identity = factory.WithPermissions("branch.closure.schedule.all");
        using var host = identity.WithTestDatabase(database);
        using var client = host.CreateHttpsClient();
        var body = new { effectiveTo = DateOnly.FromDateTime(DateTime.UtcNow.AddDays(14)), rowVersion = Convert.ToBase64String(main.RowVersion) };
        using var response = await client.PutAsJsonAsync($"/api/v1/branches/{main.Id}/closure", body, token);
        Assert.Equal(HttpStatusCode.UnprocessableEntity, response.StatusCode);
    }
}
