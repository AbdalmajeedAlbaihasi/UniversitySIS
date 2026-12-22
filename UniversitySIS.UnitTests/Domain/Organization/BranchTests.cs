using UniversitySIS.Domain.Exceptions;
using UniversitySIS.Domain.Organization.Entities;
using Xunit;

namespace UniversitySIS.UnitTests.Domain.Organization;

public sealed class BranchTests
{
    private static readonly DateOnly OpeningDate =
        new(2026, 1, 1);

    private static readonly DateOnly Today =
        new(2026, 6, 1);

    private static Branch CreateBranch()
    {
        return Branch.Create(
            "ADN",
            "فرع عدن",
            "Aden Branch",
            "Aden",
            OpeningDate);
    }

    private static Branch CreateMainBranch()
    {
        return Branch.CreateMain(
            "SAN",
            "فرع صنعاء",
            "Sanaa Branch",
            "Sanaa",
            OpeningDate,
            Today);
    }

    [Fact]
    public void Create_ShouldCreateRegularBranch()
    {
        var branch = CreateBranch();

        Assert.Equal(1L, branch.UniversityId);
        Assert.Equal("ADN", branch.Code);
        Assert.Equal("فرع عدن", branch.NameAr);
        Assert.Equal("Aden Branch", branch.NameEn);
        Assert.Equal("Aden", branch.City);
        Assert.False(branch.IsMain);
        Assert.Equal(OpeningDate, branch.EffectiveFrom);
        Assert.Null(branch.EffectiveTo);
    }

    [Fact]
    public void CreateMain_ShouldCreateMainBranch()
    {
        var branch = CreateMainBranch();

        Assert.True(branch.IsMain);
        Assert.True(branch.IsActiveOn(Today));
    }

    [Fact]
    public void Create_ShouldTrimText()
    {
        var branch = Branch.Create(
            " ADN ",
            " فرع عدن ",
            " Aden Branch ",
            " Aden ",
            OpeningDate);

        Assert.Equal("ADN", branch.Code);
        Assert.Equal("فرع عدن", branch.NameAr);
        Assert.Equal("Aden Branch", branch.NameEn);
        Assert.Equal("Aden", branch.City);
    }

    [Theory]
    [InlineData("")]
    [InlineData(" ")]
    [InlineData(null)]
    public void Create_WithInvalidCode_ShouldThrow(
        string? code)
    {
        var exception =
            Assert.Throws<BusinessRuleViolationException>(
                () => Branch.Create(
                    code!,
                    "فرع عدن",
                    "Aden Branch",
                    "Aden",
                    OpeningDate));

        Assert.Equal("Branch.InvalidCode", exception.Code);
    }

    [Fact]
    public void Create_WithLongCode_ShouldThrow()
    {
        var exception =
            Assert.Throws<BusinessRuleViolationException>(
                () => Branch.Create(
                    new string('A', 31),
                    "فرع عدن",
                    "Aden Branch",
                    "Aden",
                    OpeningDate));

        Assert.Equal("Branch.InvalidCode", exception.Code);
    }

    [Theory]
    [InlineData("", "Aden", "Aden", "Branch.InvalidArabicName")]
    [InlineData("عدن", "", "Aden", "Branch.InvalidEnglishName")]
    [InlineData("عدن", "Aden", "", "Branch.InvalidCity")]
    public void Create_WithInvalidBasicInfo_ShouldThrow(
        string nameAr,
        string nameEn,
        string city,
        string expectedCode)
    {
        var exception =
            Assert.Throws<BusinessRuleViolationException>(
                () => Branch.Create(
                    "ADN",
                    nameAr,
                    nameEn,
                    city,
                    OpeningDate));

        Assert.Equal(expectedCode, exception.Code);
    }

    [Fact]
    public void Create_WithDefaultOpeningDate_ShouldThrow()
    {
        var exception =
            Assert.Throws<BusinessRuleViolationException>(
                () => Branch.Create(
                    "ADN",
                    "عدن",
                    "Aden",
                    "Aden",
                    default));

        Assert.Equal(
            "Branch.InvalidOpeningDate",
            exception.Code);
    }

