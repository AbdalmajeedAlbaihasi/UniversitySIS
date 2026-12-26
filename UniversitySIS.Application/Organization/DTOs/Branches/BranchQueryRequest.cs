using UniversitySIS.Application.Common.Pagination;

namespace UniversitySIS.Application.Organization.DTOs.Branches;

public sealed class BranchQueryRequest : PagedRequest
{
    public string? Search { get; init; }
    public string? City { get; init; }
    public bool? IsMain { get; init; }
    public DateOnly? ActiveOn { get; init; }
}
