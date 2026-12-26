using UniversitySIS.Domain.Common;
using UniversitySIS.Domain.Exceptions;

namespace UniversitySIS.Domain.Organization.Entities;

public sealed class UniversitySettings : AuditableEntity
{
    public const int LanguageMaxLength = 10;
    public const int TimeZoneMaxLength = 100;

    public const string ArabicLanguage = "ar";
    public const string EnglishLanguage = "en";
    public const string DefaultTimeZone = "Asia/Aden";

    public string DefaultLanguage { get; private set; } = null!;

    public string TimeZoneId { get; private set; } = null!;

    public byte[] RowVersion { get; private set; } = [];

    private UniversitySettings()
    {
    }

    public static UniversitySettings CreateDefault()
    {
        return new UniversitySettings
        {
            Id = University.SingleUniversityId,
            DefaultLanguage = ArabicLanguage,
            TimeZoneId = DefaultTimeZone
        };
    }

    public void ChangeDefaultLanguage(string language)
    {
        if (string.IsNullOrWhiteSpace(language))
        {
            throw new BusinessRuleViolationException(
                "UniversitySettings.LanguageRequired",
                "The default language is required.");
        }

        var normalizedLanguage =
            language.Trim().ToLowerInvariant();

        if (normalizedLanguage is not
            (ArabicLanguage or EnglishLanguage))
        {
            throw new BusinessRuleViolationException(
                "UniversitySettings.UnsupportedLanguage",
                "The selected language is not supported.");
        }

        DefaultLanguage = normalizedLanguage;
    }

    public void ChangeTimeZone(string timeZoneId)
    {
        if (string.IsNullOrWhiteSpace(timeZoneId))
        {
            throw new BusinessRuleViolationException(
                "UniversitySettings.TimeZoneRequired",
                "The time zone is required.");
        }

        var normalizedTimeZone = timeZoneId.Trim();

        if (normalizedTimeZone.Length > TimeZoneMaxLength)
        {
            throw new BusinessRuleViolationException(
                "UniversitySettings.InvalidTimeZone",
                "The time zone identifier is too long.");
        }

        TimeZoneId = normalizedTimeZone;
    }
}