    [Fact]
    public void CreateMain_WithFutureOpeningDate_ShouldThrow()
    {
        var exception =
            Assert.Throws<BusinessRuleViolationException>(
                () => Branch.CreateMain(
                    "SAN",
                    "صنعاء",
                    "Sanaa",
                    "Sanaa",
                    Today.AddDays(1),
                    Today));

        Assert.Equal("Branch.Inactive", exception.Code);
    }

    [Fact]
    public void UpdateBasicInfo_ShouldUpdateValues()
    {
        var branch = CreateBranch();

        branch.UpdateBasicInfo(
            "الفرع الجديد",
            "New Branch",
            "New City");

        Assert.Equal("الفرع الجديد", branch.NameAr);
        Assert.Equal("New Branch", branch.NameEn);
        Assert.Equal("New City", branch.City);
        Assert.Equal("ADN", branch.Code);
    }

    [Fact]
    public void UpdateBasicInfo_WhenInvalid_ShouldKeepOriginalValues()
    {
        var branch = CreateBranch();

        Assert.Throws<BusinessRuleViolationException>(
            () => branch.UpdateBasicInfo(
                "اسم جديد",
                "New Name",
                ""));

        Assert.Equal("فرع عدن", branch.NameAr);
        Assert.Equal("Aden Branch", branch.NameEn);
        Assert.Equal("Aden", branch.City);
    }

    [Fact]
    public void UpdateContactInfo_ShouldUpdateValues()
    {
        var branch = CreateBranch();

        branch.UpdateContactInfo(
            " Aden Street ",
            " 123456 ",
            " branch@example.edu ");

        Assert.Equal("Aden Street", branch.Address);
        Assert.Equal("123456", branch.PhoneNumber);
        Assert.Equal("branch@example.edu", branch.Email);
    }

    [Fact]
    public void UpdateContactInfo_WithEmptyValues_ShouldStoreNull()
    {
        var branch = CreateBranch();

        branch.UpdateContactInfo(" ", "", null);

        Assert.Null(branch.Address);
        Assert.Null(branch.PhoneNumber);
        Assert.Null(branch.Email);
    }

    [Fact]
    public void UpdateContactInfo_WithLongEmail_ShouldKeepOriginalValues()
    {
        var branch = CreateBranch();

        branch.UpdateContactInfo(
            "Original",
            "123",
            "old@example.edu");

        Assert.Throws<BusinessRuleViolationException>(
            () => branch.UpdateContactInfo(
                "Changed",
                "456",
                new string('A', 255)));

        Assert.Equal("Original", branch.Address);
        Assert.Equal("123", branch.PhoneNumber);
        Assert.Equal("old@example.edu", branch.Email);
    }

    [Theory]
    [InlineData(-1, false)]
    [InlineData(0, true)]
    [InlineData(1, true)]
    [InlineData(100, true)]
    public void IsActiveOn_ShouldRespectOpeningDate(
        int days,
        bool expected)
    {
        var branch = CreateBranch();

        var result = branch.IsActiveOn(
            OpeningDate.AddDays(days));

        Assert.Equal(expected, result);
    }

    [Fact]
    public void ScheduleClosure_ShouldSetClosingDate()
    {
        var branch = CreateBranch();

        var closingDate = Today.AddMonths(1);

        branch.ScheduleClosure(closingDate, Today);

        Assert.Equal(closingDate, branch.EffectiveTo);
    }

    [Fact]
    public void ScheduleClosure_ForMainBranch_ShouldThrow()
    {
        var branch = CreateMainBranch();

        var exception =
            Assert.Throws<BusinessRuleViolationException>(
                () => branch.ScheduleClosure(
                    Today.AddDays(10),
                    Today));

        Assert.Equal(
            "Branch.MainBranchCannotClose",
            exception.Code);
    }

    [Fact]
    public void ScheduleClosure_WithPastDate_ShouldThrow()
    {
        var branch = CreateBranch();

        var exception =
            Assert.Throws<BusinessRuleViolationException>(
                () => branch.ScheduleClosure(
                    Today.AddDays(-1),
                    Today));

        Assert.Equal(
            "Branch.InvalidClosingDate",
            exception.Code);
    }

