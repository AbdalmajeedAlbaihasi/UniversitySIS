using UniversitySIS.Application.Common.Results;

namespace UniversitySIS.Application.Organization.Errors;

internal static class BranchClosureErrors
{
    internal static readonly Error InvalidId = new("Branch.InvalidId", "Branch ID must be positive.", ErrorType.Validation);
    internal static readonly Error NotFound = new("Branch.NotFound", "Branch was not found.", ErrorType.NotFound);
    internal static readonly Error ConcurrencyConflict = new("Branch.ConcurrencyConflict", "The branch has changed. Reload it and try again.", ErrorType.Conflict);
}
