using Asp.Versioning;
using Microsoft.AspNetCore.Builder;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.TestHost;
using Microsoft.AspNetCore.Hosting;
using Microsoft.AspNetCore.Http;
using Microsoft.Extensions.DependencyInjection;
using System.Net;
using System.Net.Http.Headers;
using System.Text.Json;
using UniversitySIS.API.Controllers;
using UniversitySIS.IntegrationTests.Common;
using Xunit;

namespace UniversitySIS.IntegrationTests.Api;

[ApiVersion("1.0")]
public sealed class GuardProbeController : BaseApiController
{
    [HttpGet("unmarked")]
    public IActionResult Unmarked() => Ok();

    [Authorize]
    [HttpGet("default")]
    public IActionResult DefaultPolicy() => Ok();
}

public sealed class SecurityTests(CustomWebApplicationFactory factory)
    : IClassFixture<CustomWebApplicationFactory>
{
    [Theory]
    [InlineData("/api/v1/GuardProbe/unmarked")]
    [InlineData("/api/v1/GuardProbe/default")]
    [InlineData("/health/ready")]
    public async Task Anonymous_ShouldRequireAuthentication(string path)
    {
        using var host = factory.WithWebHostBuilder(builder =>
            builder.ConfigureTestServices(services =>
            {
                services.AddSingleton<IStartupFilter>(new MatchFilter());
                services.AddControllers().AddApplicationPart(typeof(GuardProbeController).Assembly);
                services.AddAuthorization(options => options.AddPolicy("Probe.Access",
                    policy => policy.RequireAuthenticatedUser()));
            }));
        using var client = host.CreateHttpsClient();
        using var response = await client.GetAsync(path, TestContext.Current.CancellationToken);
        Assert.Equal("yes", Assert.Single(response.Headers.GetValues("X-Test-Matched")));
        Assert.Contains(response.Headers.WwwAuthenticate, item => item.Scheme == "Bearer");
        await AssertProblemAsync(response, HttpStatusCode.Unauthorized, TestContext.Current.CancellationToken);
    }

    [Theory]
    [InlineData("/api/v1/GuardProbe/unmarked")]
    [InlineData("/api/v1/GuardProbe/default")]
    [InlineData("/health/ready")]
    public async Task AuthenticatedWithoutPermission_ShouldBeForbidden(string path)
    {
        using var host = factory.WithTestIdentity();
        using var client = host.CreateHttpsClient();
        using var response = await client.GetAsync(path, TestContext.Current.CancellationToken);
        await AssertProblemAsync(response, HttpStatusCode.Forbidden, TestContext.Current.CancellationToken);
    }

    [Fact]
    public async Task InvalidBearer_ShouldNotGrantReadinessAccess()
    {
        using var client = factory.CreateHttpsClient();
        client.DefaultRequestHeaders.Authorization = new AuthenticationHeaderValue("Bearer", "invalid");
        using var response = await client.GetAsync("/health/ready", TestContext.Current.CancellationToken);
        await AssertProblemAsync(response, HttpStatusCode.Unauthorized, TestContext.Current.CancellationToken);
    }

    [Fact]
    public async Task Live_ShouldRemainPublicWithSecurityHeaders()
    {
        using var client = factory.CreateHttpsClient();
        using var response = await client.GetAsync("/health/live", TestContext.Current.CancellationToken);
        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
        AssertHeaders(response);
    }

    [Theory]
    [InlineData("ok", 200)]
    [InlineData("unexpected", 500)]
    public async Task AuthorizedProbe_ShouldRetainHeaders(string scenario, int expected)
    {
        using var host = factory.WithTestIdentity();
        using var client = host.CreateHttpsClient();
        using var response = await client.GetAsync("/api/v1/Probe/" + scenario,
            TestContext.Current.CancellationToken);
        Assert.Equal(expected, (int)response.StatusCode);
        AssertHeaders(response);
    }

    private static async Task AssertProblemAsync(HttpResponseMessage response,
        HttpStatusCode status, CancellationToken cancellationToken)
    {
        Assert.Equal(status, response.StatusCode);
        AssertHeaders(response);
        Assert.Equal("application/problem+json", response.Content.Headers.ContentType?.MediaType);
        using var json = JsonDocument.Parse(await response.Content.ReadAsStringAsync(cancellationToken));
        Assert.Equal((int)status, json.RootElement.GetProperty("status").GetInt32());
        Assert.False(string.IsNullOrWhiteSpace(json.RootElement.GetProperty("code").GetString()));
        Assert.False(string.IsNullOrWhiteSpace(json.RootElement.GetProperty("traceId").GetString()));
    }

    private sealed class MatchFilter : IStartupFilter
    {
        public Action<IApplicationBuilder> Configure(Action<IApplicationBuilder> next) => app =>
        {
            app.Use(async (context, run) =>
            {
                context.Response.OnStarting(() =>
                {
                    if (context.GetEndpoint() is not null)
                        context.Response.Headers["X-Test-Matched"] = "yes";
                    return Task.CompletedTask;
                });
                await run(context);
            });
            next(app);
        };
    }

    private static void AssertHeaders(HttpResponseMessage response)
    {
        Assert.True(response.Headers.CacheControl?.NoStore);
        Assert.Equal("nosniff", Assert.Single(response.Headers.GetValues("X-Content-Type-Options")));
        Assert.Equal("DENY", Assert.Single(response.Headers.GetValues("X-Frame-Options")));
        Assert.Equal("no-referrer", Assert.Single(response.Headers.GetValues("Referrer-Policy")));
    }


}
