using Asp.Versioning;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using UniversitySIS.API.Security.Policies;
using UniversitySIS.Application.Common.Pagination;
using UniversitySIS.Application.Organization.DTOs.Branches;
using UniversitySIS.Application.Organization.Interfaces.Services;

namespace UniversitySIS.API.Controllers.Organization;

[ApiVersion("1.0")]
public sealed class BranchesController : BaseApiController
{
    private readonly IBranchService _branchService;

    public BranchesController(IBranchService branchService)
    {
        _branchService = branchService;
    }

    [HttpGet]
    [Authorize(Policy = OrganizationPolicies.BranchRead)]
    [ProducesResponseType(typeof(PagedResult<BranchListItemDto>), StatusCodes.Status200OK)]
    [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status400BadRequest)]
    [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status401Unauthorized)]
    [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status403Forbidden)]
    public async Task<IActionResult> GetPagedAsync([FromQuery] BranchQueryRequest request,
        CancellationToken cancellationToken)
    {
        var result = await _branchService.GetPagedAsync(request, cancellationToken);

        return HandleResult(result);
    }

    [HttpGet("{id:long}")]
    [Authorize(Policy = OrganizationPolicies.BranchRead)]
    [ProducesResponseType(typeof(BranchDetailsDto), StatusCodes.Status200OK)]
    [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status400BadRequest)]
    [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status401Unauthorized)]
    [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status403Forbidden)]
    [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status404NotFound)]
    public async Task<IActionResult> GetById([FromRoute] long id, CancellationToken cancellationToken)
    {
        var result = await _branchService.GetByIdAsync(id, cancellationToken);

        return HandleResult(result);
    }

    [HttpPost]
    [Authorize(Policy = OrganizationPolicies.BranchCreate)]
    [ProducesResponseType(typeof(BranchCreatedDto), StatusCodes.Status201Created)]
    [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status400BadRequest)]
    [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status401Unauthorized)]
    [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status403Forbidden)]
    [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status409Conflict)]
    [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status422UnprocessableEntity)]
    public async Task<IActionResult> CreateAsync([FromBody] CreateBranchDto request,
        CancellationToken cancellationToken)
    {
        var result = await _branchService.CreateAsync(request, cancellationToken);

        return HandleResult(result, branch => CreatedAtAction(nameof(GetById),
            new { id = branch.Id, version = RouteData.Values["version"] }, branch));
    }

    [HttpPut("{id:long}")]
    [Authorize(Policy = OrganizationPolicies.BranchUpdate)]
    [ProducesResponseType(StatusCodes.Status204NoContent)]
    [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status400BadRequest)]
    [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status401Unauthorized)]
    [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status403Forbidden)]
    [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status404NotFound)]
    [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status409Conflict)]
    [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status422UnprocessableEntity)]
    public async Task<IActionResult> UpdateAsync([FromRoute] long id, [FromBody] UpdateBranchDto request,
        CancellationToken cancellationToken)
    {
        var result = await _branchService.UpdateAsync(id, request, cancellationToken);

        return HandleResult(result);
    }
}
