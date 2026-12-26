using UniversitySIS.Application.Common.Pagination;
using UniversitySIS.Application.Organization.DTOs.Branches;

namespace UniversitySIS.Application.Organization.Interfaces.Queries;

public interface IBranchQueries
{
    Task<PagedResult<BranchListItemDto>> GetPagedAsync(
        BranchQueryRequest request, int offset, CancellationToken cancellationToken = default);

    Task<BranchDetailsDto?> GetByIdAsync(long id, CancellationToken cancellationToken = default);
}
