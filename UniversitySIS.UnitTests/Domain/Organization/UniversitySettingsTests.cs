using UniversitySIS.Domain.Exceptions;
using UniversitySIS.Domain.Organization.Entities;
using Xunit;

namespace UniversitySIS.UnitTests.Domain.Organization;

public sealed class UniversitySettingsTests
{
    [Fact]
    public void CreateDefault_ShouldCreateExpectedSettings()
    {
        var settings = UniversitySettings.CreateDefault();

        Assert.Equal(1L, settings.Id);
        Assert.Equal("ar", settings.DefaultLanguage);
        Assert.Equal("Asia/Aden", settings.TimeZoneId);
    }

    [Theory]
    [InlineData("ar", "ar")]
    [InlineData("en", "en")]
    [InlineData("EN", "en")]
    [InlineData(" AR ", "ar")]
    public void ChangeDefaultLanguage_ShouldNormalizeLanguage(
        string language,
        string expected)
    {
        var settings = UniversitySettings.CreateDefault();

        settings.ChangeDefaultLanguage(language);

        Assert.Equal(expected, settings.DefaultLanguage);
    }

    [Theory]
    [InlineData("")]
    [InlineData(" ")]
    [InlineData("fr")]
    [InlineData("tr")]
    [InlineData(null)]
    public void ChangeDefaultLanguage_WithInvalidValue_ShouldThrow(
        string? language)
    {
        var settings = UniversitySettings.CreateDefault();

        Assert.Throws<BusinessRuleViolationException>(
            () => settings.ChangeDefaultLanguage(language!));

        Assert.Equal("ar", settings.DefaultLanguage);
    }

    [Fact]
    public void ChangeTimeZone_ShouldUpdateTimeZone()
    {
        var settings = UniversitySettings.CreateDefault();

        settings.ChangeTimeZone(" Europe/Istanbul ");

        Assert.Equal("Europe/Istanbul", settings.TimeZoneId);
    }

    [Theory]
    [InlineData("")]
    [InlineData(" ")]
    [InlineData(null)]
    public void ChangeTimeZone_WithEmptyValue_ShouldThrow(
        string? timeZoneId)
    {
        var settings = UniversitySettings.CreateDefault();

        Assert.Throws<BusinessRuleViolationException>(
            () => settings.ChangeTimeZone(timeZoneId!));
    }

    [Fact]
    public void ChangeTimeZone_WithLongValue_ShouldThrow()
    {
        var settings = UniversitySettings.CreateDefault();

        Assert.Throws<BusinessRuleViolationException>(
            () => settings.ChangeTimeZone(new string('A', 101)));
    }
}
