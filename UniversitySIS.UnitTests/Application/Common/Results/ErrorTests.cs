using UniversitySIS.Application.Common.Results;
using Xunit;

namespace UniversitySIS.UnitTests.Application.Common.Results
{
    public sealed class ErrorTests
    {
        [Fact]
        public void Constructor_WithValidData_ShouldCreateError()
        {
            var error = new Error(
                "Student.NotFound",
                "Student was not found.",
                ErrorType.NotFound);

            Assert.Equal("Student.NotFound", error.Code);
            Assert.Equal("Student was not found.", error.Description);
            Assert.Equal(ErrorType.NotFound, error.Type);
        }

        [Fact]
        public void None_ShouldRepresentNoError()
        {
            var error = Error.None;

            Assert.Equal(string.Empty, error.Code);
            Assert.Equal(string.Empty, error.Description);
            Assert.Equal(ErrorType.None, error.Type);
        }

        [Theory]
        [InlineData("")]
        [InlineData(" ")]
        [InlineData("   ")]
        public void Constructor_WithInvalidCode_ShouldThrowArgumentException(
            string code)
        {
            Assert.Throws<ArgumentException>(() =>
                new Error(code, "Description", ErrorType.Validation));
        }

        [Fact]
        public void Constructor_WithNullCode_ShouldThrowArgumentNullException()
        {
            Assert.Throws<ArgumentNullException>(() =>
                new Error(null!, "Description", ErrorType.Validation));
        }

        [Theory]
        [InlineData("")]
        [InlineData(" ")]
        public void Constructor_WithInvalidDescription_ShouldThrowArgumentException(
            string description)
        {
            Assert.Throws<ArgumentException>(() =>
                new Error("Error.Code", description, ErrorType.Validation));
        }

        [Theory]
        [InlineData(0)]
        [InlineData(999)]
        [InlineData(-1)]
        public void Constructor_WithInvalidErrorType_ShouldThrowArgumentOutOfRangeException(
            int type)
        {
            Assert.Throws<ArgumentOutOfRangeException>(() =>
                new Error("Error.Code", "Description", (ErrorType)type));
        }

        [Fact]
        public void Errors_WithSameValues_ShouldBeEqual()
        {
            var firstError = new Error(
                "Student.NotFound",
                "Student was not found.",
                ErrorType.NotFound);

            var secondError = new Error(
                "Student.NotFound",
                "Student was not found.",
                ErrorType.NotFound);

            Assert.Equal(firstError, secondError);
        }
    }
}