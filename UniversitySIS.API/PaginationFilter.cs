using Microsoft.AspNetCore.Mvc.Filters;
using UniversitySIS.API.Errors;
using UniversitySIS.Application.Common.Pagination;

namespace UniversitySIS.API;

internal sealed class PaginationFilter(int maxPageSize) : IActionFilter
{
    public void OnActionExecuting(ActionExecutingContext context)
    {
        foreach (var request in context.ActionArguments.Values.OfType<PagedRequest>())
        {
            request.ApplyDefaultPageSize(maxPageSize);
            var offset = request.GetOffset(maxPageSize);
            if (offset.IsSuccess)
                continue;

            context.Result = ApiProblem.AsResult(
                ApiProblem.FromError(context.HttpContext, offset.Error));
            return;
        }
    }

    public void OnActionExecuted(ActionExecutedContext context) { }
}