using Asp.Versioning;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using UniversitySIS.API.Security.Permissions;
using UniversitySIS.Application.Organization.DTOs.Branches;
using UniversitySIS.Application.Organization.Interfaces.Services;

namespace UniversitySIS.API.Controllers.Organization;

[ApiVersion("1.0")]
[ProducesResponseType(typeof(ProblemDetails), 400)]
[ProducesResponseType(typeof(ProblemDetails), 401)]
[ProducesResponseType(typeof(ProblemDetails), 403)]
[ProducesResponseType(typeof(ProblemDetails), 404)]
[ProducesResponseType(typeof(ProblemDetails), 409)]
[ProducesResponseType(typeof(ProblemDetails), 422)]
public sealed class BranchClosuresController(IBranchClosureService service) : BaseApiController
{
    private const string RoutePrefix = "~/api/v{version:apiVersion}/branches/{id:long}/closure";

    [HttpPut(RoutePrefix)]
    [Authorize(Policy = BranchClosurePermissions.Schedule)]
    [ProducesResponseType(204)]
    public async Task<IActionResult> ScheduleClosureAsync(long id, [FromBody] ScheduleBranchClosureDto request, CancellationToken token)
    {
        return HandleResult(await service.ScheduleClosureAsync(id, request, token));
    }

    [HttpPost(RoutePrefix + "/cancel")]
    [Authorize(Policy = BranchClosurePermissions.Cancel)]
    [ProducesResponseType(204)]
    public async Task<IActionResult> CancelScheduledClosureAsync(long id, [FromBody] CancelBranchClosureDto request, CancellationToken token)
    {
        return HandleResult(await service.CancelScheduledClosureAsync(id, request, token));
    }
}
