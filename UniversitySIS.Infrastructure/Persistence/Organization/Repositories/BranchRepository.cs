using Microsoft.EntityFrameworkCore;
using UniversitySIS.Application.Organization.Interfaces.Repositories;
using UniversitySIS.Application.Organization.Interfaces.Services;
using UniversitySIS.Domain.Organization.Entities;

namespace UniversitySIS.Infrastructure.Persistence.Organization.Repositories;

public sealed class BranchRepository : IBranchRepository
{
    private readonly UniversityDbContext _context;
    private readonly IBranchWriteScope _scope;

    public BranchRepository(UniversityDbContext context, IBranchWriteScope scope)
    {
        _context = context;
        _scope = scope;
    }

    public Task<Branch?> GetByIdAsync(long id, CancellationToken cancellationToken = default)
    {
        if (!_scope.CanUpdateAll && !_scope.AllowedUpdateBranchIds.Contains(id))
            return Task.FromResult<Branch?>(null);

        return _context.Set<Branch>()
            .AsTracking()
            .SingleOrDefaultAsync(x => x.Id == id &&
                x.UniversityId == University.SingleUniversityId, cancellationToken);
    }

    public Task<bool> CodeExistsAsync(string code, CancellationToken cancellationToken = default)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(code);

        var normalizedCode = code.Trim().ToUpperInvariant();

        return _context.Set<Branch>()
            .AnyAsync(x => x.UniversityId == University.SingleUniversityId &&
                x.Code == normalizedCode, cancellationToken);
    }

    public void Add(Branch branch)
    {
        ArgumentNullException.ThrowIfNull(branch);

        _context.Set<Branch>().Add(branch);
    }

    public void SetOriginalRowVersion(Branch branch, byte[] rowVersion)
    {
        ArgumentNullException.ThrowIfNull(branch);
        ArgumentNullException.ThrowIfNull(rowVersion);

        if (rowVersion.Length != 8)
            throw new ArgumentException("Row version must contain 8 bytes.", nameof(rowVersion));

        var entry = _context.Entry(branch);

        if (entry.State == EntityState.Detached)
            throw new InvalidOperationException("Branch must be tracked.");

        entry.Property(x => x.RowVersion).OriginalValue = rowVersion.ToArray();
    }
}
