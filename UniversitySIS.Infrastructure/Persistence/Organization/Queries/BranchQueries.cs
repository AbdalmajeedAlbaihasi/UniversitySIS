using Microsoft.EntityFrameworkCore;
using UniversitySIS.Application.Common.Pagination;
using UniversitySIS.Application.Organization.DTOs.Branches;
using UniversitySIS.Application.Organization.Interfaces.Queries;
using UniversitySIS.Application.Organization.Interfaces.Services;
using UniversitySIS.Domain.Organization.Entities;

namespace UniversitySIS.Infrastructure.Persistence.Organization.Queries;

public sealed class BranchQueries : IBranchQueries
{
    private readonly UniversityDbContext _context;
    private readonly IBranchReadScope _scope;

    public BranchQueries(UniversityDbContext context, IBranchReadScope scope)
    {
        _context = context;
        _scope = scope;
    }

    private IQueryable<Branch> GetScopedQuery()
    {
        var query = _context.Set<Branch>()
            .AsNoTracking()
            .Where(x => x.UniversityId == University.SingleUniversityId);

        if (_scope.CanReadAll)
            return query;

        var allowedIds = _scope.AllowedBranchIds.ToArray();

        if (allowedIds.Length == 0)
            return query.Where(x => false);

        return query.Where(x => allowedIds.Contains(x.Id));
    }

    public async Task<PagedResult<BranchListItemDto>> GetPagedAsync(
        BranchQueryRequest request, int offset, CancellationToken cancellationToken = default)
    {
        var query = GetScopedQuery();

        if (!string.IsNullOrWhiteSpace(request.Search))
        {
            var search = request.Search.Trim();

            query = query.Where(x => x.Code.Contains(search) ||
                x.NameAr.Contains(search) || x.NameEn.Contains(search));
        }

        if (!string.IsNullOrWhiteSpace(request.City))
        {
            var city = request.City.Trim();

            query = query.Where(x => x.City == city);
        }

        if (request.IsMain.HasValue)
        {
            var isMain = request.IsMain.Value;

            query = query.Where(x => x.IsMain == isMain);
        }

        if (request.ActiveOn.HasValue)
        {
            var date = request.ActiveOn.Value;

            query = query.Where(x => x.EffectiveFrom <= date &&
                (x.EffectiveTo == null || x.EffectiveTo > date));
        }

        var totalCount = await query.LongCountAsync(cancellationToken);

        var rows = await query
            .OrderByDescending(x => x.IsMain)
            .ThenBy(x => x.NameAr)
            .ThenBy(x => x.Id)
            .Skip(offset)
            .Take(request.PageSize)
            .Select(x => new
            {
                x.Id,
                x.Code,
                x.NameAr,
                x.NameEn,
                x.City,
                x.IsMain,
                x.EffectiveFrom,
                x.EffectiveTo,
                x.RowVersion
            })
            .ToListAsync(cancellationToken);

        var items = rows.Select(x => new BranchListItemDto
        {
            Id = x.Id,
            Code = x.Code,
            NameAr = x.NameAr,
            NameEn = x.NameEn,
            City = x.City,
            IsMain = x.IsMain,
            EffectiveFrom = x.EffectiveFrom,
            EffectiveTo = x.EffectiveTo,
            RowVersion = Convert.ToBase64String(x.RowVersion)
        }).ToArray();

        return new PagedResult<BranchListItemDto>(items, totalCount, request.PageNumber, request.PageSize);
    }

    public async Task<BranchDetailsDto?> GetByIdAsync(long id, CancellationToken cancellationToken = default)
    {
        var branch = await GetScopedQuery()
            .Where(x => x.Id == id)
            .Select(x => new
            {
                x.Id,
                x.UniversityId,
                x.Code,
                x.NameAr,
                x.NameEn,
                x.City,
                x.Address,
                x.PhoneNumber,
                x.Email,
                x.IsMain,
                x.EffectiveFrom,
                x.EffectiveTo,
                x.RowVersion
            })
            .SingleOrDefaultAsync(cancellationToken);

        if (branch is null)
            return null;

        return new BranchDetailsDto
        {
            Id = branch.Id,
            UniversityId = branch.UniversityId,
            Code = branch.Code,
            NameAr = branch.NameAr,
            NameEn = branch.NameEn,
            City = branch.City,
            Address = branch.Address,
            PhoneNumber = branch.PhoneNumber,
            Email = branch.Email,
            IsMain = branch.IsMain,
            EffectiveFrom = branch.EffectiveFrom,
            EffectiveTo = branch.EffectiveTo,
            RowVersion = Convert.ToBase64String(branch.RowVersion)
        };
    }
}
