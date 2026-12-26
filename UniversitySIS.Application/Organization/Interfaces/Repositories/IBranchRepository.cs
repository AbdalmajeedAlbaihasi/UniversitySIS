using UniversitySIS.Domain.Organization.Entities;

namespace UniversitySIS.Application.Organization.Interfaces.Repositories;

public interface IBranchRepository
{
    Task<Branch?> GetByIdAsync(long id, CancellationToken cancellationToken = default);

    Task<bool> CodeExistsAsync(string code, CancellationToken cancellationToken = default);

    void Add(Branch branch);

    void SetOriginalRowVersion(Branch branch, byte[] rowVersion);
}
