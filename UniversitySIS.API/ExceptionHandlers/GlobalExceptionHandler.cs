using Microsoft.AspNetCore.Diagnostics;
using Microsoft.AspNetCore.Mvc;
using UniversitySIS.Domain.Exceptions;
using System.Diagnostics;

namespace UniversitySIS.API.ExceptionHandlers
{
    public sealed class GlobalExceptionHandler : IExceptionHandler
    {
        private readonly ILogger<GlobalExceptionHandler> _logger;

        public GlobalExceptionHandler(ILogger<GlobalExceptionHandler> logger)
        {
            _logger = logger;
        }

        public async ValueTask<bool> TryHandleAsync(
            HttpContext httpContext,
            Exception exception,
            CancellationToken cancellationToken)
        {
            if (httpContext.Response.HasStarted)
                return false;

            var traceId = Activity.Current?.Id ?? httpContext.TraceIdentifier;

            if (exception is BusinessRuleViolationException businessException)
            {
                _logger.LogWarning(
                    "Business rule violation {ErrorCode}. TraceId: {TraceId}",
                    businessException.Code,
                    traceId);

                await Results.Problem(
                    statusCode: StatusCodes.Status422UnprocessableEntity,
                    title: "Business rule violation",
                    detail: "The operation violates a business rule.",
                    extensions: new Dictionary<string, object?>
                    {
                        ["code"] = businessException.Code,
                        ["traceId"] = traceId
                    })
                    .ExecuteAsync(httpContext);

                return true;
            }

            _logger.LogError(
                exception,
                "Unhandled exception. TraceId: {TraceId}",
                traceId);

            await Results.Problem(
                statusCode: StatusCodes.Status500InternalServerError,
                title: "Internal server error",
                detail: "An unexpected error occurred.",
                extensions: new Dictionary<string, object?>
                {
                    ["code"] = "Server.UnexpectedError",
                    ["traceId"] = traceId
                })
                .ExecuteAsync(httpContext);

            return true;
        }
    }
}