using UniversitySIS.Domain.Exceptions;
using UniversitySIS.Domain.Organization.Entities;
using Xunit;

namespace UniversitySIS.UnitTests.Domain.Organization;

public sealed class UniversityTests
{
    private static University CreateUniversity()
    {
        return University.Create(
            "FU",
            "جامعة المستقبل",
            "Future University");
    }

    [Fact]
    public void Create_WithValidData_ShouldCreateActiveUniversity()
    {
        var university = CreateUniversity();

        Assert.Equal(1L, university.Id);
        Assert.Equal("FU", university.Code);
        Assert.Equal("جامعة المستقبل", university.NameAr);
        Assert.Equal("Future University", university.NameEn);
        Assert.True(university.IsActive);
    }

    [Fact]
    public void Create_ShouldTrimValues()
    {
        var university = University.Create(
            " FU ",
            " جامعة المستقبل ",
            " Future University ");

        Assert.Equal("FU", university.Code);
        Assert.Equal("جامعة المستقبل", university.NameAr);
        Assert.Equal("Future University", university.NameEn);
    }

    [Theory]
    [InlineData("")]
    [InlineData(" ")]
    [InlineData(null)]
    public void Create_WithInvalidCode_ShouldThrow(string? code)
    {
        var exception =
            Assert.Throws<BusinessRuleViolationException>(
                () => University.Create(
                    code!,
                    "جامعة المستقبل",
                    "Future University"));

        Assert.Equal("University.InvalidCode", exception.Code);
    }

    [Fact]
    public void Create_WithLongCode_ShouldThrow()
    {
        var code = new string('A', 31);

        Assert.Throws<BusinessRuleViolationException>(
            () => University.Create(code, "جامعة", "University"));
    }

    [Theory]
    [InlineData("", "University")]
    [InlineData("جامعة", "")]
    [InlineData(" ", "University")]
    [InlineData("جامعة", " ")]
    public void Create_WithInvalidNames_ShouldThrow(
        string nameAr,
        string nameEn)
    {
        Assert.Throws<BusinessRuleViolationException>(
            () => University.Create("FU", nameAr, nameEn));
    }

    [Fact]
    public void UpdateBasicInfo_ShouldUpdateNames()
    {
        var university = CreateUniversity();

        university.UpdateBasicInfo(
            "جامعة جديدة",
            "New University");

        Assert.Equal("جامعة جديدة", university.NameAr);
        Assert.Equal("New University", university.NameEn);
        Assert.Equal("FU", university.Code);
    }

    [Fact]
    public void UpdateBasicInfo_WhenValidationFails_ShouldKeepOriginalNames()
    {
        var university = CreateUniversity();

        Assert.Throws<BusinessRuleViolationException>(
            () => university.UpdateBasicInfo(
                "جامعة جديدة",
                ""));

        Assert.Equal("جامعة المستقبل", university.NameAr);
        Assert.Equal("Future University", university.NameEn);
    }

    [Fact]
    public void UpdateContactInfo_ShouldUpdateValues()
    {
        var university = CreateUniversity();

        university.UpdateContactInfo(
            "info@example.edu",
            "123456",
            "https://example.edu",
            "Sanaa");

        Assert.Equal("info@example.edu", university.Email);
        Assert.Equal("123456", university.PhoneNumber);
        Assert.Equal("https://example.edu", university.Website);
        Assert.Equal("Sanaa", university.Address);
    }

    [Fact]
    public void UpdateContactInfo_WithEmptyValues_ShouldStoreNull()
    {
        var university = CreateUniversity();

        university.UpdateContactInfo("", " ", null, "");

        Assert.Null(university.Email);
        Assert.Null(university.PhoneNumber);
        Assert.Null(university.Website);
        Assert.Null(university.Address);
    }

    [Fact]
    public void UpdateContactInfo_WithLongEmail_ShouldThrow()
    {
        var university = CreateUniversity();

        Assert.Throws<BusinessRuleViolationException>(
            () => university.UpdateContactInfo(
                new string('A', 255),
                null,
                null,
                null));
    }

    [Fact]
    public void ChangeLogo_ShouldSetLogoPath()
    {
        var university = CreateUniversity();

        university.ChangeLogo("logos/university.png");

        Assert.Equal("logos/university.png", university.LogoPath);
    }

    [Fact]
    public void RemoveLogo_ShouldClearLogoPath()
    {
        var university = CreateUniversity();

        university.ChangeLogo("logos/university.png");
        university.RemoveLogo();

        Assert.Null(university.LogoPath);
    }

    [Fact]
    public void Deactivate_ShouldDeactivateUniversity()
    {
        var university = CreateUniversity();

        university.Deactivate();

        Assert.False(university.IsActive);
    }

    [Fact]
    public void Activate_ShouldReactivateUniversity()
    {
        var university = CreateUniversity();

        university.Deactivate();
        university.Activate();

        Assert.True(university.IsActive);
    }

    [Fact]
    public void Activate_WhenAlreadyActive_ShouldThrow()
    {
        var university = CreateUniversity();

        var exception =
            Assert.Throws<BusinessRuleViolationException>(
                university.Activate);

        Assert.Equal("University.AlreadyActive", exception.Code);
    }

    [Fact]
    public void Deactivate_WhenAlreadyInactive_ShouldThrow()
    {
        var university = CreateUniversity();

        university.Deactivate();

        var exception =
            Assert.Throws<BusinessRuleViolationException>(
                university.Deactivate);

        Assert.Equal("University.AlreadyInactive", exception.Code);
    }
}
