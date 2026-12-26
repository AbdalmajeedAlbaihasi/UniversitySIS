using UniversitySIS.Application.Common.Results;

namespace UniversitySIS.Application.Organization.Validators;

public static class BranchClosureValidator
{
    public static Result<byte[]> Validate(string? rowVersion, DateOnly? effectiveTo)
    {
        var errors = new List<FieldError>();
        if (effectiveTo.HasValue && effectiveTo.Value == default)
            errors.Add(new FieldError("effectiveTo", "Validation.Required", "Closing date is required."));

        var version = new byte[8];
        if (rowVersion is not { Length: 12 } || !Convert.TryFromBase64String(rowVersion, version, out var count)
            || count != 8 || Convert.ToBase64String(version) != rowVersion)
            errors.Add(new FieldError("rowVersion", "Validation.InvalidRowVersion", "Invalid row version."));
        if (errors.Count != 0)
            return Result<byte[]>.Failure(new Error("Validation.Failed", "Invalid closure data.", ErrorType.Validation, errors));

        return Result<byte[]>.Success(version);
    }
}
