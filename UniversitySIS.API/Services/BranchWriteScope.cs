using System.Globalization;
using System.Security.Claims;
using UniversitySIS.API.Security.Permissions;
using UniversitySIS.Application.Organization.Interfaces.Services;

namespace UniversitySIS.API.Services;

public sealed class BranchWriteScope : IBranchWriteScope
{
    public bool CanCreate { get; }

    public bool CanUpdateAll { get; }

    public IReadOnlyCollection<long> AllowedUpdateBranchIds { get; }

    public BranchWriteScope(IHttpContextAccessor accessor)
    {
        var identity = accessor.HttpContext?.User.Identity as ClaimsIdentity;

        if (identity?.IsAuthenticated != true)
        {
            AllowedUpdateBranchIds = Array.Empty<long>();
            return;
        }

        var permissions = identity.FindAll("permission")
            .Select(x => x.Value)
            .ToArray();

        CanCreate = permissions.Contains(OrganizationPermissions.BranchCreate);
        CanUpdateAll = permissions.Contains(OrganizationPermissions.BranchUpdateAll);

        var ids = new HashSet<long>();

        foreach (var permission in permissions)
        {
            if (TryGetBranchId(permission, out var id))
                ids.Add(id);
        }

        AllowedUpdateBranchIds = Array.AsReadOnly(ids.ToArray());
    }

    public static bool TryGetBranchId(string permission, out long id)
    {
        id = 0;

        var prefix = OrganizationPermissions.BranchUpdatePrefix;

        if (!permission.StartsWith(prefix, StringComparison.Ordinal))
            return false;

        return long.TryParse(permission.AsSpan(prefix.Length), NumberStyles.None,
            CultureInfo.InvariantCulture, out id) && id > 0;
    }
}
