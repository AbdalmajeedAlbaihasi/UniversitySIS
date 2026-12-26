using System.Globalization;
using System.Security.Claims;

namespace UniversitySIS.API.Security.Permissions;

public static class BranchClosurePermissions
{
    public const string Schedule = "branch.closure.schedule";
    public const string Cancel = "branch.closure.cancel";

    public static bool Allows(ClaimsPrincipal? user, string operation, long? id = null)
    {
        if (user?.Identity is not ClaimsIdentity { IsAuthenticated: true } identity)
            return false;

        foreach (var claim in identity.FindAll("permission"))
        {
            if (claim.Value == operation + ".all")
                return true;

            var prefix = operation + ":";
            if (claim.Value.StartsWith(prefix, StringComparison.Ordinal) &&
                long.TryParse(claim.Value.AsSpan(prefix.Length), NumberStyles.None, CultureInfo.InvariantCulture, out var grant)
                && grant > 0 && (!id.HasValue || grant == id.Value))
                return true;
        }

        return false;
    }
}