    [Fact]
    public void ScheduleClosure_OnOpeningDate_ShouldThrow()
    {
        var branch = CreateBranch();

        var exception =
            Assert.Throws<BusinessRuleViolationException>(
                () => branch.ScheduleClosure(
                    OpeningDate,
                    OpeningDate));

        Assert.Equal(
            "Branch.InvalidClosingDate",
            exception.Code);
    }

    [Fact]
    public void ScheduleClosure_Twice_ShouldThrow()
    {
        var branch = CreateBranch();

        branch.ScheduleClosure(Today.AddDays(10), Today);

        var exception =
            Assert.Throws<BusinessRuleViolationException>(
                () => branch.ScheduleClosure(
                    Today.AddDays(20),
                    Today));

        Assert.Equal(
            "Branch.ClosureAlreadyDefined",
            exception.Code);
    }

    [Fact]
    public void IsActiveOn_ShouldRespectClosingDate()
    {
        var branch = CreateBranch();

        var closingDate = Today.AddDays(10);

        branch.ScheduleClosure(closingDate, Today);

        Assert.True(
            branch.IsActiveOn(closingDate.AddDays(-1)));

        Assert.False(
            branch.IsActiveOn(closingDate));

        Assert.False(
            branch.IsActiveOn(closingDate.AddDays(1)));
    }

    [Fact]
    public void CancelScheduledClosure_ShouldClearClosingDate()
    {
        var branch = CreateBranch();

        branch.ScheduleClosure(Today.AddDays(10), Today);

        branch.CancelScheduledClosure(Today);

        Assert.Null(branch.EffectiveTo);
    }

    [Fact]
    public void CancelScheduledClosure_WithoutClosure_ShouldThrow()
    {
        var branch = CreateBranch();

        var exception =
            Assert.Throws<BusinessRuleViolationException>(
                () => branch.CancelScheduledClosure(Today));

        Assert.Equal(
            "Branch.NoScheduledClosure",
            exception.Code);
    }

    [Fact]
    public void CancelScheduledClosure_AfterClosure_ShouldThrow()
    {
        var branch = CreateBranch();

        branch.ScheduleClosure(Today, Today);

        var exception =
            Assert.Throws<BusinessRuleViolationException>(
                () => branch.CancelScheduledClosure(Today));

        Assert.Equal(
            "Branch.AlreadyClosed",
            exception.Code);
    }

    [Fact]
    public void MarkAsMain_ShouldSetMainStatus()
    {
        var branch = CreateBranch();

        branch.MarkAsMain(Today);

        Assert.True(branch.IsMain);
    }

    [Fact]
    public void MarkAsMain_WhenAlreadyMain_ShouldThrow()
    {
        var branch = CreateMainBranch();

        var exception =
            Assert.Throws<BusinessRuleViolationException>(
                () => branch.MarkAsMain(Today));

        Assert.Equal("Branch.AlreadyMain", exception.Code);
    }

    [Fact]
    public void MarkAsMain_WhenInactive_ShouldThrow()
    {
        var branch = CreateBranch();

        var exception =
            Assert.Throws<BusinessRuleViolationException>(
                () => branch.MarkAsMain(
                    OpeningDate.AddDays(-1)));

        Assert.Equal("Branch.Inactive", exception.Code);
    }

    [Fact]
    public void MarkAsMain_WithScheduledClosure_ShouldThrow()
    {
        var branch = CreateBranch();

        branch.ScheduleClosure(Today.AddDays(30), Today);

        var exception =
            Assert.Throws<BusinessRuleViolationException>(
                () => branch.MarkAsMain(Today));

        Assert.Equal(
            "Branch.HasScheduledClosure",
            exception.Code);
    }

    [Fact]
    public void RemoveMainStatus_ShouldRemoveMainStatus()
    {
        var branch = CreateMainBranch();

        branch.RemoveMainStatus();

        Assert.False(branch.IsMain);
    }

    [Fact]
    public void RemoveMainStatus_WhenNotMain_ShouldThrow()
    {
        var branch = CreateBranch();

        var exception =
            Assert.Throws<BusinessRuleViolationException>(
                branch.RemoveMainStatus);

        Assert.Equal("Branch.NotMain", exception.Code);
    }
}
