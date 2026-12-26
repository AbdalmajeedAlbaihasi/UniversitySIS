using UniversitySIS.Application.Common.Results;

namespace UniversitySIS.Application.Organization.Errors;

public static class BranchErrors
{
    public static readonly Error NotFound = new(
        "Branch.NotFound", "Branch was not found.", ErrorType.NotFound);

    public static readonly Error InvalidId = new(
        "Branch.InvalidId", "Branch identifier must be positive.", ErrorType.Validation);

    public static readonly Error AccessDenied = new(
        "Branch.AccessDenied", "Access to branches is denied.", ErrorType.Forbidden);

    public static readonly Error DuplicateCode = new(
    "Branch.DuplicateCode", "The branch code already exists.", ErrorType.Conflict);

    public static readonly Error ConcurrencyConflict = new(
        "Branch.ConcurrencyConflict",
        "Branch data has been modified by another user. Reload and try again.",
        ErrorType.Conflict);
}
