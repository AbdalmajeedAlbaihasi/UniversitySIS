using UniversitySIS.Application.Common.Results;
using UniversitySIS.Application.Common.Validation;
using UniversitySIS.Application.Organization.DTOs.UniversitySettings;
using UniversitySIS.Domain.Organization.Entities;

namespace UniversitySIS.Application.Organization.Validators;

public static class UpdateUniversitySettingsValidator
{
    public static Result<byte[]> Validate(UpdateUniversitySettingsDto request)
    {
        ArgumentNullException.ThrowIfNull(request);

        var errors = new List<FieldError>();

        ValidateLanguage(request.DefaultLanguage, errors);
        ValidateTimeZone(request.TimeZoneId, errors);

        var rowVersion = RowVersionValidator.Validate(request.RowVersion, errors);

        if (errors.Count > 0)
        {
            return Result<byte[]>.Failure(
                new Error("Validation.Failed", "Invalid university settings.", ErrorType.Validation, errors));
        }

        return Result<byte[]>.Success(rowVersion);
    }

    private static void ValidateLanguage(string? language, List<FieldError> errors)
    {
        if (string.IsNullOrWhiteSpace(language))
        {
            errors.Add(new FieldError("defaultLanguage", "Validation.Required", "Default language is required."));
            return;
        }

        var normalized = language.Trim().ToLowerInvariant();

        if (normalized is not (UniversitySettings.ArabicLanguage or UniversitySettings.EnglishLanguage))
        {
            errors.Add(new FieldError("defaultLanguage", "Validation.UnsupportedLanguage",
                "Supported languages are Arabic and English."));
        }
    }

    private static void ValidateTimeZone(string? timeZoneId, List<FieldError> errors)
    {
        if (string.IsNullOrWhiteSpace(timeZoneId))
        {
            errors.Add(new FieldError("timeZoneId", "Validation.Required", "Time zone is required."));
            return;
        }

        timeZoneId = timeZoneId.Trim();

        if (timeZoneId.Length > UniversitySettings.TimeZoneMaxLength)
        {
            errors.Add(new FieldError("timeZoneId", "Validation.MaxLength",
                $"Time zone cannot exceed {UniversitySettings.TimeZoneMaxLength} characters."));
            return;
        }

        if (!TimeZoneInfo.TryFindSystemTimeZoneById(timeZoneId, out var zone) || !zone.HasIanaId)
        {
            errors.Add(new FieldError("timeZoneId", "Validation.InvalidTimeZone",
                "A valid IANA time zone is required."));
        }
    }
}
