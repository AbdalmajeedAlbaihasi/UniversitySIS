using UniversitySIS.Application.Common.Results;
using UniversitySIS.Application.Organization.DTOs.Branches;
using UniversitySIS.Domain.Organization.Entities;

namespace UniversitySIS.Application.Organization.Validators;

public static class CreateBranchValidator
{
    public static Result Validate(CreateBranchDto request)
    {
        ArgumentNullException.ThrowIfNull(request);

        var errors = new List<FieldError>();

        BranchValidationRules.ValidateRequiredText(request.Code, "code", Branch.CodeMaxLength, errors);

        BranchValidationRules.ValidateBasicInfo(request.NameAr, request.NameEn, request.City, errors);

        BranchValidationRules.ValidateContactInfo(request.Address, request.PhoneNumber, request.Email, errors);

        if (request.EffectiveFrom == default)
            errors.Add(new FieldError("effectiveFrom", "Validation.Required", "Opening date is required."));

        if (errors.Count > 0)
            return Result.Failure(new Error("Validation.Failed", "Invalid branch data.", ErrorType.Validation, errors));

        return Result.Success();
    }
}
