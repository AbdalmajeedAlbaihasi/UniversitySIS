using UniversitySIS.Application.Organization.DTOs.Universities;

namespace UniversitySIS.Application.Organization.Interfaces.Queries;

public interface IUniversityQueries
{
    Task<UniversityDto?> GetAsync(CancellationToken cancellationToken = default);
}
