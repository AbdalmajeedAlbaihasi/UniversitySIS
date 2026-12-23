using UniversitySIS.Application.Common.Results;
using UniversitySIS.Application.Organization.DTOs.Universities;
using UniversitySIS.Application.Organization.Validators;
using Xunit;

namespace UniversitySIS.UnitTests.Application.Organization;

public sealed class UpdateUniversityValidatorTests
{
    private static UpdateUniversityDto CreateValidRequest()
    {
        return new UpdateUniversityDto
        {
            NameAr = "جامعة المستقبل",
            NameEn = "Future University",
            Email = "info@example.edu",
            PhoneNumber = "777123456",
            Website = "https://example.edu",
            Address = "صنعاء",
            RowVersion = "AAAAAAAAAAE="
        };
    }

    [Fact]
    public void Validate_ValidRequest_ShouldSucceed()
    {
        var result = UpdateUniversityValidator.Validate(CreateValidRequest());

        Assert.True(result.IsSuccess);
        Assert.Equal(8, result.Value.Length);
        Assert.Equal("AAAAAAAAAAE=", Convert.ToBase64String(result.Value));
    }

    [Theory]
    [InlineData("")]
    [InlineData("   ")]
    public void Validate_EmptyArabicName_ShouldFail(string name)
    {
        var request = CreateValidRequest() with { NameAr = name };
        var result = UpdateUniversityValidator.Validate(request);

        Assert.True(result.IsFailure);
        Assert.Contains(result.Error.Fields, x => x.Field == "nameAr");
    }

    [Fact]
    public void Validate_EmptyEnglishName_ShouldFail()
    {
        var request = CreateValidRequest() with { NameEn = "" };
        var result = UpdateUniversityValidator.Validate(request);

        Assert.True(result.IsFailure);
        Assert.Contains(result.Error.Fields, x => x.Field == "nameEn");
    }

    [Fact]
    public void Validate_NameExceedingMaximumLength_ShouldFail()
    {
        var request = CreateValidRequest() with { NameAr = new string('A', 201) };
        var result = UpdateUniversityValidator.Validate(request);

        Assert.True(result.IsFailure);
        Assert.Contains(result.Error.Fields, x => x.Code == "Validation.MaxLength");
    }

    [Theory]
    [InlineData("invalid-email")]
    [InlineData("@example.com")]
    [InlineData("test@")]
    [InlineData("Ahmed <info@example.edu>")]
    public void Validate_InvalidEmail_ShouldFail(string email)
    {
        var request = CreateValidRequest() with { Email = email };
        var result = UpdateUniversityValidator.Validate(request);

        Assert.True(result.IsFailure);
        Assert.Contains(result.Error.Fields, x => x.Field == "email");
    }

    [Theory]
    [InlineData("invalid-url")]
    [InlineData("ftp://example.com")]
    [InlineData("javascript:alert(1)")]
    [InlineData("https://user:password@example.com")]
    public void Validate_InvalidWebsite_ShouldFail(string website)
    {
        var request = CreateValidRequest() with { Website = website };
        var result = UpdateUniversityValidator.Validate(request);

        Assert.True(result.IsFailure);
        Assert.Contains(result.Error.Fields, x => x.Field == "website");
    }

    [Theory]
    [InlineData("")]
    [InlineData("   ")]
    [InlineData("invalid")]
    [InlineData("AQID")]
    [InlineData("AAAAAAAAAAAA")]
    public void Validate_InvalidRowVersion_ShouldFail(string rowVersion)
    {
        var request = CreateValidRequest() with { RowVersion = rowVersion };
        var result = UpdateUniversityValidator.Validate(request);

        Assert.True(result.IsFailure);
        Assert.Contains(result.Error.Fields, x => x.Field == "rowVersion");
    }

    [Fact]
    public void Validate_NullOptionalFields_ShouldSucceed()
    {
        var request = CreateValidRequest() with
        {
            Email = null,
            Website = null,
            Address = null,
            PhoneNumber = null
        };

        var result = UpdateUniversityValidator.Validate(request);

        Assert.True(result.IsSuccess);
    }

    [Fact]
    public void Validate_OptionalFieldsExceedingMaximumLengths_ShouldReturnAllErrors()
    {
        var request = CreateValidRequest() with
        {
            Email = new string('a', 255),
            PhoneNumber = new string('1', 31),
            Website = new string('a', 501),
            Address = new string('a', 501)
        };

        var result = UpdateUniversityValidator.Validate(request);

        Assert.True(result.IsFailure);
        Assert.Equal(4, result.Error.Fields.Count);
    }

    [Fact]
    public void Validate_MultipleInvalidFields_ShouldReturnAllErrors()
    {
        var request = CreateValidRequest() with
        {
            NameAr = "",
            NameEn = "",
            Email = "invalid",
            Website = "invalid",
            RowVersion = ""
        };

        var result = UpdateUniversityValidator.Validate(request);

        Assert.True(result.IsFailure);
        Assert.Equal(ErrorType.Validation, result.Error.Type);
        Assert.Equal("Validation.Failed", result.Error.Code);
        Assert.Equal(5, result.Error.Fields.Count);
    }

    [Fact]
    public void Validate_NullRequest_ShouldThrow()
    {
        Assert.Throws<ArgumentNullException>(() => UpdateUniversityValidator.Validate(null!));
    }
}
