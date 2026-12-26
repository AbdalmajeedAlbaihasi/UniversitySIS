using UniversitySIS.Application.Common.Pagination;
using UniversitySIS.Application.Common.Results;
using UniversitySIS.Application.Organization.DTOs.Branches;

namespace UniversitySIS.Application.Organization.Interfaces.Services;

public interface IBranchService
{
    Task<Result<PagedResult<BranchListItemDto>>> GetPagedAsync(
        BranchQueryRequest request, CancellationToken cancellationToken = default);
    Task<Result<BranchCreatedDto>> CreateAsync(CreateBranchDto request, CancellationToken cancellationToken = default);

    Task<Result> UpdateAsync(long id, UpdateBranchDto request, CancellationToken cancellationToken = default);
    Task<Result<BranchDetailsDto>> GetByIdAsync(long id, CancellationToken cancellationToken = default);
}
