using UniversitySIS.API.Services;
using UniversitySIS.Application.Interfaces.Services;
using Xunit;

namespace UniversitySIS.IntegrationTests.Api;

public sealed class CurrentUserAuditActorTests
{
    private sealed class TestUser : ICurrentUser
    {
        public string? UserId { get; init; }

        public bool IsAuthenticated { get; init; }
    }

    [Fact]
    public void AuthenticatedUser_ShouldReturnActorId()
    {
        var user = new TestUser
        {
            IsAuthenticated = true,
            UserId = "105"
        };

        var actor = new CurrentUserAuditActor(user);

        Assert.Equal("105", actor.GetRequiredActorId());
    }

    [Theory]
    [InlineData(null)]
    [InlineData("105")]
    public void UnauthenticatedUser_ShouldThrow(
        string? userId)
    {
        var user = new TestUser
        {
            IsAuthenticated = false,
            UserId = userId
        };

        var actor = new CurrentUserAuditActor(user);

        Assert.Throws<InvalidOperationException>(
            () => actor.GetRequiredActorId());
    }

    [Theory]
    [InlineData(null)]
    [InlineData("")]
    [InlineData(" ")]
    [InlineData(" 105")]
    [InlineData("105 ")]
    [InlineData("system:bootstrap")]
    [InlineData("SYSTEM:worker")]
    public void InvalidIdentifier_ShouldThrow(
        string? userId)
    {
        var user = new TestUser
        {
            IsAuthenticated = true,
            UserId = userId
        };

        var actor = new CurrentUserAuditActor(user);

        Assert.Throws<InvalidOperationException>(
            () => actor.GetRequiredActorId());
    }

    [Fact]
    public void IdentifierExceedingMaximumLength_ShouldThrow()
    {
        var user = new TestUser
        {
            IsAuthenticated = true,
            UserId = new string('A', 451)
        };

        var actor = new CurrentUserAuditActor(user);

        Assert.Throws<InvalidOperationException>(
            () => actor.GetRequiredActorId());
    }

    [Fact]
    public void IdentifierAtMaximumLength_ShouldBeAccepted()
    {
        var id = new string('A', 450);

        var user = new TestUser
        {
            IsAuthenticated = true,
            UserId = id
        };

        var actor = new CurrentUserAuditActor(user);

        Assert.Equal(id, actor.GetRequiredActorId());
    }
}
