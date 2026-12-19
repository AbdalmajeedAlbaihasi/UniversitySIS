using UniversitySIS.Application.Common.Results;
using Xunit;

namespace UniversitySIS.UnitTests.Application.Common.Results
{
    public sealed class ResultTests
    {
        private sealed class TestResult : Result
        {
            public TestResult(bool isSuccess, Error error)
                : base(isSuccess, error)
            {
            }
        }

        [Fact]
        public void Success_ShouldReturnSuccessfulResult()
        {
            var result = Result.Success();

            Assert.True(result.IsSuccess);
            Assert.False(result.IsFailure);
            Assert.Equal(Error.None, result.Error);
        }

        [Fact]
        public void Failure_WithValidError_ShouldReturnFailedResult()
        {
            var error = new Error(
                "Student.NotFound",
                "Student was not found.",
                ErrorType.NotFound);

            var result = Result.Failure(error);

            Assert.True(result.IsFailure);
            Assert.False(result.IsSuccess);
            Assert.Equal(error, result.Error);
        }

        [Fact]
        public void Failure_WithNoError_ShouldThrowArgumentException()
        {
            Assert.Throws<ArgumentException>(() =>
                Result.Failure(Error.None));
        }

        [Fact]
        public void Failure_WithNullError_ShouldThrowArgumentNullException()
        {
            Assert.Throws<ArgumentNullException>(() =>
                Result.Failure(null!));
        }

        [Fact]
        public void Constructor_WithSuccessAndError_ShouldThrowArgumentException()
        {
            var error = new Error(
                "Student.NotFound",
                "Student was not found.",
                ErrorType.NotFound);

            Assert.Throws<ArgumentException>(() =>
                new TestResult(true, error));
        }
    }
}