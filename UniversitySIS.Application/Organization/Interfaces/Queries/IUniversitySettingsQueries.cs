using UniversitySIS.Application.Organization.DTOs.UniversitySettings;

namespace UniversitySIS.Application.Organization.Interfaces.Queries;

public interface IUniversitySettingsQueries
{
    Task<UniversitySettingsDto?> GetAsync(CancellationToken cancellationToken = default);
}
