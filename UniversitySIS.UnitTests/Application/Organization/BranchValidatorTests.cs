using UniversitySIS.Application.Common.Results;
using UniversitySIS.Application.Organization.DTOs.Branches;
using UniversitySIS.Application.Organization.Validators;
using Xunit;

namespace UniversitySIS.UnitTests.Application.Organization;

public sealed class BranchValidatorTests
{
    private static CreateBranchDto CreateValidRequest()
    {
        return new CreateBranchDto
        {
            Code = "ADN",
            NameAr = "فرع عدن",
            NameEn = "Aden Branch",
            City = "عدن",
            Address = "عدن",
            PhoneNumber = "777123456",
            Email = "aden@example.edu",
            EffectiveFrom = new DateOnly(2025, 1, 1)
        };
    }

    private static UpdateBranchDto CreateValidUpdate()
    {
        return new UpdateBranchDto
        {
            NameAr = "فرع عدن",
            NameEn = "Aden Branch",
            City = "عدن",
            Address = "عدن",
            PhoneNumber = "777123456",
            Email = "aden@example.edu",
            RowVersion = "AAAAAAAAAAE="
        };
    }

    [Fact]
    public void Create_ValidRequest_ShouldSucceed()
    {
        var result = CreateBranchValidator.Validate(CreateValidRequest());

        Assert.True(result.IsSuccess);
    }

    [Theory]
    [InlineData("")]
    [InlineData("   ")]
    public void Create_InvalidCode_ShouldFail(string code)
    {
        var request = CreateValidRequest() with { Code = code };

        var result = CreateBranchValidator.Validate(request);

        Assert.True(result.IsFailure);
        Assert.Contains(result.Error.Fields, x => x.Field == "code");
    }

    [Fact]
    public void Create_LongCode_ShouldFail()
    {
        var request = CreateValidRequest() with { Code = new string('A', 31) };

        var result = CreateBranchValidator.Validate(request);

        Assert.True(result.IsFailure);
        Assert.Contains(result.Error.Fields, x => x.Field == "code");
    }

    [Fact]
    public void Create_MissingOpeningDate_ShouldFail()
    {
        var request = CreateValidRequest() with { EffectiveFrom = default };

        var result = CreateBranchValidator.Validate(request);

        Assert.True(result.IsFailure);
        Assert.Contains(result.Error.Fields, x => x.Field == "effectiveFrom");
    }

    [Fact]
    public void Create_MissingRequiredFields_ShouldReturnAllErrors()
    {
        var request = CreateValidRequest() with
        {
            Code = "",
            NameAr = "",
            NameEn = "",
            City = "",
            EffectiveFrom = default
        };

        var result = CreateBranchValidator.Validate(request);

        Assert.True(result.IsFailure);
        Assert.Equal(ErrorType.Validation, result.Error.Type);
        Assert.Equal(5, result.Error.Fields.Count);
    }

    [Fact]
    public void Create_OptionalFieldsMissing_ShouldSucceed()
    {
        var request = CreateValidRequest() with
        {
            Address = null,
            Email = null,
            PhoneNumber = null
        };

        var result = CreateBranchValidator.Validate(request);

        Assert.True(result.IsSuccess);
    }

    [Theory]
    [InlineData("invalid")]
    [InlineData("invalid@")]
    [InlineData("@example.com")]
    [InlineData("Ahmed <info@example.edu>")]
    public void Create_InvalidEmail_ShouldFail(string email)
    {
        var request = CreateValidRequest() with { Email = email };

        var result = CreateBranchValidator.Validate(request);

        Assert.True(result.IsFailure);
        Assert.Contains(result.Error.Fields, x => x.Field == "email");
    }

    [Fact]
    public void Create_ExceedingMaximumLengths_ShouldFail()
    {
        var request = CreateValidRequest() with
        {
            NameAr = new string('A', 201),
            NameEn = new string('A', 201),
            City = new string('A', 101),
            Address = new string('A', 501),
            PhoneNumber = new string('1', 31),
            Email = new string('A', 255)
        };

        var result = CreateBranchValidator.Validate(request);

        Assert.True(result.IsFailure);
        Assert.Equal(6, result.Error.Fields.Count);
    }

    [Fact]
    public void Update_ValidRequest_ShouldSucceed()
    {
        var result = UpdateBranchValidator.Validate(CreateValidUpdate());

        Assert.True(result.IsSuccess);
        Assert.Equal(8, result.Value.Length);
    }

    [Theory]
    [InlineData("")]
    [InlineData("invalid")]
    [InlineData("AQID")]
    [InlineData("AAAAAAAAAAAA")]
    public void Update_InvalidRowVersion_ShouldFail(string rowVersion)
    {
        var request = CreateValidUpdate() with { RowVersion = rowVersion };

        var result = UpdateBranchValidator.Validate(request);

        Assert.True(result.IsFailure);
        Assert.Contains(result.Error.Fields, x => x.Field == "rowVersion");
    }

    [Fact]
    public void Update_MultipleInvalidFields_ShouldReturnAllErrors()
    {
        var request = CreateValidUpdate() with
        {
            NameAr = "",
            NameEn = "",
            City = "",
            Email = "invalid",
            RowVersion = ""
        };

        var result = UpdateBranchValidator.Validate(request);

        Assert.True(result.IsFailure);
        Assert.Equal(5, result.Error.Fields.Count);
    }

    [Fact]
    public void Create_NullRequest_ShouldThrow()
    {
        Assert.Throws<ArgumentNullException>(() => CreateBranchValidator.Validate(null!));
    }

    [Fact]
    public void Update_NullRequest_ShouldThrow()
    {
        Assert.Throws<ArgumentNullException>(() => UpdateBranchValidator.Validate(null!));
    }
}
