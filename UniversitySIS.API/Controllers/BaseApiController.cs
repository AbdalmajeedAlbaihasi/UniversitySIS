using Microsoft.AspNetCore.Mvc;
using UniversitySIS.API.Extensions;
using UniversitySIS.Application.Common.Results;

namespace UniversitySIS.API.Controllers
{
    [ApiController]
    [Route("api/v{version:apiVersion}/[controller]")]
    public abstract class BaseApiController : ControllerBase
    {
        protected IActionResult HandleResult(Result result)
        {
            return result.ToActionResult(this);
        }

        protected IActionResult HandleResult<T>(Result<T> result)
            where T : notnull
        {
            return result.ToActionResult(this);
        }
    }
}