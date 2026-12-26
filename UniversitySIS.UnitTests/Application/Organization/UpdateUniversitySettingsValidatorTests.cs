using UniversitySIS.Application.Common.Results;
using UniversitySIS.Application.Organization.DTOs.UniversitySettings;
using UniversitySIS.Application.Organization.Validators;
using Xunit;

namespace UniversitySIS.UnitTests.Application.Organization;

public sealed class UpdateUniversitySettingsValidatorTests
{
    private static UpdateUniversitySettingsDto CreateValidRequest()
    {
        return new UpdateUniversitySettingsDto
        {
            DefaultLanguage = "ar",
            TimeZoneId = "Asia/Aden",
            RowVersion = "AAAAAAAAAAE="
        };
    }

    [Theory]
    [InlineData("ar")]
    [InlineData("en")]
    [InlineData("AR")]
    [InlineData("EN")]
    [InlineData(" ar ")]
    public void Validate_SupportedLanguage_ShouldSucceed(string language)
    {
        var request = CreateValidRequest() with { DefaultLanguage = language };

        var result = UpdateUniversitySettingsValidator.Validate(request);

        Assert.True(result.IsSuccess);
        Assert.Equal(8, result.Value.Length);
    }

    [Theory]
    [InlineData("")]
    [InlineData("   ")]
    [InlineData("fr")]
    [InlineData("de")]
    [InlineData("123")]
    public void Validate_InvalidLanguage_ShouldFail(string language)
    {
        var request = CreateValidRequest() with { DefaultLanguage = language };

        var result = UpdateUniversitySettingsValidator.Validate(request);

        Assert.True(result.IsFailure);
        Assert.Equal(ErrorType.Validation, result.Error.Type);
        Assert.Contains(result.Error.Fields, x => x.Field == "defaultLanguage");
    }

    [Theory]
    [InlineData("Asia/Aden")]
    [InlineData("Europe/Istanbul")]
    [InlineData("Asia/Riyadh")]
    public void Validate_ValidTimeZone_ShouldSucceed(string timeZone)
    {
        var request = CreateValidRequest() with { TimeZoneId = timeZone };

        var result = UpdateUniversitySettingsValidator.Validate(request);

        Assert.True(result.IsSuccess);
    }

    [Theory]
    [InlineData("")]
    [InlineData("  ")]
    [InlineData("Invalid/Zone")]
    [InlineData("Asia/UnknownCity")]
    [InlineData("12345")]
    public void Validate_InvalidTimeZone_ShouldFail(string timeZone)
    {
        var request = CreateValidRequest() with { TimeZoneId = timeZone };

        var result = UpdateUniversitySettingsValidator.Validate(request);

        Assert.True(result.IsFailure);
        Assert.Contains(result.Error.Fields, x => x.Field == "timeZoneId");
    }

    [Fact]
    public void Validate_TimeZoneExceedingMaximumLength_ShouldFail()
    {
        var request = CreateValidRequest() with { TimeZoneId = new string('A', 101) };

        var result = UpdateUniversitySettingsValidator.Validate(request);

        Assert.True(result.IsFailure);
        Assert.Contains(result.Error.Fields, x => x.Code == "Validation.MaxLength");
    }

    [Theory]
    [InlineData("")]
    [InlineData("invalid")]
    [InlineData("AQID")]
    public void Validate_InvalidVersion_ShouldFail(string version)
    {
        var request = CreateValidRequest() with { RowVersion = version };

        var result = UpdateUniversitySettingsValidator.Validate(request);

        Assert.True(result.IsFailure);
        Assert.Contains(result.Error.Fields, x => x.Field == "rowVersion");
    }

    [Fact]
    public void Validate_MultipleInvalidFields_ShouldReturnAllErrors()
    {
        var request = CreateValidRequest() with
        {
            DefaultLanguage = "invalid",
            TimeZoneId = "invalid",
            RowVersion = "invalid"
        };

        var result = UpdateUniversitySettingsValidator.Validate(request);

        Assert.True(result.IsFailure);
        Assert.Equal(3, result.Error.Fields.Count);
        Assert.Equal("Validation.Failed", result.Error.Code);
    }

    [Fact]
    public void Validate_NullRequest_ShouldThrow()
    {
        Assert.Throws<ArgumentNullException>(() => UpdateUniversitySettingsValidator.Validate(null!));
    }
}
