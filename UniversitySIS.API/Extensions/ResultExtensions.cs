using Microsoft.AspNetCore.Mvc;
using UniversitySIS.API.Errors;
using UniversitySIS.Application.Common.Results;

namespace UniversitySIS.API.Extensions;

internal static class ResultExtensions
{
    internal static IActionResult ToActionResult(this Result result,
        ControllerBase controller)
    {
        ArgumentNullException.ThrowIfNull(result);
        ArgumentNullException.ThrowIfNull(controller);

        return result.IsSuccess
            ? controller.NoContent()
            : ApiProblem.AsResult(ApiProblem.FromError(controller.HttpContext, result.Error));
    }

    internal static IActionResult ToActionResult<T>(this Result<T> result,
        ControllerBase controller, Func<T, IActionResult>? onSuccess = null)
        where T : notnull
    {
        ArgumentNullException.ThrowIfNull(result);
        ArgumentNullException.ThrowIfNull(controller);

        if (result.IsFailure)
            return ApiProblem.AsResult(ApiProblem.FromError(controller.HttpContext, result.Error));

        return onSuccess is null ? controller.Ok(result.Value) : onSuccess(result.Value);
    }
}