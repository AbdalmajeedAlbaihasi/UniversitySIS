using UniversitySIS.Application.Common.Results;

namespace UniversitySIS.Application.Organization.Errors;

public static class UniversityErrors
{
    public static readonly Error NotFound = new(
        "University.NotFound", "University was not found.", ErrorType.NotFound);

    public static readonly Error ConcurrencyConflict = new(
        "University.ConcurrencyConflict",
        "University data has been modified by another user. Reload and try again.",
        ErrorType.Conflict);
}
