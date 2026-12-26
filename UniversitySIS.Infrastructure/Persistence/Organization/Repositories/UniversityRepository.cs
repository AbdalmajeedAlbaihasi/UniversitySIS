using Microsoft.EntityFrameworkCore;
using UniversitySIS.Application.Organization.Interfaces.Repositories;
using UniversitySIS.Domain.Organization.Entities;

namespace UniversitySIS.Infrastructure.Persistence.Organization.Repositories;

public sealed class UniversityRepository : IUniversityRepository
{
    private readonly UniversityDbContext _context;

    public UniversityRepository(UniversityDbContext context)
    {
        _context = context;
    }

    public Task<University?> GetAsync(CancellationToken cancellationToken = default)
    {
        return _context.Set<University>()
            .AsTracking()
            .SingleOrDefaultAsync(x => x.Id == University.SingleUniversityId, cancellationToken);
    }

    public void SetOriginalRowVersion(University university, byte[] rowVersion)
    {
        ArgumentNullException.ThrowIfNull(university);
        ArgumentNullException.ThrowIfNull(rowVersion);

        if (rowVersion.Length != 8)
            throw new ArgumentException("Row version must contain 8 bytes.", nameof(rowVersion));

        var entry = _context.Entry(university);

        if (entry.State == EntityState.Detached)
            throw new InvalidOperationException("University must be tracked before setting its original version.");

        entry.Property(x => x.RowVersion).OriginalValue = rowVersion.ToArray();
    }
}
