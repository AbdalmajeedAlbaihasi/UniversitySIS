using UniversitySIS.Application.Common.Results;
using Xunit;

namespace UniversitySIS.UnitTests.Application.Common.Results
{
    public sealed class GenericResultTests
    {
        [Fact]
        public void Success_WithStringValue_ShouldReturnValue()
        {
            var result = Result<string>.Success("Ahmed");

            Assert.True(result.IsSuccess);
            Assert.Equal("Ahmed", result.Value);
            Assert.Equal(Error.None, result.Error);
        }

        [Fact]
        public void Success_WithLongValue_ShouldReturnValue()
        {
            var result = Result<long>.Success(125);

            Assert.True(result.IsSuccess);
            Assert.Equal(125L, result.Value);
        }

        [Fact]
        public void Success_WithZeroValue_ShouldBeAllowed()
        {
            var result = Result<int>.Success(0);

            Assert.True(result.IsSuccess);
            Assert.Equal(0, result.Value);
        }

        [Fact]
        public void Success_WithNullValue_ShouldThrowArgumentNullException()
        {
            Assert.Throws<ArgumentNullException>(() =>
                Result<string>.Success(null!));
        }

        [Fact]
        public void Failure_WithValidError_ShouldReturnFailedResult()
        {
            var error = new Error(
                "Student.NotFound",
                "Student was not found.",
                ErrorType.NotFound);

            var result = Result<string>.Failure(error);

            Assert.True(result.IsFailure);
            Assert.Equal(error, result.Error);
        }

        [Fact]
        public void Value_WhenResultFailed_ShouldThrowInvalidOperationException()
        {
            var error = new Error(
                "Student.NotFound",
                "Student was not found.",
                ErrorType.NotFound);

            var result = Result<long>.Failure(error);

            Assert.Throws<InvalidOperationException>(() =>
            {
                _ = result.Value;
            });
        }

        [Fact]
        public void Failure_WithNoError_ShouldThrowArgumentException()
        {
            Assert.Throws<ArgumentException>(() =>
                Result<string>.Failure(Error.None));
        }
    }
}