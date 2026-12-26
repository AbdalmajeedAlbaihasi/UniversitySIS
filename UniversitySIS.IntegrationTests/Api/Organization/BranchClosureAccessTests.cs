using System.Net;
using System.Net.Http.Json;
using UniversitySIS.IntegrationTests.Common;
using Xunit;

namespace UniversitySIS.IntegrationTests.Api.Organization;

public sealed class BranchClosureAccessTests(CustomWebApplicationFactory factory) : IClassFixture<CustomWebApplicationFactory>
{
    [Fact]
    public async Task AnonymousSchedule_Returns401()
    {
        using var client = factory.CreateHttpsClient();
        using var response = await client.PutAsJsonAsync("/api/v1/branches/2/closure", new { }, TestContext.Current.CancellationToken);
        Assert.Equal(HttpStatusCode.Unauthorized, response.StatusCode);
    }

    [Fact]
    public async Task ScheduleGrant_CannotCancel()
    {
        using var host = factory.WithPermissions("branch.closure.schedule:2");
        using var client = host.CreateHttpsClient();
        var body = new { rowVersion = "AAAAAAAAAAE=" };
        using var response = await client.PostAsJsonAsync("/api/v1/branches/2/closure/cancel", body, TestContext.Current.CancellationToken);
        Assert.Equal(HttpStatusCode.Forbidden, response.StatusCode);
    }

    [Fact]
    public async Task OtherBranch_IsHidden()
    {
        using var host = factory.WithPermissions("branch.closure.cancel:3");
        using var client = host.CreateHttpsClient();
        var body = new { rowVersion = "AAAAAAAAAAE=" };
        using var response = await client.PostAsJsonAsync("/api/v1/branches/2/closure/cancel", body, TestContext.Current.CancellationToken);
        Assert.Equal(HttpStatusCode.NotFound, response.StatusCode);
    }
}
