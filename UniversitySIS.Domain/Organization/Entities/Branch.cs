using UniversitySIS.Domain.Common;
using UniversitySIS.Domain.Exceptions;

namespace UniversitySIS.Domain.Organization.Entities;

public sealed class Branch : AuditableEntity
{
    public const int CodeMaxLength = 30;
    public const int NameMaxLength = 200;
    public const int CityMaxLength = 100;
    public const int AddressMaxLength = 500;
    public const int PhoneNumberMaxLength = 30;
    public const int EmailMaxLength = 254;

    public long UniversityId { get; private set; }

    public string Code { get; private set; } = null!;

    public string NameAr { get; private set; } = null!;

    public string NameEn { get; private set; } = null!;

    public string City { get; private set; } = null!;

    public string? Address { get; private set; }

    public string? PhoneNumber { get; private set; }

    public string? Email { get; private set; }

    public bool IsMain { get; private set; }

    public DateOnly EffectiveFrom { get; private set; }

    public DateOnly? EffectiveTo { get; private set; }

    public byte[] RowVersion { get; private set; } = [];

    private Branch()
    {
    }

    public static Branch Create(
        string code,
        string nameAr,
        string nameEn,
        string city,
        DateOnly effectiveFrom)
    {
        if (effectiveFrom == default)
        {
            throw new BusinessRuleViolationException(
                "Branch.InvalidOpeningDate",
                "The opening date is required.");
        }

        var branch = new Branch
        {
            UniversityId = University.SingleUniversityId,
            Code = ValidateRequiredText(
                code,
                CodeMaxLength,
                "Branch.InvalidCode"),
            EffectiveFrom = effectiveFrom,
            IsMain = false
        };

        branch.UpdateBasicInfo(nameAr, nameEn, city);

        return branch;
    }

    public static Branch CreateMain(
        string code,
        string nameAr,
        string nameEn,
        string city,
        DateOnly effectiveFrom,
        DateOnly today)
    {
        var branch = Create(
            code,
            nameAr,
            nameEn,
            city,
            effectiveFrom);

        branch.MarkAsMain(today);

        return branch;
    }

    public void UpdateBasicInfo(
        string nameAr,
        string nameEn,
        string city)
    {
        var validatedNameAr = ValidateRequiredText(
            nameAr,
            NameMaxLength,
            "Branch.InvalidArabicName");

        var validatedNameEn = ValidateRequiredText(
            nameEn,
            NameMaxLength,
            "Branch.InvalidEnglishName");

        var validatedCity = ValidateRequiredText(
            city,
            CityMaxLength,
            "Branch.InvalidCity");

        NameAr = validatedNameAr;
        NameEn = validatedNameEn;
        City = validatedCity;
    }

    public void UpdateContactInfo(
        string? address,
        string? phoneNumber,
        string? email)
    {
        var validatedAddress = ValidateOptionalText(
            address,
            AddressMaxLength,
            "Branch.InvalidAddress");

        var validatedPhoneNumber = ValidateOptionalText(
            phoneNumber,
            PhoneNumberMaxLength,
            "Branch.InvalidPhoneNumber");

        var validatedEmail = ValidateOptionalText(
            email,
            EmailMaxLength,
            "Branch.InvalidEmail");

        Address = validatedAddress;
        PhoneNumber = validatedPhoneNumber;
        Email = validatedEmail;
    }

    public bool IsActiveOn(DateOnly date)
    {
        return EffectiveFrom <= date &&
               (EffectiveTo is null ||
                date < EffectiveTo.Value);
    }

    public void ScheduleClosure(
        DateOnly effectiveTo,
        DateOnly today)
    {
        if (IsMain)
        {
            throw new BusinessRuleViolationException(
                "Branch.MainBranchCannotClose",
                "The main branch cannot be closed.");
        }

        if (EffectiveTo.HasValue)
        {
            throw new BusinessRuleViolationException(
                "Branch.ClosureAlreadyDefined",
                "A closing date has already been defined.");
        }

        if (effectiveTo <= EffectiveFrom ||
            effectiveTo < today)
        {
            throw new BusinessRuleViolationException(
                "Branch.InvalidClosingDate",
                "The closing date is invalid.");
        }

        EffectiveTo = effectiveTo;
    }

    public void CancelScheduledClosure(DateOnly today)
    {
        if (EffectiveTo is null)
        {
            throw new BusinessRuleViolationException(
                "Branch.NoScheduledClosure",
                "There is no scheduled closure.");
        }

        if (EffectiveTo.Value <= today)
        {
            throw new BusinessRuleViolationException(
                "Branch.AlreadyClosed",
                "The branch has already been closed.");
        }

        EffectiveTo = null;
    }

    public void MarkAsMain(DateOnly today)
    {
        if (IsMain)
        {
            throw new BusinessRuleViolationException(
                "Branch.AlreadyMain",
                "The branch is already the main branch.");
        }

        if (!IsActiveOn(today))
        {
            throw new BusinessRuleViolationException(
                "Branch.Inactive",
                "The branch must be active.");
        }

        if (EffectiveTo.HasValue)
        {
            throw new BusinessRuleViolationException(
                "Branch.HasScheduledClosure",
                "A branch scheduled for closure cannot become the main branch.");
        }

        IsMain = true;
    }

    public void RemoveMainStatus()
    {
        if (!IsMain)
        {
            throw new BusinessRuleViolationException(
                "Branch.NotMain",
                "The branch is not the main branch.");
        }

        IsMain = false;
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
