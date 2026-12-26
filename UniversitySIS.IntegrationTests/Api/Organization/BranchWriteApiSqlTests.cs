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
public sealed class BranchWriteApiSqlTests(CustomWebApplicationFactory factory)
    : IClassFixture<CustomWebApplicationFactory>
{
    private const string Endpoint = "/api/v1/branches";

    private static CreateBranchDto CreateRequest()
    {
        return new CreateBranchDto
        {
            Code = "ADN",
            NameAr = "فرع عدن",
            NameEn = "Aden Branch",
            City = "عدن",
            Address = "عدن - خور مكسر",
            PhoneNumber = "777123456",
            Email = "aden@example.edu",
            EffectiveFrom = new DateOnly(2025, 1, 1)
        };
    }

    private static UpdateBranchDto UpdateRequest(string rowVersion)
    {
        return new UpdateBranchDto
        {
            NameAr = "فرع عدن الجديد",
            NameEn = "New Aden Branch",
            City = "عدن",
            Address = "عدن - المنصورة",
            PhoneNumber = "777654321",
            Email = "newaden@example.edu",
            RowVersion = rowVersion
        };
    }

    private static async Task<BranchCreatedDto> CreateBranchAsync(HttpClient client, CancellationToken token)
    {
        using var response = await client.PostAsJsonAsync(Endpoint, CreateRequest(), token);

        Assert.Equal(HttpStatusCode.Created, response.StatusCode);

        var branch = await response.Content.ReadFromJsonAsync<BranchCreatedDto>(token);

        Assert.NotNull(branch);

        return branch;
    }

    [Fact]
    public async Task Create_ShouldReturnCreatedAndPersistBranch()
    {
        var token = TestContext.Current.CancellationToken;

        await using var database = await SqlServerTestDatabase.CreateAsync(token);
        await OrganizationTestData.InitializeAsync(database, token);

        using var identity = factory.WithPermissions(
            OrganizationPermissions.BranchCreate, OrganizationPermissions.BranchReadAll);

        using var host = identity.WithTestDatabase(database);
        using var client = host.CreateHttpsClient();

        using var response = await client.PostAsJsonAsync(Endpoint, CreateRequest(), token);

        Assert.Equal(HttpStatusCode.Created, response.StatusCode);
        Assert.NotNull(response.Headers.Location);

        var created = await response.Content.ReadFromJsonAsync<BranchCreatedDto>(token);

        Assert.NotNull(created);
        Assert.True(created.Id > 0);
        Assert.Equal("ADN", created.Code);
        Assert.False(created.IsMain);
        Assert.Equal(8, Convert.FromBase64String(created.RowVersion).Length);

        using var locationResponse = await client.GetAsync(response.Headers.Location, token);

        Assert.Equal(HttpStatusCode.OK, locationResponse.StatusCode);

        var details = await locationResponse.Content.ReadFromJsonAsync<BranchDetailsDto>(token);

        Assert.NotNull(details);
        Assert.Equal(created.Id, details.Id);

        await using var verification = database.CreateContext();

        var saved = await verification.Set<Branch>().AsNoTracking()
            .SingleAsync(x => x.Id == created.Id, token);

        Assert.Equal("ADN", saved.Code);
        Assert.Equal("فرع عدن", saved.NameAr);
        Assert.Equal("Aden Branch", saved.NameEn);
        Assert.Equal("عدن", saved.City);
        Assert.Equal("aden@example.edu", saved.Email);
        Assert.Equal("1001", saved.CreatedBy);
        Assert.Null(saved.UpdatedBy);
        Assert.False(saved.IsMain);
        Assert.Equal(1L, saved.UniversityId);
    }

    [Fact]
    public async Task Create_ShouldNormalizeBranchCode()
    {
        var token = TestContext.Current.CancellationToken;

        await using var database = await SqlServerTestDatabase.CreateAsync(token);
        await OrganizationTestData.InitializeAsync(database, token);

        using var identity = factory.WithPermissions(OrganizationPermissions.BranchCreate);
        using var host = identity.WithTestDatabase(database);
        using var client = host.CreateHttpsClient();

        var request = CreateRequest() with { Code = "  adn  " };

        using var response = await client.PostAsJsonAsync(Endpoint, request, token);

        Assert.Equal(HttpStatusCode.Created, response.StatusCode);

        var created = await response.Content.ReadFromJsonAsync<BranchCreatedDto>(token);

        Assert.NotNull(created);
        Assert.Equal("ADN", created.Code);
    }

    [Theory]
    [InlineData("MAIN")]
    [InlineData("main")]
    [InlineData("Main")]
    [InlineData(" MAIN ")]
    public async Task Create_DuplicateCode_ShouldReturnConflict(string code)
    {
        var token = TestContext.Current.CancellationToken;

        await using var database = await SqlServerTestDatabase.CreateAsync(token);
        await OrganizationTestData.InitializeAsync(database, token);

        using var identity = factory.WithPermissions(OrganizationPermissions.BranchCreate);
        using var host = identity.WithTestDatabase(database);
        using var client = host.CreateHttpsClient();

        var request = CreateRequest() with { Code = code };

        using var response = await client.PostAsJsonAsync(Endpoint, request, token);

        await AssertProblemAsync(response, HttpStatusCode.Conflict, "Branch.DuplicateCode", token);

        await using var verification = database.CreateContext();

        Assert.Equal(1, await verification.Set<Branch>().CountAsync(token));
    }

    [Fact]
    public async Task Create_InvalidData_ShouldNotPersistBranch()
    {
        var token = TestContext.Current.CancellationToken;

        await using var database = await SqlServerTestDatabase.CreateAsync(token);
        await OrganizationTestData.InitializeAsync(database, token);

        using var identity = factory.WithPermissions(OrganizationPermissions.BranchCreate);
        using var host = identity.WithTestDatabase(database);
        using var client = host.CreateHttpsClient();

        var request = CreateRequest() with
        {
            Code = "",
            NameAr = "",
            Email = "invalid"
        };

        using var response = await client.PostAsJsonAsync(Endpoint, request, token);

        await AssertProblemAsync(response, HttpStatusCode.BadRequest, "Validation.Failed", token);

        await using var verification = database.CreateContext();

        Assert.Equal(1, await verification.Set<Branch>().CountAsync(token));
    }

    [Fact]
    public async Task Update_ShouldPersistChanges()
    {
        var token = TestContext.Current.CancellationToken;

        await using var database = await SqlServerTestDatabase.CreateAsync(token);
        await OrganizationTestData.InitializeAsync(database, token);

        using var identity = factory.WithPermissions(
            OrganizationPermissions.BranchCreate, OrganizationPermissions.BranchUpdateAll);

        using var host = identity.WithTestDatabase(database);
        using var client = host.CreateHttpsClient();

        var created = await CreateBranchAsync(client, token);

        using var response = await client.PutAsJsonAsync(
            $"{Endpoint}/{created.Id}", UpdateRequest(created.RowVersion), token);

        Assert.Equal(HttpStatusCode.NoContent, response.StatusCode);

        await using var verification = database.CreateContext();

        var saved = await verification.Set<Branch>().AsNoTracking()
            .SingleAsync(x => x.Id == created.Id, token);

        Assert.Equal("فرع عدن الجديد", saved.NameAr);
        Assert.Equal("New Aden Branch", saved.NameEn);
        Assert.Equal("newaden@example.edu", saved.Email);
        Assert.Equal("777654321", saved.PhoneNumber);
        Assert.Equal("1001", saved.UpdatedBy);
        Assert.Equal("1001", saved.CreatedBy);
        Assert.Equal("ADN", saved.Code);
        Assert.False(saved.IsMain);
        Assert.NotEqual(created.RowVersion, Convert.ToBase64String(saved.RowVersion));
    }

    [Fact]
    public async Task Update_StaleVersion_ShouldReturnConflict()
    {
        var token = TestContext.Current.CancellationToken;

        await using var database = await SqlServerTestDatabase.CreateAsync(token);
        await OrganizationTestData.InitializeAsync(database, token);

        using var identity = factory.WithPermissions(
            OrganizationPermissions.BranchCreate, OrganizationPermissions.BranchUpdateAll);

        using var host = identity.WithTestDatabase(database);
        using var client = host.CreateHttpsClient();

        var created = await CreateBranchAsync(client, token);
        var request = UpdateRequest(created.RowVersion);

        using var first = await client.PutAsJsonAsync($"{Endpoint}/{created.Id}", request, token);

        Assert.Equal(HttpStatusCode.NoContent, first.StatusCode);

        var secondRequest = request with { NameAr = "تعديل متعارض" };

        using var second = await client.PutAsJsonAsync($"{Endpoint}/{created.Id}", secondRequest, token);

        await AssertProblemAsync(second, HttpStatusCode.Conflict, "Branch.ConcurrencyConflict", token);

        await using var verification = database.CreateContext();

        var saved = await verification.Set<Branch>().AsNoTracking()
            .SingleAsync(x => x.Id == created.Id, token);

        Assert.Equal("فرع عدن الجديد", saved.NameAr);
    }

    [Fact]
    public async Task Update_UnknownBranch_ShouldReturnNotFound()
    {
        var token = TestContext.Current.CancellationToken;

        await using var database = await SqlServerTestDatabase.CreateAsync(token);
        await OrganizationTestData.InitializeAsync(database, token);

        using var identity = factory.WithPermissions(OrganizationPermissions.BranchUpdateAll);
        using var host = identity.WithTestDatabase(database);
        using var client = host.CreateHttpsClient();

        using var response = await client.PutAsJsonAsync(
            $"{Endpoint}/999999", UpdateRequest("AAAAAAAAAAE="), token);

        await AssertProblemAsync(response, HttpStatusCode.NotFound, "Branch.NotFound", token);
    }

    [Fact]
    public async Task Update_OutsideAuthorizedScope_ShouldReturnNotFound()
    {
        var token = TestContext.Current.CancellationToken;

        await using var database = await SqlServerTestDatabase.CreateAsync(token);
        await OrganizationTestData.InitializeAsync(database, token);

        using var identity = factory.WithPermissions("branch.update:999999");
        using var host = identity.WithTestDatabase(database);
        using var client = host.CreateHttpsClient();

        await using var context = database.CreateContext();

        var main = await context.Set<Branch>().AsNoTracking().SingleAsync(token);

        var request = UpdateRequest(Convert.ToBase64String(main.RowVersion));

        using var response = await client.PutAsJsonAsync($"{Endpoint}/{main.Id}", request, token);

        await AssertProblemAsync(response, HttpStatusCode.NotFound, "Branch.NotFound", token);

        await using var verification = database.CreateContext();

        var saved = await verification.Set<Branch>().AsNoTracking().SingleAsync(token);

        Assert.Equal(main.NameAr, saved.NameAr);
        Assert.Equal(main.RowVersion, saved.RowVersion);
        Assert.Null(saved.UpdatedBy);
    }

    [Fact]
    public async Task Update_SpecificAuthorizedBranch_ShouldSucceed()
    {
        var token = TestContext.Current.CancellationToken;

        await using var database = await SqlServerTestDatabase.CreateAsync(token);
        await OrganizationTestData.InitializeAsync(database, token);

        await using var context = database.CreateContext();

        var main = await context.Set<Branch>().AsNoTracking().SingleAsync(token);

        using var identity = factory.WithPermissions($"branch.update:{main.Id}");
        using var host = identity.WithTestDatabase(database);
        using var client = host.CreateHttpsClient();

        var request = UpdateRequest(Convert.ToBase64String(main.RowVersion));

        using var response = await client.PutAsJsonAsync($"{Endpoint}/{main.Id}", request, token);

        Assert.Equal(HttpStatusCode.NoContent, response.StatusCode);

        await using var verification = database.CreateContext();

        var saved = await verification.Set<Branch>().AsNoTracking().SingleAsync(token);

        Assert.Equal(request.NameAr, saved.NameAr);
        Assert.True(saved.IsMain);
        Assert.Equal("MAIN", saved.Code);
    }

    private static async Task AssertProblemAsync(HttpResponseMessage response,
        HttpStatusCode status, string code, CancellationToken token)
    {
        Assert.Equal(status, response.StatusCode);
        Assert.Equal("application/problem+json", response.Content.Headers.ContentType?.MediaType);

        using var document = JsonDocument.Parse(await response.Content.ReadAsStringAsync(token));

        var root = document.RootElement;

        Assert.Equal((int)status, root.GetProperty("status").GetInt32());
        Assert.Equal(code, root.GetProperty("code").GetString());
        Assert.False(string.IsNullOrWhiteSpace(root.GetProperty("traceId").GetString()));
    }
}
