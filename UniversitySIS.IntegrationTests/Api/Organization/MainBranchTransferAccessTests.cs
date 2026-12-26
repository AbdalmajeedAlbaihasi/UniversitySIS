using System.Net;
using System.Net.Http.Json;
using UniversitySIS.Application.Organization.DTOs.Branches;
using UniversitySIS.IntegrationTests.Common;
using Xunit;

namespace UniversitySIS.IntegrationTests.Api.Organization;

public sealed class MainBranchTransferAccessTests(CustomWebApplicationFactory factory) : IClassFixture<CustomWebApplicationFactory>
{
    private const string Url = "/api/v1/branches/main/transfer";
    private static TransferMainBranchDto Request => new(1, 2, "AAAAAAAAAAE=", "AAAAAAAAAAI=");

    [Fact]
    public async Task Anonymous_Returns401()
    {
        using var client = factory.CreateHttpsClient();
        using var response = await client.PostAsJsonAsync(Url, Request, TestContext.Current.CancellationToken);
        Assert.Equal(HttpStatusCode.Unauthorized, response.StatusCode);
    }

    [Theory]
    [InlineData("branch.update.all")]
    [InlineData("branch.main.transfer:1")]
    [InlineData("branch.closure.schedule.all")]
    public async Task OtherPermissions_Return403(string permission)
    {
        using var host = factory.WithPermissions(permission);
        using var client = host.CreateHttpsClient();
        using var response = await client.PostAsJsonAsync(Url, Request, TestContext.Current.CancellationToken);
        Assert.Equal(HttpStatusCode.Forbidden, response.StatusCode);
    }

    [Fact]
    public async Task SameBranch_Returns400()
    {
        using var host = factory.WithPermissions("branch.main.transfer.all");
        using var client = host.CreateHttpsClient();
        using var response = await client.PostAsJsonAsync(Url, Request with { TargetBranchId = 1 }, TestContext.Current.CancellationToken);
        Assert.Equal(HttpStatusCode.BadRequest, response.StatusCode);
    }
}
