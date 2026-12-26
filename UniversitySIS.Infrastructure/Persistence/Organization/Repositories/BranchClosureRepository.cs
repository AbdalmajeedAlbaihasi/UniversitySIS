using Microsoft.EntityFrameworkCore;
using UniversitySIS.Application.Organization.Interfaces.Repositories;
using UniversitySIS.Domain.Organization.Entities;

namespace UniversitySIS.Infrastructure.Persistence.Organization.Repositories;

internal sealed class BranchClosureRepository(UniversityDbContext context) : IBranchClosureRepository
{
    public Task<Branch?> LoadAsync(long id, CancellationToken token)
    {
        return context.Set<Branch>().AsTracking()
            .SingleOrDefaultAsync(b => b.Id == id && b.UniversityId == University.SingleUniversityId, token);
    }
}
