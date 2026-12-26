using UniversitySIS.Domain.Organization.Entities;

namespace UniversitySIS.Application.Organization.Interfaces.Repositories;

public interface IUniversitySettingsRepository
{
    Task<UniversitySettings?> GetAsync(CancellationToken cancellationToken = default);

    void SetOriginalRowVersion(UniversitySettings settings, byte[] rowVersion);
}
