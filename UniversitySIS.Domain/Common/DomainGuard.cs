using UniversitySIS.Domain.Exceptions;

namespace UniversitySIS.Domain.Common;

internal static class DomainGuard
{
    public static string RequiredText(string value,int maxLength,string errorCode)
    {
        if (string.IsNullOrWhiteSpace(value))
        {
            throw new BusinessRuleViolationException(
                errorCode,
                "A required value is missing.");
        }

        var normalizedValue = value.Trim();

        if (normalizedValue.Length > maxLength)
        {
            throw new BusinessRuleViolationException(
                errorCode,
                $"The value cannot exceed {maxLength} characters.");
        }

        return normalizedValue;
    }

    public static string? OptionalText(string? value,int maxLength,string errorCode)
    {
        if (string.IsNullOrWhiteSpace(value))
            return null;

        return RequiredText(value,maxLength,errorCode);
    }
}
