#if DEBUG

using Asp.Versioning;
using Microsoft.AspNetCore.Mvc;
using UniversitySIS.Application.Common.Results;
using UniversitySIS.Domain.Exceptions;

namespace UniversitySIS.API.Controllers
{
    [ApiVersion("1.0")]
    public sealed class TestController : BaseApiController
    {
        [HttpGet("success")]
        public IActionResult Success()
        {
            var result = Result<string>.Success(
                "UniversitySIS API is working.");

            return HandleResult(result);
        }

        [HttpGet("no-content")]
        public IActionResult NoContentTest()
        {
            var result = Result.Success();

            return HandleResult(result);
        }

        [HttpGet("not-found")]
        public IActionResult NotFoundTest()
        {
            var error = new Error(
                "Student.NotFound",
                "Student was not found.",
                ErrorType.NotFound);

            return HandleResult(Result.Failure(error));
        }

        [HttpGet("conflict")]
        public IActionResult ConflictTest()
        {
            var error = new Error(
                "Student.AlreadyExists",
                "Student already exists.",
                ErrorType.Conflict);

            return HandleResult(Result.Failure(error));
        }

        [HttpGet("business-rule")]
        public IActionResult BusinessRuleTest()
        {
            var error = new Error(
                "Registration.Closed",
                "Registration period has ended.",
                ErrorType.BusinessRule);

            return HandleResult(Result.Failure(error));
        }

        [HttpGet("domain-exception")]
        public IActionResult DomainExceptionTest()
        {
            throw new BusinessRuleViolationException(
                "Course.InvalidCredits",
                "Course credits are invalid.");
        }

        [HttpGet("unexpected-exception")]
        public IActionResult UnexpectedExceptionTest()
        {
            throw new InvalidOperationException(
                "Internal test exception.");
        }
    }
}

#endif