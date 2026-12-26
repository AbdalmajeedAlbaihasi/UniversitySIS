using UniversitySIS.Application.Common.Results;
using UniversitySIS.Application.Common.Validation;
using UniversitySIS.Application.Organization.DTOs.Branches;

namespace UniversitySIS.Application.Organization.Validators;

public static class UpdateBranchValidator
{
    public static Result<byte[]> Validate(UpdateBranchDto request)
    {
        ArgumentNullException.ThrowIfNull(request);

        var errors = new List<FieldError>();

        BranchValidationRules.ValidateBasicInfo(request.NameAr, request.NameEn, request.City, errors);

        BranchValidationRules.ValidateContactInfo(request.Address, request.PhoneNumber, request.Email, errors);

        var rowVersion = RowVersionValidator.Validate(request.RowVersion, errors);

        if (errors.Count > 0)
        {
            return Result<byte[]>.Failure(
                new Error("Validation.Failed", "Invalid branch data.", ErrorType.Validation, errors));
        }

        return Result<byte[]>.Success(rowVersion);
    }
}
