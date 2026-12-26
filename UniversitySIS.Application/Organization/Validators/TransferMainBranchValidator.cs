using UniversitySIS.Application.Common.Results;
using UniversitySIS.Application.Organization.DTOs.Branches;

namespace UniversitySIS.Application.Organization.Validators;

public static class TransferMainBranchValidator
{
    public static Result Validate(TransferMainBranchDto request)
    {
        ArgumentNullException.ThrowIfNull(request);
        var errors = new List<FieldError>();
        if (request.CurrentBranchId <= 0)
            errors.Add(new("currentBranchId", "Branch.InvalidId", "A positive current branch ID is required."));
        if (request.TargetBranchId <= 0)
            errors.Add(new("targetBranchId", "Branch.InvalidId", "A positive target branch ID is required."));
        else if (request.TargetBranchId == request.CurrentBranchId)
            errors.Add(new("targetBranchId", "Branch.SameBranch", "Select a different branch."));

        ValidateVersion(request.CurrentRowVersion, "currentRowVersion", errors);
        ValidateVersion(request.TargetRowVersion, "targetRowVersion", errors);
        if (errors.Count == 0)
            return Result.Success();

        return Result.Failure(new Error("Validation.Failed", "Invalid main branch transfer.", ErrorType.Validation, errors));
    }

    private static void ValidateVersion(string? value, string field, List<FieldError> errors)
    {
        Span<byte> buffer = stackalloc byte[8];
        if (value is not { Length: 12 } || !Convert.TryFromBase64String(value, buffer, out var count)
            || count != 8 || Convert.ToBase64String(buffer) != value)
            errors.Add(new(field, "Validation.InvalidRowVersion", "A valid row version is required."));
    }
}
