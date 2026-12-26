using System.Security.Claims;
using UniversitySIS.Application.Organization.Interfaces.Repositories;
using UniversitySIS.Application.Organization.Services;
using UniversitySIS.Infrastructure.Persistence.Organization.Repositories;

namespace UniversitySIS.API.Security;

internal sealed class MainBranchTransferAccess(IHttpContextAccessor accessor) : IMainBranchTransferAccess
{
    public const string Permission = "branch.main.transfer.all";

    public bool IsAllowed => Allows(accessor.HttpContext?.User);

    public static bool Allows(ClaimsPrincipal? user) =>
        user?.Identity is ClaimsIdentity { IsAuthenticated: true } identity &&
        identity.HasClaim("permission", Permission);
}

internal static class MainBranchTransferRegistration
{
    internal static void Register(IServiceCollection services)
    {
        services.AddScoped<IMainBranchTransferAccess, MainBranchTransferAccess>();
        services.AddScoped<IMainBranchTransferStore, MainBranchTransferStore>();
        services.AddScoped<MainBranchTransferService>();
        services.AddAuthorization(options => options.AddPolicy(MainBranchTransferAccess.Permission,
            policy => policy.RequireAuthenticatedUser().RequireAssertion(ctx => MainBranchTransferAccess.Allows(ctx.User))));
    }
}
