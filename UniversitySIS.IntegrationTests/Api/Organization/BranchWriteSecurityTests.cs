using System.Net;
using System.Net.Http.Json;
using UniversitySIS.API.Security.Permissions;
using UniversitySIS.IntegrationTests.Common;
using Xunit;

namespace UniversitySIS.IntegrationTests.Api.Organization;

public sealed class BranchWriteSecurityTests(CustomWebApplicationFactory factory)
    : IClassFixture<CustomWebApplicationFactory>
{
    private const string Endpoint = "/api/v1/branches";

    [Fact]
    public async Task Create_AnonymousUser_ShouldReturnUnauthorized()
    {
        using var client = factory.CreateHttpsClient();

        using var response = await client.PostAsJsonAsync(Endpoint, new { }, TestContext.Current.CancellationToken);

        Assert.Equal(HttpStatusCode.Unauthorized, response.StatusCode);
    }

    [Fact]
    public async Task Update_AnonymousUser_ShouldReturnUnauthorized()
    {
        using var client = factory.CreateHttpsClient();

        using var response = await client.PutAsJsonAsync($"{Endpoint}/1", new { }, TestContext.Current.CancellationToken);

        Assert.Equal(HttpStatusCode.Unauthorized, response.StatusCode);
    }

    [Theory]
    [InlineData("branch.read.all")]
    [InlineData("branch.read:1")]
    [InlineData("branch.update.all")]
    [InlineData("university.update")]
    public async Task Create_WithoutPermission_ShouldReturnForbidden(string permission)
    {
        using var host = factory.WithPermissions(permission);
        using var client = host.CreateHttpsClient();

        using var response = await client.PostAsJsonAsync(Endpoint, new { }, TestContext.Current.CancellationToken);

        Assert.Equal(HttpStatusCode.Forbidden, response.StatusCode);
    }

    [Theory]
    [InlineData("branch.read.all")]
    [InlineData("branch.create")]
    [InlineData("branch.update:invalid")]
    [InlineData("branch.update:0")]
    [InlineData("branch.update:-1")]
    [InlineData("university.update")]
    public async Task Update_WithoutPermission_ShouldReturnForbidden(string permission)
    {
        using var host = factory.WithPermissions(permission);
        using var client = host.CreateHttpsClient();

        using var response = await client.PutAsJsonAsync($"{Endpoint}/1", new { }, TestContext.Current.CancellationToken);

        Assert.Equal(HttpStatusCode.Forbidden, response.StatusCode);
    }

    [Fact]
    public async Task Create_AuthorizedUserWithInvalidBody_ShouldReturnBadRequest()
    {
        using var host = factory.WithPermissions(OrganizationPermissions.BranchCreate);
        using var client = host.CreateHttpsClient();

        using var response = await client.PostAsJsonAsync(Endpoint, new { }, TestContext.Current.CancellationToken);

        Assert.Equal(HttpStatusCode.BadRequest, response.StatusCode);
    }

    [Fact]
    public async Task Update_AuthorizedUserWithInvalidBody_ShouldReturnBadRequest()
    {
        using var host = factory.WithPermissions(OrganizationPermissions.BranchUpdateAll);
        using var client = host.CreateHttpsClient();

        using var response = await client.PutAsJsonAsync($"{Endpoint}/1", new { }, TestContext.Current.CancellationToken);

        Assert.Equal(HttpStatusCode.BadRequest, response.StatusCode);
    }
}
