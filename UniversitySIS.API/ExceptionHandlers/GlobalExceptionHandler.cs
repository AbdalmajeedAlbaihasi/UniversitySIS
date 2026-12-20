using Microsoft.AspNetCore.Diagnostics;
using UniversitySIS.API.Errors;
using UniversitySIS.Domain.Exceptions;

namespace UniversitySIS.API.ExceptionHandlers;

public sealed class GlobalExceptionHandler(
    ILogger<GlobalExceptionHandler> logger) : IExceptionHandler
{
    public async ValueTask<bool> TryHandleAsync(HttpContext context,
        Exception exception, CancellationToken cancellationToken)
    {
        if (context.Response.HasStarted)
            return false;

        if (context.RequestAborted.IsCancellationRequested &&
            exception is OperationCanceledException or IOException)
        {
            context.Response.StatusCode = 499;
            return true;
        }

        var problem = exception switch
        {
            BusinessRuleViolationException e => ApiProblem.Create(
                context, 422, e.Code, "The operation violates a business rule."),
            Microsoft.AspNetCore.Http.BadHttpRequestException e =>
                ApiProblem.Create(context, e.StatusCode, "Request.Invalid"),
            _ => ApiProblem.Create(context, 500)
        };

        if (problem.Status >= 500)
            logger.LogError(exception, "Request failed. TraceId: {TraceId}",
                ApiProblem.TraceId(context));
        else
            logger.LogWarning("Request rejected {Code}. TraceId: {TraceId}",
                problem.Extensions["code"], ApiProblem.TraceId(context));

        await ApiProblem.WriteAsync(context, problem);
        return true;
    }
}