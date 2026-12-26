using UniversitySIS.API.Security.Permissions;
using UniversitySIS.API.Services;
using UniversitySIS.Application.Organization.Interfaces.Services;
using UniversitySIS.Application.Organization.Services;

namespace UniversitySIS.API.Security;

internal static class BranchClosureRegistration
{
    internal static void AddBranchClosures(IServiceCollection services)
    {
        services.AddScoped<IBranchClosureService, BranchClosureService>();
        services.AddScoped<IBranchClosureScope, BranchClosureScope>();
        services.AddAuthorization(options =>
        {
            foreach (var operation in new[] { BranchClosurePermissions.Schedule, BranchClosurePermissions.Cancel })
            {
                options.AddPolicy(operation, policy => policy.RequireAuthenticatedUser()
                    .RequireAssertion(context => BranchClosurePermissions.Allows(context.User, operation)));
            }
        });
    }
}
