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

        private ClaimsPrincipal? User => _httpContextAccessor.HttpContext?.User;

        public string? UserId =>
            IsAuthenticated
                ? User?.FindFirst(ClaimTypes.NameIdentifier)?.Value
                    ?? User?.FindFirst("sub")?.Value
                : null;

        public bool IsAuthenticated => User?.Identity?.IsAuthenticated ?? false;
    }
}