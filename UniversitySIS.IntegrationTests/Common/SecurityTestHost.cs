using Microsoft.AspNetCore.Authentication;
using Microsoft.AspNetCore.Mvc.Testing;
using Microsoft.AspNetCore.TestHost;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Options;
using System.Security.Claims;
using System.Text.Encodings.Web;
using UniversitySIS.IntegrationTests.Api;

namespace UniversitySIS.IntegrationTests.Common;

internal static class SecurityTestHost
{
    public static WebApplicationFactory<Program> WithTestIdentity(
        this CustomWebApplicationFactory factory, bool monitor = false) =>
        factory.WithWebHostBuilder(builder => builder.ConfigureTestServices(services =>
        {
            var scheme = monitor ? "TestMonitor" : "TestUser";
            services.AddAuthentication(options => options.DefaultScheme = scheme)
                .AddScheme<AuthenticationSchemeOptions, TestIdentityHandler>(scheme, _ => { });
            services.AddAuthorization(options => options.AddPolicy("Probe.Access",
                policy => policy.RequireAuthenticatedUser()));
            services.AddControllers().AddApplicationPart(typeof(ProbeController).Assembly);
        }));

    public static HttpClient CreateHttpsClient(this WebApplicationFactory<Program> host) =>
        host.CreateClient(new WebApplicationFactoryClientOptions
        {
            BaseAddress = new Uri("https://localhost"),
            AllowAutoRedirect = false
        });
}

internal sealed class TestIdentityHandler(
    IOptionsMonitor<AuthenticationSchemeOptions> options,
    ILoggerFactory logger,
    UrlEncoder encoder)
    : AuthenticationHandler<AuthenticationSchemeOptions>(options, logger, encoder)
{
    protected override Task<AuthenticateResult> HandleAuthenticateAsync()
    {
        var identity = new ClaimsIdentity(Scheme.Name);
        identity.AddClaim(new Claim(ClaimTypes.NameIdentifier, "101"));

        if (Scheme.Name == "TestMonitor")
            identity.AddClaim(new Claim("permission", "health.ready"));

        var ticket = new AuthenticationTicket(new ClaimsPrincipal(identity), Scheme.Name);
        return Task.FromResult(AuthenticateResult.Success(ticket));
    }
}
