using Microsoft.EntityFrameworkCore;
using System.Net;
using System.Net.Http.Json;
using System.Text.Json;
using UniversitySIS.API.Security.Permissions;
using UniversitySIS.Application.Organization.DTOs.Branches;
using UniversitySIS.Domain.Organization.Entities;
using UniversitySIS.IntegrationTests.Common;
using UniversitySIS.IntegrationTests.Infrastructure.Organization;
using Xunit;

namespace UniversitySIS.IntegrationTests.Api.Organization;

[Trait("Category", "SqlServer")]
public sealed class BranchReadApiSqlTests(CustomWebApplicationFactory factory)
    : IClassFixture<CustomWebApplicationFactory>
{
    private const string Endpoint = "/api/v1/branches";

    private static async Task<long> PrepareDataAsync(SqlServerTestDatabase database, CancellationToken token)
    {
        await OrganizationTestData.InitializeAsync(database, token);

        await using var context = database.CreateContext();

        await context.Database.ExecuteSqlRawAsync("""
            INSERT INTO dbo.Branches
            (UniversityId, Code, NameAr, NameEn, City, IsMain, EffectiveFrom, EffectiveTo, CreatedAt, CreatedBy)
            VALUES
            (1, N'ADN', N'فرع عدن', N'Aden Branch', N'عدن', 0, '20210101', NULL, SYSDATETIMEOFFSET(), N'1001'),
            (1, N'TAZ', N'فرع تعز', N'Taiz Branch', N'تعز', 0, '20220101', '20250101', SYSDATETIMEOFFSET(), N'1001'),
            (1, N'IBB', N'فرع إب', N'Ibb Branch', N'إب', 0, '20230101', NULL, SYSDATETIMEOFFSET(), N'1001')
            """, token);

        return await context.Set<Branch>()
            .Where(x => x.Code == "ADN")
            .Select(x => x.Id)
            .SingleAsync(token);
    }

    [Fact]
    public async Task GetPaged_ShouldReturnAllAuthorizedBranches()
    {
        var token = TestContext.Current.CancellationToken;

        await using var database = await SqlServerTestDatabase.CreateAsync(token);
        await PrepareDataAsync(database, token);

        using var identity = factory.WithPermissions(OrganizationPermissions.BranchReadAll);
        using var host = identity.WithTestDatabase(database);
        using var client = host.CreateHttpsClient();

        using var response = await client.GetAsync(Endpoint, token);

        Assert.Equal(HttpStatusCode.OK, response.StatusCode);

        using var document = JsonDocument.Parse(await response.Content.ReadAsStringAsync(token));

        var root = document.RootElement;
        var items = root.GetProperty("items");

        Assert.Equal(4L, root.GetProperty("totalCount").GetInt64());
        Assert.Equal(4, items.GetArrayLength());
        Assert.Equal(1, root.GetProperty("pageNumber").GetInt32());
        Assert.True(items[0].GetProperty("isMain").GetBoolean());
    }

    [Fact]
    public async Task GetPaged_ShouldRespectPagination()
    {
        var token = TestContext.Current.CancellationToken;

        await using var database = await SqlServerTestDatabase.CreateAsync(token);
        await PrepareDataAsync(database, token);

        using var identity = factory.WithPermissions(OrganizationPermissions.BranchReadAll);
        using var host = identity.WithTestDatabase(database);
        using var client = host.CreateHttpsClient();

        using var response = await client.GetAsync($"{Endpoint}?pageNumber=2&pageSize=2", token);

        Assert.Equal(HttpStatusCode.OK, response.StatusCode);

        using var document = JsonDocument.Parse(await response.Content.ReadAsStringAsync(token));

        var root = document.RootElement;

        Assert.Equal(4L, root.GetProperty("totalCount").GetInt64());
        Assert.Equal(2, root.GetProperty("items").GetArrayLength());
        Assert.Equal(2, root.GetProperty("pageNumber").GetInt32());
        Assert.Equal(2L, root.GetProperty("totalPages").GetInt64());
        Assert.True(root.GetProperty("hasPreviousPage").GetBoolean());
        Assert.False(root.GetProperty("hasNextPage").GetBoolean());
    }

    [Theory]
    [InlineData("search=ADN", 1)]
    [InlineData("search=adn", 1)]
    [InlineData("search=Aden", 1)]
    [InlineData("search=عدن", 1)]
    [InlineData("city=تعز", 1)]
    [InlineData("isMain=true", 1)]
    [InlineData("isMain=false", 3)]
    [InlineData("search=UNKNOWN", 0)]
    [InlineData("activeOn=2024-01-01", 4)]
    [InlineData("activeOn=2025-01-01", 3)]
    [InlineData("activeOn=2019-01-01", 0)]
    [InlineData("city=عدن&isMain=false", 1)]
    public async Task GetPaged_ShouldApplyFilters(string query, int expectedCount)
    {
        var token = TestContext.Current.CancellationToken;

        await using var database = await SqlServerTestDatabase.CreateAsync(token);
        await PrepareDataAsync(database, token);

        using var identity = factory.WithPermissions(OrganizationPermissions.BranchReadAll);
        using var host = identity.WithTestDatabase(database);
        using var client = host.CreateHttpsClient();

        using var response = await client.GetAsync($"{Endpoint}?{query}", token);

        Assert.Equal(HttpStatusCode.OK, response.StatusCode);

        using var document = JsonDocument.Parse(await response.Content.ReadAsStringAsync(token));

        var root = document.RootElement;

        Assert.Equal((long)expectedCount, root.GetProperty("totalCount").GetInt64());
        Assert.Equal(expectedCount, root.GetProperty("items").GetArrayLength());
    }

    [Fact]
    public async Task GetPaged_LimitedUser_ShouldOnlySeeAuthorizedBranchAndCount()
    {
        var token = TestContext.Current.CancellationToken;

        await using var database = await SqlServerTestDatabase.CreateAsync(token);
        var adenId = await PrepareDataAsync(database, token);

        using var identity = factory.WithPermissions($"branch.read:{adenId}");
        using var host = identity.WithTestDatabase(database);
        using var client = host.CreateHttpsClient();

        using var response = await client.GetAsync(Endpoint, token);

        Assert.Equal(HttpStatusCode.OK, response.StatusCode);

        using var document = JsonDocument.Parse(await response.Content.ReadAsStringAsync(token));

        var root = document.RootElement;
        var items = root.GetProperty("items");

        Assert.Equal(1L, root.GetProperty("totalCount").GetInt64());
        Assert.Equal(1, items.GetArrayLength());
        Assert.Equal(adenId, items[0].GetProperty("id").GetInt64());
        Assert.Equal("ADN", items[0].GetProperty("code").GetString());
    }

    [Fact]
    public async Task GetById_AuthorizedBranch_ShouldReturnDetails()
    {
        var token = TestContext.Current.CancellationToken;

        await using var database = await SqlServerTestDatabase.CreateAsync(token);
        var adenId = await PrepareDataAsync(database, token);

        using var identity = factory.WithPermissions($"branch.read:{adenId}");
        using var host = identity.WithTestDatabase(database);
        using var client = host.CreateHttpsClient();

        using var response = await client.GetAsync($"{Endpoint}/{adenId}", token);

        Assert.Equal(HttpStatusCode.OK, response.StatusCode);

        var branch = await response.Content.ReadFromJsonAsync<BranchDetailsDto>(token);

        Assert.NotNull(branch);
        Assert.Equal(adenId, branch.Id);
        Assert.Equal("ADN", branch.Code);
        Assert.Equal("فرع عدن", branch.NameAr);
        Assert.Equal("عدن", branch.City);
        Assert.False(branch.IsMain);
        Assert.Equal(8, Convert.FromBase64String(branch.RowVersion).Length);
    }

    [Fact]
    public async Task GetById_OutsideScope_ShouldReturnNotFound()
    {
        var token = TestContext.Current.CancellationToken;

        await using var database = await SqlServerTestDatabase.CreateAsync(token);
        var adenId = await PrepareDataAsync(database, token);

        await using var context = database.CreateContext();

        var mainId = await context.Set<Branch>()
            .Where(x => x.IsMain)
            .Select(x => x.Id)
            .SingleAsync(token);

        using var identity = factory.WithPermissions($"branch.read:{adenId}");
        using var host = identity.WithTestDatabase(database);
        using var client = host.CreateHttpsClient();

        using var response = await client.GetAsync($"{Endpoint}/{mainId}", token);

        Assert.Equal(HttpStatusCode.NotFound, response.StatusCode);

        using var document = JsonDocument.Parse(await response.Content.ReadAsStringAsync(token));

        Assert.Equal("Branch.NotFound", document.RootElement.GetProperty("code").GetString());
    }

    [Fact]
    public async Task GetPaged_SearchOutsideScope_ShouldNotRevealOtherBranches()
    {
        var token = TestContext.Current.CancellationToken;

        await using var database = await SqlServerTestDatabase.CreateAsync(token);
        var adenId = await PrepareDataAsync(database, token);

        using var identity = factory.WithPermissions($"branch.read:{adenId}");
        using var host = identity.WithTestDatabase(database);
        using var client = host.CreateHttpsClient();

        using var response = await client.GetAsync($"{Endpoint}?search=TAZ", token);

        Assert.Equal(HttpStatusCode.OK, response.StatusCode);

        using var document = JsonDocument.Parse(await response.Content.ReadAsStringAsync(token));

        Assert.Equal(0L, document.RootElement.GetProperty("totalCount").GetInt64());
        Assert.Equal(0, document.RootElement.GetProperty("items").GetArrayLength());
    }
}
