using Microsoft.EntityFrameworkCore;
using System.Net;
using System.Net.Http.Json;
using System.Text.Json;
using UniversitySIS.API.Security.Permissions;
using UniversitySIS.Application.Organization.DTOs.UniversitySettings;
using UniversitySIS.Domain.Organization.Entities;
using UniversitySIS.IntegrationTests.Common;
using UniversitySIS.IntegrationTests.Infrastructure.Organization;
using Xunit;

namespace UniversitySIS.IntegrationTests.Api.Organization;

[Trait("Category", "SqlServer")]
public sealed class UniversitySettingsApiSqlTests(CustomWebApplicationFactory factory)
    : IClassFixture<CustomWebApplicationFactory>
{
    private const string Endpoint = "/api/v1/university/settings";

    private static UpdateUniversitySettingsDto CreateRequest(string rowVersion)
    {
        return new UpdateUniversitySettingsDto
        {
            DefaultLanguage = "en",
            TimeZoneId = "Europe/Istanbul",
            RowVersion = rowVersion
        };
    }

    [Fact]
    public async Task Get_ShouldReturnDefaultSettings()
    {
        var token = TestContext.Current.CancellationToken;

        await using var database = await SqlServerTestDatabase.CreateAsync(token);
        await OrganizationTestData.InitializeAsync(database, token);

        using var identity = factory.WithPermissions(OrganizationPermissions.UniversitySettingsRead);
        using var host = identity.WithTestDatabase(database);
        using var client = host.CreateHttpsClient();

        using var response = await client.GetAsync(Endpoint, token);

        Assert.Equal(HttpStatusCode.OK, response.StatusCode);

        var settings = await response.Content.ReadFromJsonAsync<UniversitySettingsDto>(token);

        Assert.NotNull(settings);
        Assert.Equal(1L, settings.UniversityId);
        Assert.Equal("ar", settings.DefaultLanguage);
        Assert.Equal("Asia/Aden", settings.TimeZoneId);
        Assert.Equal(8, Convert.FromBase64String(settings.RowVersion).Length);
    }

    [Fact]
    public async Task Get_EmptyDatabase_ShouldReturnNotFound()
    {
        var token = TestContext.Current.CancellationToken;

        await using var database = await SqlServerTestDatabase.CreateAsync(token);

        using var identity = factory.WithPermissions(OrganizationPermissions.UniversitySettingsRead);
        using var host = identity.WithTestDatabase(database);
        using var client = host.CreateHttpsClient();

        using var response = await client.GetAsync(Endpoint, token);

        await AssertProblemAsync(response, HttpStatusCode.NotFound, "UniversitySettings.NotFound", token);
    }

    [Fact]
    public async Task Update_ShouldPersistSettingsAndAuditInformation()
    {
        var token = TestContext.Current.CancellationToken;

        await using var database = await SqlServerTestDatabase.CreateAsync(token);
        await OrganizationTestData.InitializeAsync(database, token);

        using var identity = factory.WithPermissions(
            OrganizationPermissions.UniversitySettingsRead,
            OrganizationPermissions.UniversitySettingsUpdate);

        using var host = identity.WithTestDatabase(database);
        using var client = host.CreateHttpsClient();

        var original = await client.GetFromJsonAsync<UniversitySettingsDto>(Endpoint, token);

        Assert.NotNull(original);

        var request = CreateRequest(original.RowVersion);

        using var response = await client.PutAsJsonAsync(Endpoint, request, token);

        Assert.Equal(HttpStatusCode.NoContent, response.StatusCode);

        await using var verification = database.CreateContext();

        var saved = await verification.Set<UniversitySettings>().AsNoTracking().SingleAsync(token);

        Assert.Equal("en", saved.DefaultLanguage);
        Assert.Equal("Europe/Istanbul", saved.TimeZoneId);
        Assert.Equal("system:bootstrap", saved.CreatedBy);
        Assert.Equal("1001", saved.UpdatedBy);
        Assert.NotNull(saved.UpdatedAt);
        Assert.NotEqual(original.RowVersion, Convert.ToBase64String(saved.RowVersion));
    }

    [Fact]
    public async Task Update_ShouldNormalizeLanguageAndTimeZone()
    {
        var token = TestContext.Current.CancellationToken;

        await using var database = await SqlServerTestDatabase.CreateAsync(token);
        await OrganizationTestData.InitializeAsync(database, token);

        using var identity = factory.WithPermissions(
            OrganizationPermissions.UniversitySettingsRead,
            OrganizationPermissions.UniversitySettingsUpdate);

        using var host = identity.WithTestDatabase(database);
        using var client = host.CreateHttpsClient();

        var original = await client.GetFromJsonAsync<UniversitySettingsDto>(Endpoint, token);

        Assert.NotNull(original);

        var request = CreateRequest(original.RowVersion) with
        {
            DefaultLanguage = "  EN  ",
            TimeZoneId = "  Asia/Aden  "
        };

        using var response = await client.PutAsJsonAsync(Endpoint, request, token);

        Assert.Equal(HttpStatusCode.NoContent, response.StatusCode);

        await using var verification = database.CreateContext();

        var saved = await verification.Set<UniversitySettings>().AsNoTracking().SingleAsync(token);

        Assert.Equal("en", saved.DefaultLanguage);
        Assert.Equal("Asia/Aden", saved.TimeZoneId);
    }

    [Theory]
    [InlineData("fr", "Asia/Aden", "defaultLanguage")]
    [InlineData("ar", "Invalid/Zone", "timeZoneId")]
    public async Task Update_InvalidSettings_ShouldReturnValidationProblem(
        string language, string timeZone, string field)
    {
        var token = TestContext.Current.CancellationToken;

        await using var database = await SqlServerTestDatabase.CreateAsync(token);
        await OrganizationTestData.InitializeAsync(database, token);

        using var identity = factory.WithPermissions(OrganizationPermissions.UniversitySettingsUpdate);
        using var host = identity.WithTestDatabase(database);
        using var client = host.CreateHttpsClient();

        var request = CreateRequest("AAAAAAAAAAE=") with
        {
            DefaultLanguage = language,
            TimeZoneId = timeZone
        };

        using var response = await client.PutAsJsonAsync(Endpoint, request, token);

        await AssertProblemAsync(response, HttpStatusCode.BadRequest, "Validation.Failed", token);

        using var document = JsonDocument.Parse(await response.Content.ReadAsStringAsync(token));

        var errors = document.RootElement.GetProperty("errors");

        Assert.True(errors.TryGetProperty(field, out _));

        await using var verification = database.CreateContext();

        var saved = await verification.Set<UniversitySettings>().AsNoTracking().SingleAsync(token);

        Assert.Equal("ar", saved.DefaultLanguage);
        Assert.Equal("Asia/Aden", saved.TimeZoneId);
        Assert.Null(saved.UpdatedBy);
    }

    [Fact]
    public async Task Update_StaleVersion_ShouldReturnConflict()
    {
        var token = TestContext.Current.CancellationToken;

        await using var database = await SqlServerTestDatabase.CreateAsync(token);
        await OrganizationTestData.InitializeAsync(database, token);

        using var identity = factory.WithPermissions(
            OrganizationPermissions.UniversitySettingsRead,
            OrganizationPermissions.UniversitySettingsUpdate);

        using var host = identity.WithTestDatabase(database);
        using var client = host.CreateHttpsClient();

        var original = await client.GetFromJsonAsync<UniversitySettingsDto>(Endpoint, token);

        Assert.NotNull(original);

        var firstRequest = CreateRequest(original.RowVersion);

        using var firstResponse = await client.PutAsJsonAsync(Endpoint, firstRequest, token);

        Assert.Equal(HttpStatusCode.NoContent, firstResponse.StatusCode);

        var secondRequest = firstRequest with
        {
            DefaultLanguage = "ar",
            TimeZoneId = "Asia/Aden"
        };

        using var secondResponse = await client.PutAsJsonAsync(Endpoint, secondRequest, token);

        await AssertProblemAsync(secondResponse, HttpStatusCode.Conflict,
            "UniversitySettings.ConcurrencyConflict", token);

        await using var verification = database.CreateContext();

        var saved = await verification.Set<UniversitySettings>().AsNoTracking().SingleAsync(token);

        Assert.Equal("en", saved.DefaultLanguage);
        Assert.Equal("Europe/Istanbul", saved.TimeZoneId);
    }

    [Fact]
    public async Task Update_ReadOnlyUser_ShouldNotModifySettings()
    {
        var token = TestContext.Current.CancellationToken;

        await using var database = await SqlServerTestDatabase.CreateAsync(token);
        await OrganizationTestData.InitializeAsync(database, token);

        using var identity = factory.WithPermissions(OrganizationPermissions.UniversitySettingsRead);
        using var host = identity.WithTestDatabase(database);
        using var client = host.CreateHttpsClient();

        var original = await client.GetFromJsonAsync<UniversitySettingsDto>(Endpoint, token);

        Assert.NotNull(original);

        using var response = await client.PutAsJsonAsync(Endpoint, CreateRequest(original.RowVersion), token);

        Assert.Equal(HttpStatusCode.Forbidden, response.StatusCode);

        await using var verification = database.CreateContext();

        var saved = await verification.Set<UniversitySettings>().AsNoTracking().SingleAsync(token);

        Assert.Equal("ar", saved.DefaultLanguage);
        Assert.Equal("Asia/Aden", saved.TimeZoneId);
        Assert.Null(saved.UpdatedBy);
        Assert.Equal(original.RowVersion, Convert.ToBase64String(saved.RowVersion));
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
