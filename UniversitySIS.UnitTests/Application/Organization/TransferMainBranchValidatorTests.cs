using UniversitySIS.Application.Organization.DTOs.Branches;
using UniversitySIS.Application.Organization.Validators;
using Xunit;

namespace UniversitySIS.UnitTests.Application.Organization;

public sealed class TransferMainBranchValidatorTests
{
    private const string First = "AAAAAAAAAAE=";
    private const string Second = "AAAAAAAAAAI=";

    [Fact]
    public void ValidRequest_Succeeds()
    {
        var request = new TransferMainBranchDto(1, 2, First, Second);
        Assert.True(TransferMainBranchValidator.Validate(request).IsSuccess);
    }

    [Theory]
    [InlineData(0, 2, First, Second, "currentBranchId")]
    [InlineData(1, -1, First, Second, "targetBranchId")]
    [InlineData(1, 1, First, Second, "targetBranchId")]
    [InlineData(1, 2, "", Second, "currentRowVersion")]
    [InlineData(1, 2, First, "AAAAAAAAAAAA", "targetRowVersion")]
    [InlineData(1, 2, First, "AAAAAAAAAA==", "targetRowVersion")]
    public void InvalidRequest_IdentifiesField(long current, long target, string first, string second, string field)
    {
        var request = new TransferMainBranchDto(current, target, first, second);
        var result = TransferMainBranchValidator.Validate(request);
        Assert.True(result.IsFailure);
        Assert.Equal(field, Assert.Single(result.Error.Fields).Field);
    }
}
