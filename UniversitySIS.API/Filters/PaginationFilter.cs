using Microsoft.AspNetCore.Mvc.Filters;
using UniversitySIS.API.Errors;
using UniversitySIS.Application.Common.Pagination;

namespace UniversitySIS.API.Filters;

internal sealed class PaginationFilter(PaginationLimits limits) : IActionFilter
{
    public void OnActionExecuting(ActionExecutingContext context)
    {
        foreach (var request in context.ActionArguments.Values.OfType<PagedRequest>())
        {
            var offset = request.GetOffset(limits.Maximum);
            if (offset.IsSuccess)
                continue;

            context.Result = ApiProblem.AsResult(
                ApiProblem.FromError(context.HttpContext, offset.Error));
            return;
        }
    }

    public void OnActionExecuted(ActionExecutedContext context) { }
}
