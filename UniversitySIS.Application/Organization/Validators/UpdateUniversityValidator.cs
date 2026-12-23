using System.Net.Mail;
using UniversitySIS.Application.Common.Results;
using UniversitySIS.Application.Organization.DTOs.Universities;

namespace UniversitySIS.Application.Organization.Validators;

public static class UpdateUniversityValidator
{
    public static Result<byte[]> Validate(UpdateUniversityDto request)
    {
        ArgumentNullException.ThrowIfNull(request);

        var errors = new List<FieldError>();

        ValidateRequiredText(request.NameAr, "nameAr", 200, errors);
        ValidateRequiredText(request.NameEn, "nameEn", 200, errors);

        ValidateOptionalText(request.PhoneNumber, "phoneNumber", 30, errors);
        ValidateOptionalText(request.Address, "address", 500, errors);

        ValidateEmail(request.Email, errors);
        ValidateWebsite(request.Website, errors);

        var rowVersion = ValidateRowVersion(request.RowVersion, errors);

        if (errors.Count > 0)
        {
            return Result<byte[]>.Failure(
                new Error("Validation.Failed", "Invalid university data.", ErrorType.Validation, errors));
        }

        return Result<byte[]>.Success(rowVersion);
    }

    private static void ValidateRequiredText(string? value, string field, int maxLength, List<FieldError> errors)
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

    private static void ValidateEmail(string? email, List<FieldError> errors)
    {
        if (string.IsNullOrWhiteSpace(email))
            return;

        email = email.Trim();

        if (email.Length > 254)
        {
            errors.Add(new FieldError("email", "Validation.MaxLength", "Email cannot exceed 254 characters."));
            return;
        }

        if (!MailAddress.TryCreate(email, out var address) || address.Address != email)
            errors.Add(new FieldError("email", "Validation.InvalidEmail", "Invalid email address."));
    }

    private static void ValidateWebsite(string? website, List<FieldError> errors)
    {
        if (string.IsNullOrWhiteSpace(website))
            return;

        website = website.Trim();

        if (website.Length > 500)
        {
            errors.Add(new FieldError("website", "Validation.MaxLength", "Website cannot exceed 500 characters."));
            return;
        }

        if (!Uri.TryCreate(website, UriKind.Absolute, out var uri) ||
            (uri.Scheme != Uri.UriSchemeHttp && uri.Scheme != Uri.UriSchemeHttps) ||
            string.IsNullOrWhiteSpace(uri.Host) || !string.IsNullOrEmpty(uri.UserInfo))
        {
            errors.Add(new FieldError("website", "Validation.InvalidWebsite", "Invalid website URL."));
        }
    }

    private static byte[] ValidateRowVersion(string? value, List<FieldError> errors)
    {
        if (string.IsNullOrWhiteSpace(value))
        {
            errors.Add(new FieldError("rowVersion", "Validation.Required", "Row version is required."));
            return Array.Empty<byte>();
        }

        var bytes = new byte[8];

        if (value.Length != 12 || !Convert.TryFromBase64String(value, bytes, out var written) ||
            written != 8 || Convert.ToBase64String(bytes) != value)
        {
            errors.Add(new FieldError("rowVersion", "Validation.InvalidRowVersion", "Invalid row version."));
            return Array.Empty<byte>();
        }

        return bytes;
    }
}
