using UniversitySIS.Application.Interfaces.Services;

namespace UniversitySIS.Infrastructure.Persistence.Initializations;

internal sealed class BootstrapAuditActor : IAuditActor
{
    public const string ActorId = "system:bootstrap";

    public string GetRequiredActorId()
    {
        return ActorId;
    }
}
