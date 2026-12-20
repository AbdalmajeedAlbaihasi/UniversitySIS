using System.Diagnostics;
using System.Text.Json;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.WebUtilities;
using UniversitySIS.Application.Common.Results;

namespace UniversitySIS.API.Errors;

internal static class ApiProblem
{
    public static string TraceId(HttpContext context) =>
        Activity.Current?.TraceId.ToString() ?? context.TraceIdentifier;

    public static ProblemDetails FromError(HttpContext context, Error error)
    {
        int status = error.Type switch
        {
            ErrorType.Validation => 400,
            ErrorType.Unauthorized => 401,
            ErrorType.Forbidden => 403,
            ErrorType.NotFound => 404,
            ErrorType.Conflict => 409,
            ErrorType.BusinessRule => 422,
            _ => 500
        };

        return Create(context, status, error.Code, error.Description, error.Fields);
    }

    public static ProblemDetails Create(HttpContext context, int status,
        string? code = null, string? detail = null,
        IReadOnlyList<FieldError>? fields = null)
    {
        var title = ReasonPhrases.GetReasonPhrase(status);

        if (status == 500)
        {
            code = "Server.UnexpectedError";
            detail = "An unexpected error occurred.";
            fields = null;
        }

        var problem = new ProblemDetails
        {
            Type = "about:blank",
            Title = string.IsNullOrEmpty(title) ? "Request failed" : title,
            Status = status,
            Detail = detail ?? "The request could not be completed."
        };

        problem.Extensions["code"] = code ?? $"Http.{status}";
        problem.Extensions["traceId"] = TraceId(context);

        if (fields is { Count: > 0 })
            problem.Extensions["errors"] = fields
                .GroupBy(f => FieldKey(f.Field), StringComparer.Ordinal)
                .ToDictionary(g => g.Key,
                    g => g.Select(f => new { f.Code, f.Message }).ToArray());

        return problem;
    }

    private static string FieldKey(string path)
    {
        if (path.StartsWith('$'))
            return path;

        return string.Join(".", path.Split('.').Select(JsonNamingPolicy.CamelCase.ConvertName));
    }

    public static ObjectResult AsResult(ProblemDetails problem) =>
        new ObjectResult(problem)
        {
            StatusCode = problem.Status,
            ContentTypes = { "application/problem+json" }
        };

    public static Task WriteAsync(HttpContext context, ProblemDetails problem)
    {
        context.Response.StatusCode = problem.Status ?? 500;
        return context.Response.WriteAsJsonAsync(
            problem, options: null, contentType: "application/problem+json",
            cancellationToken: context.RequestAborted);
    }
}