using UniversitySIS.API.Security.Permissions;
using UniversitySIS.Application.Organization.Interfaces.Services;

namespace UniversitySIS.API.Services;

internal sealed class BranchClosureScope(IHttpContextAccessor accessor) : IBranchClosureScope
{
    public bool CanSchedule(long id) =>
        BranchClosurePermissions.Allows(accessor.HttpContext?.User, BranchClosurePermissions.Schedule, id);

    public bool CanCancel(long id) =>
        BranchClosurePermissions.Allows(accessor.HttpContext?.User, BranchClosurePermissions.Cancel, id);
}
