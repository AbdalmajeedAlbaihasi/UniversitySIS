using UniversitySIS.Application.Interfaces.Services;

namespace UniversitySIS.API.Services;

public sealed class CurrentUserAuditActor(ICurrentUser currentUser) : IAuditActor
{
    public string GetRequiredActorId()
    {
        if (!currentUser.IsAuthenticated)
        {
            throw new InvalidOperationException("An authenticated audit actor is required.");
        }

        var userId = currentUser.UserId;

        if (string.IsNullOrWhiteSpace(userId))
        {
            throw new InvalidOperationException("The authenticated user has no valid identifier.");
        }

        if (userId.Length > 450 || userId != userId.Trim() || userId.StartsWith("system:",StringComparison.OrdinalIgnoreCase))
        {
            throw new InvalidOperationException("The audit actor identifier is invalid.");
        }

        return userId;
    }
}
