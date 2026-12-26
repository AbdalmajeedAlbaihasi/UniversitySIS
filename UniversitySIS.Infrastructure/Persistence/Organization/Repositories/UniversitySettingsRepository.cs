using Microsoft.EntityFrameworkCore;
using UniversitySIS.Application.Organization.Interfaces.Repositories;
using UniversitySIS.Domain.Organization.Entities;

namespace UniversitySIS.Infrastructure.Persistence.Organization.Repositories;

public sealed class UniversitySettingsRepository : IUniversitySettingsRepository
{
    private readonly UniversityDbContext _context;

    public UniversitySettingsRepository(UniversityDbContext context)
    {
        _context = context;
    }

    public Task<UniversitySettings?> GetAsync(CancellationToken cancellationToken = default)
    {
        return _context.Set<UniversitySettings>()
            .AsTracking()
            .SingleOrDefaultAsync(x => x.Id == University.SingleUniversityId, cancellationToken);
    }

    public void SetOriginalRowVersion(UniversitySettings settings, byte[] rowVersion)
    {
        ArgumentNullException.ThrowIfNull(settings);
        ArgumentNullException.ThrowIfNull(rowVersion);

        if (rowVersion.Length != 8)
            throw new ArgumentException("Row version must contain 8 bytes.", nameof(rowVersion));

        var entry = _context.Entry(settings);

        if (entry.State == EntityState.Detached)
            throw new InvalidOperationException("University settings must be tracked.");

        entry.Property(x => x.RowVersion).OriginalValue = rowVersion.ToArray();
    }
}
