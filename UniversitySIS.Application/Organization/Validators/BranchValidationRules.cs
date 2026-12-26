using System.Net.Mail;
using UniversitySIS.Application.Common.Results;
using UniversitySIS.Domain.Organization.Entities;

namespace UniversitySIS.Application.Organization.Validators;

internal static class BranchValidationRules
{
    public static void ValidateBasicInfo(string? nameAr, string? nameEn, string? city, List<FieldError> errors)
    {
        ValidateRequiredText(nameAr, "nameAr", Branch.NameMaxLength, errors);
        ValidateRequiredText(nameEn, "nameEn", Branch.NameMaxLength, errors);
        ValidateRequiredText(city, "city", Branch.CityMaxLength, errors);
    }

    public static void ValidateContactInfo(string? address, string? phoneNumber, string? email, List<FieldError> errors)
    {
        ValidateOptionalText(address, "address", Branch.AddressMaxLength, errors);
        ValidateOptionalText(phoneNumber, "phoneNumber", Branch.PhoneNumberMaxLength, errors);

        if (string.IsNullOrWhiteSpace(email))
            return;

        email = email.Trim();

        if (email.Length > Branch.EmailMaxLength)
        {
            errors.Add(new FieldError("email", "Validation.MaxLength",
                $"Email cannot exceed {Branch.EmailMaxLength} characters."));

            return;
        }

        if (!MailAddress.TryCreate(email, out var parsed) || parsed.Address != email)
            errors.Add(new FieldError("email", "Validation.InvalidEmail", "Invalid email address."));
    }

    public static void ValidateRequiredText(string? value, string field, int maxLength, List<FieldError> errors)
    {
        if (string.IsNullOrWhiteSpace(value))
        {
            errors.Add(new FieldError(field, "Validation.Required", "This field is required."));
            return;
        }

        ValidateOptionalText(value, field, maxLength, errors);
    }

    private static void ValidateOptionalText(string? value, string field, int maxLength, List<FieldError> errors)
    {
        if (value is not null && value.Trim().Length > maxLength)
        {
            errors.Add(new FieldError(field, "Validation.MaxLength",
                $"This field cannot exceed {maxLength} characters."));
        }
    }
}
