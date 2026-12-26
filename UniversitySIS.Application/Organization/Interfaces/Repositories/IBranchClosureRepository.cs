using UniversitySIS.Domain.Organization.Entities;

namespace UniversitySIS.Application.Organization.Interfaces.Repositories;

public interface IBranchClosureRepository
{
    Task<Branch?> LoadAsync(long id, CancellationToken token);
}
