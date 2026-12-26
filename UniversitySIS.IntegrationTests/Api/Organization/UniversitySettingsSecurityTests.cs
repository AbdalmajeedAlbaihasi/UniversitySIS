using System.Net;
using System.Net.Http.Json;
using System.Text.Json;
using UniversitySIS.API.Security.Permissions;
using UniversitySIS.IntegrationTests.Common;
using Xunit;

namespace UniversitySIS.IntegrationTests.Api.Organization;

public sealed class UniversitySettingsSecurityTests(CustomWebApplicationFactory factory)
    : IClassFixture<CustomWebApplicationFactory>
{
    private const string Endpoint = "/api/v1/university/settings";

    [Fact]
    public async Task Get_AnonymousUser_ShouldReturnUnauthorized()
    {
        using var client = factory.CreateHttpsClient();

        var token = TestContext.Current.CancellationToken;
        using var response = await client.GetAsync(Endpoint, token);

        await AssertProblemAsync(response, HttpStatusCode.Unauthorized, token);
    }

    [Fact]
    public async Task Update_AnonymousUser_ShouldReturnUnauthorized()
    {
        using var client = factory.CreateHttpsClient();

        var token = TestContext.Current.CancellationToken;
        using var response = await client.PutAsJsonAsync(Endpoint, new { }, token);

        await AssertProblemAsync(response, HttpStatusCode.Unauthorized, token);
    }

    [Fact]
    public async Task Get_WithoutPermission_ShouldReturnForbidden()
    {
        using var host = factory.WithPermissions();
        using var client = host.CreateHttpsClient();

        var token = TestContext.Current.CancellationToken;
        using var response = await client.GetAsync(Endpoint, token);

        await AssertProblemAsync(response, HttpStatusCode.Forbidden, token);
    }

    [Fact]
    public async Task Update_ReadOnlyUser_ShouldReturnForbidden()
    {
        using var host = factory.WithPermissions(OrganizationPermissions.UniversitySettingsRead);
        using var client = host.CreateHttpsClient();

        var token = TestContext.Current.CancellationToken;
        using var response = await client.PutAsJsonAsync(Endpoint, new { }, token);

        await AssertProblemAsync(response, HttpStatusCode.Forbidden, token);
    }

    [Fact]
    public async Task Get_UniversityReadPermission_ShouldNotGrantSettingsAccess()
    {
        using var host = factory.WithPermissions(OrganizationPermissions.UniversityRead);
        using var client = host.CreateHttpsClient();

        var token = TestContext.Current.CancellationToken;
        using var response = await client.GetAsync(Endpoint, token);

        await AssertProblemAsync(response, HttpStatusCode.Forbidden, token);
    }

    [Fact]
    public async Task Update_UniversityUpdatePermission_ShouldNotGrantSettingsAccess()
    {
        using var host = factory.WithPermissions(OrganizationPermissions.UniversityUpdate);
        using var client = host.CreateHttpsClient();

        var token = TestContext.Current.CancellationToken;
        using var response = await client.PutAsJsonAsync(Endpoint, new { }, token);

        await AssertProblemAsync(response, HttpStatusCode.Forbidden, token);
    }

    private static async Task AssertProblemAsync(HttpResponseMessage response,
        HttpStatusCode expectedStatus, CancellationToken token)
    {
        Assert.Equal(expectedStatus, response.StatusCode);
        Assert.Equal("application/problem+json", response.Content.Headers.ContentType?.MediaType);
        Assert.True(response.Headers.CacheControl?.NoStore);

        using var document = JsonDocument.Parse(await response.Content.ReadAsStringAsync(token));

        var root = document.RootElement;

        Assert.Equal((int)expectedStatus, root.GetProperty("status").GetInt32());
        Assert.Equal($"Http.{(int)expectedStatus}", root.GetProperty("code").GetString());
        Assert.False(string.IsNullOrWhiteSpace(root.GetProperty("traceId").GetString()));
    }
}
