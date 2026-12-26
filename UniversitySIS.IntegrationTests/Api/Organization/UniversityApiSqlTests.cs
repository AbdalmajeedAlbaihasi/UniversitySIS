using Microsoft.EntityFrameworkCore;
using System.Net;
using System.Net.Http.Json;
using System.Text.Json;
using UniversitySIS.API.Security.Permissions;
using UniversitySIS.Application.Organization.DTOs.Universities;
using UniversitySIS.Domain.Organization.Entities;
using UniversitySIS.IntegrationTests.Common;
using UniversitySIS.IntegrationTests.Infrastructure.Organization;
using Xunit;

namespace UniversitySIS.IntegrationTests.Api.Organization;

[Trait("Category", "SqlServer")]
public sealed class UniversityApiSqlTests(CustomWebApplicationFactory factory)
    : IClassFixture<CustomWebApplicationFactory>
{
    private const string Endpoint = "/api/v1/university";

    private static UpdateUniversityDto CreateRequest(string rowVersion)
    {
        return new UpdateUniversityDto
        {
            NameAr = "جامعة المستقبل",
            NameEn = "Future University",
            Email = "info@example.edu",
            PhoneNumber = "777123456",
            Website = "https://example.edu",
            Address = "صنعاء",
            RowVersion = rowVersion
        };
    }

    [Fact]
    public async Task Get_AuthorizedUser_ShouldReturnUniversity()
    {
        var token = TestContext.Current.CancellationToken;

        await using var database = await SqlServerTestDatabase.CreateAsync(token);
        await OrganizationTestData.InitializeAsync(database, token);

        using var identity = factory.WithPermissions(OrganizationPermissions.UniversityRead);
        using var host = identity.WithTestDatabase(database);
        using var client = host.CreateHttpsClient();

        using var response = await client.GetAsync(Endpoint, token);

        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
        Assert.True(response.Headers.CacheControl?.NoStore);

        var university = await response.Content.ReadFromJsonAsync<UniversityDto>(token);

        Assert.NotNull(university);
        Assert.Equal(1L, university.Id);
        Assert.Equal("DEMO", university.Code);
        Assert.Equal("الجامعة التجريبية", university.NameAr);
        Assert.Equal("Demo University", university.NameEn);
        Assert.True(university.IsActive);
        Assert.Equal(8, Convert.FromBase64String(university.RowVersion).Length);
    }

    [Fact]
    public async Task Get_EmptyDatabase_ShouldReturnNotFound()
    {
        var token = TestContext.Current.CancellationToken;

        await using var database = await SqlServerTestDatabase.CreateAsync(token);

        using var identity = factory.WithPermissions(OrganizationPermissions.UniversityRead);
        using var host = identity.WithTestDatabase(database);
        using var client = host.CreateHttpsClient();

        using var response = await client.GetAsync(Endpoint, token);

        await AssertProblemAsync(response, HttpStatusCode.NotFound, "University.NotFound", token);
    }

    [Fact]
    public async Task Update_AuthorizedUser_ShouldPersistChanges()
    {
        var token = TestContext.Current.CancellationToken;

        await using var database = await SqlServerTestDatabase.CreateAsync(token);
        await OrganizationTestData.InitializeAsync(database, token);

        using var identity = factory.WithPermissions(
            OrganizationPermissions.UniversityRead, OrganizationPermissions.UniversityUpdate);

        using var host = identity.WithTestDatabase(database);
        using var client = host.CreateHttpsClient();

        var original = await client.GetFromJsonAsync<UniversityDto>(Endpoint, token);

        Assert.NotNull(original);

        var request = CreateRequest(original.RowVersion);

        using var response = await client.PutAsJsonAsync(Endpoint, request, token);

        Assert.Equal(HttpStatusCode.NoContent, response.StatusCode);
        Assert.Empty(await response.Content.ReadAsByteArrayAsync(token));

        await using var verification = database.CreateContext();

        var saved = await verification.Set<University>().AsNoTracking().SingleAsync(token);

        Assert.Equal("جامعة المستقبل", saved.NameAr);
        Assert.Equal("Future University", saved.NameEn);
        Assert.Equal("info@example.edu", saved.Email);
        Assert.Equal("system:bootstrap", saved.CreatedBy);
        Assert.Equal("1001", saved.UpdatedBy);
        Assert.NotNull(saved.UpdatedAt);
        Assert.NotEqual(original.RowVersion, Convert.ToBase64String(saved.RowVersion));
    }

    [Fact]
    public async Task Update_InvalidEmail_ShouldReturnValidationProblem()
    {
        var token = TestContext.Current.CancellationToken;

        await using var database = await SqlServerTestDatabase.CreateAsync(token);
        await OrganizationTestData.InitializeAsync(database, token);

        using var identity = factory.WithPermissions(OrganizationPermissions.UniversityUpdate);
        using var host = identity.WithTestDatabase(database);
        using var client = host.CreateHttpsClient();

        var request = CreateRequest("AAAAAAAAAAE=") with { Email = "invalid" };

        using var response = await client.PutAsJsonAsync(Endpoint, request, token);

        await AssertProblemAsync(response, HttpStatusCode.BadRequest, "Validation.Failed", token);

        using var document = JsonDocument.Parse(await response.Content.ReadAsStringAsync(token));

        var errors = document.RootElement.GetProperty("errors");

        Assert.True(errors.TryGetProperty("email", out var emailErrors));
        Assert.Equal("Validation.InvalidEmail", emailErrors[0].GetProperty("code").GetString());

        await using var verification = database.CreateContext();

        var saved = await verification.Set<University>().AsNoTracking().SingleAsync(token);

        Assert.Equal("الجامعة التجريبية", saved.NameAr);
        Assert.Null(saved.UpdatedBy);
    }

    [Fact]
    public async Task Update_StaleRowVersion_ShouldReturnConflict()
    {
        var token = TestContext.Current.CancellationToken;

        await using var database = await SqlServerTestDatabase.CreateAsync(token);
        await OrganizationTestData.InitializeAsync(database, token);

        using var identity = factory.WithPermissions(
            OrganizationPermissions.UniversityRead, OrganizationPermissions.UniversityUpdate);

        using var host = identity.WithTestDatabase(database);
        using var client = host.CreateHttpsClient();

        var original = await client.GetFromJsonAsync<UniversityDto>(Endpoint, token);

        Assert.NotNull(original);

        var firstRequest = CreateRequest(original.RowVersion);

        using var firstResponse = await client.PutAsJsonAsync(Endpoint, firstRequest, token);

        Assert.Equal(HttpStatusCode.NoContent, firstResponse.StatusCode);

        var secondRequest = firstRequest with { NameAr = "جامعة أخرى" };

        using var secondResponse = await client.PutAsJsonAsync(Endpoint, secondRequest, token);

        await AssertProblemAsync(secondResponse, HttpStatusCode.Conflict,
            "University.ConcurrencyConflict", token);

        await using var verification = database.CreateContext();

        var saved = await verification.Set<University>().AsNoTracking().SingleAsync(token);

        Assert.Equal("جامعة المستقبل", saved.NameAr);
    }

    [Fact]
    public async Task Update_ReadOnlyUser_ShouldNotChangeDatabase()
    {
        var token = TestContext.Current.CancellationToken;

        await using var database = await SqlServerTestDatabase.CreateAsync(token);
        await OrganizationTestData.InitializeAsync(database, token);

        using var identity = factory.WithPermissions(OrganizationPermissions.UniversityRead);
        using var host = identity.WithTestDatabase(database);
        using var client = host.CreateHttpsClient();

        var original = await client.GetFromJsonAsync<UniversityDto>(Endpoint, token);

        Assert.NotNull(original);

        var request = CreateRequest(original.RowVersion);

        using var response = await client.PutAsJsonAsync(Endpoint, request, token);

        await AssertProblemAsync(response, HttpStatusCode.Forbidden, "Http.403", token);

        await using var verification = database.CreateContext();

        var saved = await verification.Set<University>().AsNoTracking().SingleAsync(token);

        Assert.Equal("الجامعة التجريبية", saved.NameAr);
        Assert.Null(saved.UpdatedBy);
        Assert.Equal(original.RowVersion, Convert.ToBase64String(saved.RowVersion));
    }

    private static async Task AssertProblemAsync(HttpResponseMessage response,
        HttpStatusCode expectedStatus, string expectedCode, CancellationToken token)
    {
        Assert.Equal(expectedStatus, response.StatusCode);
        Assert.Equal("application/problem+json", response.Content.Headers.ContentType?.MediaType);

        var body = await response.Content.ReadAsStringAsync(token);

        using var document = JsonDocument.Parse(body);

        var root = document.RootElement;

        Assert.Equal((int)expectedStatus, root.GetProperty("status").GetInt32());
        Assert.Equal(expectedCode, root.GetProperty("code").GetString());
        Assert.False(string.IsNullOrWhiteSpace(root.GetProperty("traceId").GetString()));
    }
}
