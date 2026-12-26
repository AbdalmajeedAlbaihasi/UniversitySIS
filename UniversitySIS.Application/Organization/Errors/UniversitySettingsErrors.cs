using UniversitySIS.Application.Common.Results;

namespace UniversitySIS.Application.Organization.Errors;

public static class UniversitySettingsErrors
{
    public static readonly Error NotFound = new(
        "UniversitySettings.NotFound", "University settings were not found.", ErrorType.NotFound);

    public static readonly Error ConcurrencyConflict = new(
        "UniversitySettings.ConcurrencyConflict",
        "University settings have been modified by another user. Reload and try again.",
        ErrorType.Conflict);
}
