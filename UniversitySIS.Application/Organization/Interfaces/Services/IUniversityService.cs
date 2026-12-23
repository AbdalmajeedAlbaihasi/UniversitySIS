using UniversitySIS.Application.Common.Results;
using UniversitySIS.Application.Organization.DTOs.Universities;

namespace UniversitySIS.Application.Organization.Interfaces.Services;

public interface IUniversityService
{
    Task<Result<UniversityDto>> GetAsync(CancellationToken cancellationToken = default);

    Task<Result> UpdateAsync(UpdateUniversityDto request, CancellationToken cancellationToken = default);
}
