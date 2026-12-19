using Microsoft.AspNetCore.Mvc;
using UniversitySIS.Application.Common.Results;
using System.Diagnostics;

namespace UniversitySIS.API.Extensions
{
    public static class ResultExtensions
    {
        public static IActionResult ToActionResult(
            this Result result,
            ControllerBase controller)
        {
            ArgumentNullException.ThrowIfNull(result);
            ArgumentNullException.ThrowIfNull(controller);

            if (result.IsSuccess)
                return controller.NoContent();

            return CreateProblemResult(result.Error, controller);
        }

        public static IActionResult ToActionResult<T>(
            this Result<T> result,
            ControllerBase controller)
            where T : notnull
        {
            ArgumentNullException.ThrowIfNull(result);
            ArgumentNullException.ThrowIfNull(controller);

            if (result.IsSuccess)
                return controller.Ok(result.Value);

            return CreateProblemResult(result.Error, controller);
        }

        private static IActionResult CreateProblemResult(
            Error error,
            ControllerBase controller)
        {
            var (statusCode, title) = error.Type switch
            {
                ErrorType.Validation =>
                    (StatusCodes.Status400BadRequest, "Validation error"),

                ErrorType.NotFound =>
                    (StatusCodes.Status404NotFound, "Resource not found"),

                ErrorType.Conflict =>
                    (StatusCodes.Status409Conflict, "Conflict"),

                ErrorType.Unauthorized =>
                    (StatusCodes.Status401Unauthorized, "Unauthorized"),

                ErrorType.Forbidden =>
                    (StatusCodes.Status403Forbidden, "Forbidden"),

                ErrorType.BusinessRule =>
                    (StatusCodes.Status422UnprocessableEntity,
                        "Business rule violation"),

                ErrorType.Failure =>
                    (StatusCodes.Status422UnprocessableEntity,
                        "Operation failed"),

                _ => (StatusCodes.Status500InternalServerError,
                    "Internal server error")
            };

            var problem = new ProblemDetails
            {
                Status = statusCode,
                Title = title,
                Detail = statusCode == StatusCodes.Status500InternalServerError
                    ? "An unexpected error occurred."
                    : error.Description,
                Type = "about:blank"
            };

            problem.Extensions["code"] =
                statusCode == StatusCodes.Status500InternalServerError
                    ? "Server.UnexpectedError"
                    : error.Code;

            problem.Extensions["traceId"] =
                    Activity.Current?.Id
                    ?? controller.HttpContext.TraceIdentifier;

            return new ObjectResult(problem)
            {
                StatusCode = statusCode,
                ContentTypes = { "application/problem+json" }
            };
        }
    }
}