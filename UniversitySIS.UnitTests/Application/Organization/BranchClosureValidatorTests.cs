using UniversitySIS.Application.Organization.Validators;
using Xunit;

namespace UniversitySIS.UnitTests.Application.Organization;

public sealed class BranchClosureValidatorTests
{
    [Theory]
    [InlineData(null)]
    [InlineData("")]
    [InlineData("not-base64!!")]
    [InlineData("AAAAAAAAAA==")]
    [InlineData("AAAAAAAAAAAA")]
    public void InvalidVersion_IsRejected(string? version)
    {
        var result = BranchClosureValidator.Validate(version, null);
        Assert.True(result.IsFailure);
        Assert.Equal("rowVersion", Assert.Single(result.Error.Fields).Field);
    }

    [Fact]
    public void MissingClosingDate_IsRejectedForSchedule()
    {
        var result = BranchClosureValidator.Validate("AAAAAAAAAAE=", default(DateOnly));
        Assert.True(result.IsFailure);
        Assert.Equal("effectiveTo", Assert.Single(result.Error.Fields).Field);
    }

    [Fact]
    public void Cancellation_AcceptsEightByteVersion()
    {
        var version = new byte[] { 0, 1, 2, 3, 4, 5, 6, 7 };
        var result = BranchClosureValidator.Validate(Convert.ToBase64String(version), null);
        Assert.Equal(version, result.Value);
    }
}
