using System.Net;
using System.Text.Json;
using UniversitySIS.API.Security.Permissions;
using UniversitySIS.IntegrationTests.Common;
using Xunit;

namespace UniversitySIS.IntegrationTests.Api.Organization;

public sealed class BranchSecurityTests(CustomWebApplicationFactory factory)
    : IClassFixture<CustomWebApplicationFactory>
{
    private const string Endpoint = "/api/v1/branches";

    [Theory]
    [InlineData("/api/v1/branches")]
    [InlineData("/api/v1/branches/1")]
    public async Task AnonymousUser_ShouldReturnUnauthorized(string path)
    {
        using var client = factory.CreateHttpsClient();

        using var response = await client.GetAsync(path, TestContext.Current.CancellationToken);

        Assert.Equal(HttpStatusCode.Unauthorized, response.StatusCode);
    }

    [Theory]
    [InlineData("university.read")]
    [InlineData("university.settings.read")]
    [InlineData("branch.read:invalid")]
    [InlineData("branch.read:0")]
    [InlineData("branch.read:-1")]
    public async Task InvalidPermission_ShouldReturnForbidden(string permission)
    {
        using var host = factory.WithPermissions(permission);
        using var client = host.CreateHttpsClient();

        using var response = await client.GetAsync(Endpoint, TestContext.Current.CancellationToken);

        Assert.Equal(HttpStatusCode.Forbidden, response.StatusCode);
    }

    [Theory]
    [InlineData("pageNumber=0")]
    [InlineData("pageSize=0")]
    [InlineData("pageSize=101")]
    [InlineData("pageNumber=-1")]
    [InlineData("pageSize=abc")]
    [InlineData("activeOn=invalid")]
    public async Task InvalidQuery_ShouldReturnBadRequest(string query)
    {
        using var host = factory.WithPermissions(OrganizationPermissions.BranchReadAll);
        using var client = host.CreateHttpsClient();

        var token = TestContext.Current.CancellationToken;

        using var response = await client.GetAsync($"{Endpoint}?{query}", token);

        Assert.Equal(HttpStatusCode.BadRequest, response.StatusCode);
        Assert.Equal("application/problem+json", response.Content.Headers.ContentType?.MediaType);

        using var document = JsonDocument.Parse(await response.Content.ReadAsStringAsync(token));

        Assert.True(document.RootElement.TryGetProperty("errors", out _));
    }

    [Theory]
    [InlineData(0)]
    [InlineData(-1)]
    public async Task InvalidBranchId_ShouldReturnBadRequest(long id)
    {
        using var host = factory.WithPermissions(OrganizationPermissions.BranchReadAll);
        using var client = host.CreateHttpsClient();

        var token = TestContext.Current.CancellationToken;

        using var response = await client.GetAsync($"{Endpoint}/{id}", token);

        Assert.Equal(HttpStatusCode.BadRequest, response.StatusCode);

        using var document = JsonDocument.Parse(await response.Content.ReadAsStringAsync(token));

        Assert.Equal("Branch.InvalidId", document.RootElement.GetProperty("code").GetString());
    }

    [Fact]
    public async Task LongSearch_ShouldReturnBadRequest()
    {
        using var host = factory.WithPermissions(OrganizationPermissions.BranchReadAll);
        using var client = host.CreateHttpsClient();

        var search = new string('A', 201);

        using var response = await client.GetAsync(
            $"{Endpoint}?search={search}", TestContext.Current.CancellationToken);

        Assert.Equal(HttpStatusCode.BadRequest, response.StatusCode);
    }
}
