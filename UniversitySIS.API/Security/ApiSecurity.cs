using System.Security.Claims;
using System.Text.Encodings.Web;
using Microsoft.AspNetCore.Authentication;
using Microsoft.AspNetCore.Authorization;
using Microsoft.Extensions.Options;
using UniversitySIS.API.Security.Permissions;
using UniversitySIS.API.Security.Policies;
using UniversitySIS.API.Services;

namespace UniversitySIS.API.Security;

public static class ApiSecurity
{
    public const string ReadinessPolicy = "Health.Readiness";
    private const string ClosedScheme = "ClosedUntilIdentity";

    public static IServiceCollection AddApiSecurity(this IServiceCollection services)
    {
        services.AddAuthentication(ClosedScheme)
            .AddScheme<AuthenticationSchemeOptions, ClosedAuthenticationHandler>(
                ClosedScheme, _ => { });

        services.AddAuthorization(options =>
        {
            var explicitPolicyRequired = new AuthorizationPolicyBuilder()
                .RequireAuthenticatedUser()
                .RequireAssertion(_ => false)
                .Build();

            options.DefaultPolicy = explicitPolicyRequired;
            options.FallbackPolicy = explicitPolicyRequired;

            options.AddPolicy(ReadinessPolicy, policy => policy
                .RequireAuthenticatedUser()
                .RequireClaim("permission", "health.ready"));

            options.AddPolicy(OrganizationPolicies.UniversityRead, policy => policy
                .RequireAuthenticatedUser()
                .RequireClaim("permission", OrganizationPermissions.UniversityRead));

            options.AddPolicy(OrganizationPolicies.UniversityUpdate, policy => policy
                .RequireAuthenticatedUser()
                .RequireClaim("permission", OrganizationPermissions.UniversityUpdate));

            options.AddPolicy(OrganizationPolicies.UniversitySettingsRead, policy => policy
                .RequireAuthenticatedUser()
                .RequireClaim("permission", OrganizationPermissions.UniversitySettingsRead));

            options.AddPolicy(OrganizationPolicies.UniversitySettingsUpdate, policy => policy
                .RequireAuthenticatedUser()
                .RequireClaim("permission", OrganizationPermissions.UniversitySettingsUpdate));

            options.AddPolicy(OrganizationPolicies.BranchRead, policy => policy
                .RequireAuthenticatedUser()
                .RequireAssertion(context =>
                {
                    if (context.User.Identity is not ClaimsIdentity { IsAuthenticated: true } identity)
                        return false;

                    return identity.FindAll("permission").Any(claim =>
                        claim.Value == OrganizationPermissions.BranchReadAll ||
                        BranchReadScope.TryGetBranchId(claim.Value, out _));
                }));
                        options.AddPolicy(OrganizationPolicies.BranchCreate, policy => policy
                .RequireAuthenticatedUser()
                .RequireAssertion(context =>
                {
                    if (context.User.Identity is not ClaimsIdentity { IsAuthenticated: true } identity)
                        return false;

                    return identity.HasClaim("permission", OrganizationPermissions.BranchCreate);
                }));

                        options.AddPolicy(OrganizationPolicies.BranchUpdate, policy => policy
                            .RequireAuthenticatedUser()
                            .RequireAssertion(context =>
                            {
                                if (context.User.Identity is not ClaimsIdentity { IsAuthenticated: true } identity)
                                    return false;

                                return identity.FindAll("permission").Any(claim =>
                                    claim.Value == OrganizationPermissions.BranchUpdateAll ||
                                    BranchWriteScope.TryGetBranchId(claim.Value, out _));
                            }));
        });

        return services;
    }

    public static IApplicationBuilder UseSecurityHeaders(this IApplicationBuilder app)
    {
        return app.Use(async (context, next) =>
        {
            context.Response.OnStarting(() =>
            {
                var headers = context.Response.Headers;
                headers["Cache-Control"] = "no-store";
                headers["X-Content-Type-Options"] = "nosniff";
                headers["X-Frame-Options"] = "DENY";
                headers["Referrer-Policy"] = "no-referrer";
                return Task.CompletedTask;
            });

            await next(context);
        });
    }
}

internal sealed class ClosedAuthenticationHandler(
    IOptionsMonitor<AuthenticationSchemeOptions> options,
    ILoggerFactory logger,
    UrlEncoder encoder)
    : AuthenticationHandler<AuthenticationSchemeOptions>(options, logger, encoder)
{
    protected override Task<AuthenticateResult> HandleAuthenticateAsync() =>
        Task.FromResult(AuthenticateResult.NoResult());

    protected override Task HandleChallengeAsync(AuthenticationProperties properties)
    {
        Response.Headers["WWW-Authenticate"] = "Bearer";
        return base.HandleChallengeAsync(properties);
    }
}
