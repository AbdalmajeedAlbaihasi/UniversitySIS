using UniversitySIS.Domain.Exceptions;
using Xunit;

namespace UniversitySIS.UnitTests.Domain.Exceptions;

public sealed class DomainExceptionTests
{
    [Fact]
    public void Constructor_ShouldKeepCodeAndMessage()
    {
        DomainException error = new BusinessRuleViolationException("Rule.Invalid", "Invalid rule.");
        Assert.Equal("Rule.Invalid", error.Code);
        Assert.Equal("Invalid rule.", error.Message);
    }

    [Theory]
    [InlineData("", "message")]
    [InlineData(" ", "message")]
    [InlineData("code", "")]
    [InlineData("code", " ")]
    public void Constructor_BlankInput_ShouldThrow(string code, string message)
    {
        Assert.Throws<ArgumentException>(() => new BusinessRuleViolationException(code, message));
    }
}
