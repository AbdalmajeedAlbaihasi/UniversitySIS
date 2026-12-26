using System.Globalization;
using System.Security.Claims;
using UniversitySIS.API.Security.Permissions;
using UniversitySIS.Application.Organization.Interfaces.Services;

namespace UniversitySIS.API.Services;

public sealed class BranchReadScope : IBranchReadScope
{
    public bool CanReadAll { get; }

    public IReadOnlyCollection<long> AllowedBranchIds { get; }

    public BranchReadScope(IHttpContextAccessor accessor)
    {
        var identity = accessor.HttpContext?.User.Identity as ClaimsIdentity;

        if (identity?.IsAuthenticated != true)
        {
            AllowedBranchIds = Array.Empty<long>();
            return;
        }

        var permissions = identity.FindAll("permission")
            .Select(x => x.Value)
            .ToArray();

        CanReadAll = permissions.Contains(OrganizationPermissions.BranchReadAll);

        var ids = new HashSet<long>();

        foreach (var permission in permissions)
        {
            if (TryGetBranchId(permission, out var id))
                ids.Add(id);
        }

        AllowedBranchIds = Array.AsReadOnly(ids.ToArray());
    }

    public static bool TryGetBranchId(string permission, out long id)
    {
        id = 0;

        var prefix = OrganizationPermissions.BranchReadPrefix;

        if (!permission.StartsWith(prefix, StringComparison.Ordinal))
            return false;

        return long.TryParse(permission.AsSpan(prefix.Length), NumberStyles.None,
            CultureInfo.InvariantCulture, out id) && id > 0;
    }
}
