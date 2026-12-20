using System.Security.Claims;
using UniversitySIS.Application.Interfaces.Services;

namespace UniversitySIS.API.Services
{
    public sealed class CurrentUser : ICurrentUser
    {
        private readonly IHttpContextAccessor _httpContextAccessor;

        public CurrentUser(IHttpContextAccessor httpContextAccessor)
        {
            _httpContextAccessor = httpContextAccessor;
        }

        private ClaimsIdentity? Identity =>
            _httpContextAccessor.HttpContext?.User.Identity as ClaimsIdentity;

        public string? UserId =>
            Identity is { IsAuthenticated: true } identity
                ? identity.FindFirst(ClaimTypes.NameIdentifier)?.Value
                    ?? identity.FindFirst("sub")?.Value
                : null;

        public bool IsAuthenticated => Identity?.IsAuthenticated ?? false;
    }
}
