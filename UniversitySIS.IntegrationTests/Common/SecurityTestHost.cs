using System.Security.Claims;
using System.Text.Encodings.Web;
using Microsoft.AspNetCore.Authentication;
using Microsoft.AspNetCore.Mvc.Testing;
using Microsoft.AspNetCore.TestHost;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.DependencyInjection.Extensions;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Options;
using UniversitySIS.Infrastructure.Persistence;
using UniversitySIS.Infrastructure.Persistence.Interceptors;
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

    public static WebApplicationFactory<Program> WithPermissions(
    this CustomWebApplicationFactory factory, params string[] permissions)
    {
        return factory.WithWebHostBuilder(builder => builder.ConfigureTestServices(services =>
        {
            services.AddSingleton(new TestPermissions(permissions.ToArray()));

            services.AddAuthentication(options => options.DefaultScheme = "TestPermissions")
                .AddScheme<AuthenticationSchemeOptions, PermissionIdentityHandler>(
                    "TestPermissions", _ => { });
        }));
    }

    public static WebApplicationFactory<Program> WithTestDatabase(
    this WebApplicationFactory<Program> factory, SqlServerTestDatabase database)
    {
        return factory.WithWebHostBuilder(builder => builder.ConfigureTestServices(services =>
        {
            services.RemoveAll<UniversityDbContext>();

            services.AddScoped<UniversityDbContext>(provider =>
            {
                var interceptor = provider.GetRequiredService<AuditableEntityInterceptor>();

                var options = new DbContextOptionsBuilder<UniversityDbContext>()
                    .UseSqlServer(database.ConnectionString)
                    .AddInterceptors(interceptor)
                    .Options;

                return new UniversityDbContext(options);
            });
        }));
    }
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

internal sealed record TestPermissions(string[] Values);

internal sealed class PermissionIdentityHandler(
    IOptionsMonitor<AuthenticationSchemeOptions> options,
    ILoggerFactory logger,
    UrlEncoder encoder,
    TestPermissions permissions)
    : AuthenticationHandler<AuthenticationSchemeOptions>(options, logger, encoder)
{
    protected override Task<AuthenticateResult> HandleAuthenticateAsync()
    {
        var identity = new ClaimsIdentity(Scheme.Name);

        identity.AddClaim(new Claim(ClaimTypes.NameIdentifier, "1001"));

        foreach (var permission in permissions.Values.Distinct(StringComparer.Ordinal))
            identity.AddClaim(new Claim("permission", permission));

        var principal = new ClaimsPrincipal(identity);
        var ticket = new AuthenticationTicket(principal, Scheme.Name);

        return Task.FromResult(AuthenticateResult.Success(ticket));
    }
}
