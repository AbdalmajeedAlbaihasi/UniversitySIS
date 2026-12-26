using Asp.Versioning;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using UniversitySIS.API.Security.Policies;
using UniversitySIS.Application.Organization.DTOs.UniversitySettings;
using UniversitySIS.Application.Organization.Interfaces.Services;

namespace UniversitySIS.API.Controllers.Organization;

[ApiVersion("1.0")]
public sealed class UniversitySettingsController : BaseApiController
{
    private const string SettingsRoute = "~/api/v{version:apiVersion}/university/settings";

    private readonly IUniversitySettingsService _settingsService;

    public UniversitySettingsController(IUniversitySettingsService settingsService)
    {
        _settingsService = settingsService;
    }

    [HttpGet(SettingsRoute)]
    [Authorize(Policy = OrganizationPolicies.UniversitySettingsRead)]
    [ProducesResponseType(typeof(UniversitySettingsDto), StatusCodes.Status200OK)]
    [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status401Unauthorized)]
    [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status403Forbidden)]
    [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status404NotFound)]
    [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status500InternalServerError)]
    public async Task<IActionResult> GetAsync(CancellationToken cancellationToken)
    {
        var result = await _settingsService.GetAsync(cancellationToken);

        return HandleResult(result);
    }

    [HttpPut(SettingsRoute)]
    [Authorize(Policy = OrganizationPolicies.UniversitySettingsUpdate)]
    [ProducesResponseType(StatusCodes.Status204NoContent)]
    [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status400BadRequest)]
    [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status401Unauthorized)]
    [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status403Forbidden)]
    [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status404NotFound)]
    [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status409Conflict)]
    [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status422UnprocessableEntity)]
    [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status500InternalServerError)]
    public async Task<IActionResult> UpdateAsync([FromBody] UpdateUniversitySettingsDto request,
        CancellationToken cancellationToken)
    {
        var result = await _settingsService.UpdateAsync(request, cancellationToken);

        return HandleResult(result);
    }
}
