using Microsoft.AspNetCore.Http;
using System.Security.Claims;
using UniversitySIS.API.Services;
using Xunit;

namespace UniversitySIS.IntegrationTests.Api;

public sealed class CurrentUserTests
{
    [Fact]
    public void WithoutHttpContext_ShouldReturnUnauthenticated()
    {
        var accessor = new HttpContextAccessor();

        var currentUser = new CurrentUser(accessor);

        Assert.False(currentUser.IsAuthenticated);
        Assert.Null(currentUser.UserId);
    }

    [Fact]
    public void WithoutAuthenticatedIdentity_ShouldReturnNullUserId()
    {
        var context = new DefaultHttpContext();

        var accessor = new HttpContextAccessor
        {
            HttpContext = context
        };

        var currentUser = new CurrentUser(accessor);

        Assert.False(currentUser.IsAuthenticated);
        Assert.Null(currentUser.UserId);
    }

    [Fact]
    public void WithNameIdentifier_ShouldReturnUserId()
    {
        var currentUser = CreateCurrentUser(
            new Claim(ClaimTypes.NameIdentifier, "1001"));

        Assert.True(currentUser.IsAuthenticated);
        Assert.Equal("1001", currentUser.UserId);
    }

    [Fact]
    public void WithSubClaim_ShouldReturnUserId()
    {
        var currentUser = CreateCurrentUser(
            new Claim("sub", "1002"));

        Assert.True(currentUser.IsAuthenticated);
        Assert.Equal("1002", currentUser.UserId);
    }

    [Fact]
    public void WithBothClaims_ShouldPreferNameIdentifier()
    {
        var currentUser = CreateCurrentUser(
            new Claim(ClaimTypes.NameIdentifier, "1001"),
            new Claim("sub", "1002"));

        Assert.True(currentUser.IsAuthenticated);
        Assert.Equal("1001", currentUser.UserId);
    }

    [Fact]
    public void AuthenticatedWithoutIdentifier_ShouldReturnNullUserId()
    {
        var currentUser = CreateCurrentUser(
            new Claim(ClaimTypes.Name, "Test User"));

        Assert.True(currentUser.IsAuthenticated);
        Assert.Null(currentUser.UserId);
    }

    [Fact]
    public void UnauthenticatedWithIdentifier_ShouldReturnNullUserId()
    {
        var identity = new ClaimsIdentity(
            new[]
            {
                new Claim(ClaimTypes.NameIdentifier, "1001")
            });

        var context = new DefaultHttpContext
        {
            User = new ClaimsPrincipal(identity)
        };

        var accessor = new HttpContextAccessor
        {
            HttpContext = context
        };

        var currentUser = new CurrentUser(accessor);

        Assert.False(currentUser.IsAuthenticated);
        Assert.Null(currentUser.UserId);
    }

    private static CurrentUser CreateCurrentUser(
        params Claim[] claims)
    {
        var identity = new ClaimsIdentity(
            claims,
            "TestAuthentication");

        var context = new DefaultHttpContext
        {
            User = new ClaimsPrincipal(identity)
        };

        var accessor = new HttpContextAccessor
        {
            HttpContext = context
        };

        return new CurrentUser(accessor);
    }
}