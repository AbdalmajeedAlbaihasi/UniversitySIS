using UniversitySIS.Application.Common.Results;
using UniversitySIS.Application.Organization.DTOs.UniversitySettings;

namespace UniversitySIS.Application.Organization.Interfaces.Services;

public interface IUniversitySettingsService
{
    Task<Result<UniversitySettingsDto>> GetAsync(CancellationToken cancellationToken = default);

    Task<Result> UpdateAsync(UpdateUniversitySettingsDto request, CancellationToken cancellationToken = default);
}
