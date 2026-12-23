using UniversitySIS.Domain.Organization.Entities;

namespace UniversitySIS.Application.Organization.Interfaces.Repositories;

public interface IUniversityRepository
{
    Task<University?> GetAsync(CancellationToken cancellationToken = default);

    void SetOriginalRowVersion(University university, byte[] rowVersion);
}
