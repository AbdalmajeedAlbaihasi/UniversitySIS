using Asp.Versioning;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using UniversitySIS.API.Security;
using UniversitySIS.Application.Organization.DTOs.Branches;
using UniversitySIS.Application.Organization.Services;

namespace UniversitySIS.API.Controllers.Organization;

[ApiVersion("1.0")]
public sealed class MainBranchTransfersController(MainBranchTransferService service) : BaseApiController
{
    [HttpPost("~/api/v{version:apiVersion}/branches/main/transfer")]
    [Authorize(Policy = MainBranchTransferAccess.Permission)]
    [ProducesResponseType(204)]
    [ProducesResponseType(typeof(ProblemDetails), 400)]
    [ProducesResponseType(typeof(ProblemDetails), 401)]
    [ProducesResponseType(typeof(ProblemDetails), 403)]
    [ProducesResponseType(typeof(ProblemDetails), 404)]
    [ProducesResponseType(typeof(ProblemDetails), 409)]
    [ProducesResponseType(typeof(ProblemDetails), 422)]
    public async Task<IActionResult> TransferAsync([FromBody] TransferMainBranchDto request, CancellationToken token)
    {
        return HandleResult(await service.TransferAsync(request, token));
    }
}
