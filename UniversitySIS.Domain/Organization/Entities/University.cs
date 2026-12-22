using UniversitySIS.Domain.Common;
using UniversitySIS.Domain.Exceptions;

namespace UniversitySIS.Domain.Organization.Entities;

public sealed class University : AuditableEntity
{
    public const long SingleUniversityId = 1;

    public const int CodeMaxLength = 30;
    public const int NameMaxLength = 200;
    public const int LogoPathMaxLength = 500;
    public const int EmailMaxLength = 254;
    public const int PhoneNumberMaxLength = 30;
    public const int WebsiteMaxLength = 500;
    public const int AddressMaxLength = 500;

    public string Code { get; private set; } = null!;

    public string NameAr { get; private set; } = null!;

    public string NameEn { get; private set; } = null!;

    public string? LogoPath { get; private set; }

    public string? Email { get; private set; }

    public string? PhoneNumber { get; private set; }

    public string? Website { get; private set; }

    public string? Address { get; private set; }

    public bool IsActive { get; private set; }

    public byte[] RowVersion { get; private set; } = [];

    private University()
    {
    }

    public static University Create(
        string code,
        string nameAr,
        string nameEn)
    {
        var university = new University
        {
            Id = SingleUniversityId,
            Code = ValidateRequiredText(
                code,
                CodeMaxLength,
                "University.InvalidCode"),
            IsActive = true
        };

        university.UpdateBasicInfo(nameAr, nameEn);

        return university;
    }

    public void UpdateBasicInfo(
        string nameAr,
        string nameEn)
    {
        var arabicName = ValidateRequiredText(
            nameAr,
            NameMaxLength,
            "University.InvalidArabicName");

        var englishName = ValidateRequiredText(
            nameEn,
            NameMaxLength,
            "University.InvalidEnglishName");

        NameAr = arabicName;
        NameEn = englishName;
    }

    public void UpdateContactInfo(
        string? email,
        string? phoneNumber,
        string? website,
        string? address)
    {
        var validatedEmail = ValidateOptionalText(
            email,
            EmailMaxLength,
            "University.InvalidEmail");

        var validatedPhone = ValidateOptionalText(
            phoneNumber,
            PhoneNumberMaxLength,
            "University.InvalidPhoneNumber");

        var validatedWebsite = ValidateOptionalText(
            website,
            WebsiteMaxLength,
            "University.InvalidWebsite");

        var validatedAddress = ValidateOptionalText(
            address,
            AddressMaxLength,
            "University.InvalidAddress");

        Email = validatedEmail;
        PhoneNumber = validatedPhone;
        Website = validatedWebsite;
        Address = validatedAddress;
    }

    public void ChangeLogo(string logoPath)
    {
        LogoPath = ValidateRequiredText(
            logoPath,
            LogoPathMaxLength,
            "University.InvalidLogoPath");
    }

    public void RemoveLogo()
    {
        LogoPath = null;
    }

    public void Activate()
    {
        if (IsActive)
        {
            throw new BusinessRuleViolationException(
                "University.AlreadyActive",
                "The university is already active.");
        }

        IsActive = true;
    }

    public void Deactivate()
    {
        if (!IsActive)
        {
            throw new BusinessRuleViolationException(
                "University.AlreadyInactive",
                "The university is already inactive.");
        }

        IsActive = false;
    }

    private static string ValidateRequiredText(
        string value,
        int maxLength,
        string errorCode)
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

    private static string? ValidateOptionalText(
        string? value,
        int maxLength,
        string errorCode)
    {
        if (string.IsNullOrWhiteSpace(value))
            return null;

        return ValidateRequiredText(
            value,
            maxLength,
            errorCode);
    }
}
