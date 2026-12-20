using UniversitySIS.Application.Common.Pagination;
using UniversitySIS.Application.Common.Results;
using Xunit;

namespace UniversitySIS.UnitTests.Application.Common.Pagination;

public sealed class PagedRequestTests
{
    [Fact]
    public void GetOffset_WithoutHttpFilter_ShouldUseConfiguredDefault()
    {
        var request = new PagedRequest { PageNumber = 3 };
        Assert.Equal(16, request.GetOffset(8).Value);
        Assert.Equal(8, request.PageSize);
    }

    [Fact]
    public void Defaults_ShouldReturnFirstPage()
    {
        var request = new PagedRequest();
        Assert.Equal(1, request.PageNumber);
        Assert.Equal(20, request.PageSize);
        Assert.Equal(0, request.GetOffset(PagedRequest.MaxPageSize).Value);
    }

    [Theory]
    [InlineData(1, 1, 0)]
    [InlineData(2, 99, 99)]
    [InlineData(3, 100, 200)]
    [InlineData(1073741824, 2, 2147483646)]
    public void GetOffset_ValidRequest_ShouldReturnOffset(int page, int size, int expected)
    {
        var request = new PagedRequest { PageNumber = page, PageSize = size };
        Assert.Equal(expected, request.GetOffset(PagedRequest.MaxPageSize).Value);
    }

    [Theory]
    [InlineData(0, 20)]
    [InlineData(-1, 20)]
    [InlineData(1, 0)]
    [InlineData(1, 101)]
    [InlineData(1073741825, 2)]
    [InlineData(int.MinValue, int.MinValue)]
    public void GetOffset_InvalidRequest_ShouldReturnValidation(int page, int size)
    {
        var request = new PagedRequest { PageNumber = page, PageSize = size };
        var result = request.GetOffset(PagedRequest.MaxPageSize);
        Assert.True(result.IsFailure);
        Assert.Equal(ErrorType.Validation, result.Error.Type);
        Assert.NotEmpty(result.Error.Fields);
    }

    [Fact]
    public void GetOffset_AboveConfiguredLimit_ShouldRejectRequest()
    {
        var result = new PagedRequest { PageSize = 51 }.GetOffset(50);
        Assert.Equal("pageSize", Assert.Single(result.Error.Fields).Field);
    }

    [Theory]
    [InlineData(0)]
    [InlineData(-1)]
    [InlineData(101)]
    public void GetOffset_InvalidMaximum_ShouldThrowArgumentOutOfRangeException(
    int maximum)
    {
        var request = new PagedRequest();

        Assert.Throws<ArgumentOutOfRangeException>(
            () => request.GetOffset(maximum));
    }

    [Theory]
    [InlineData(0)]
    [InlineData(-1)]
    [InlineData(101)]
    public void ApplyDefaultPageSize_InvalidMaximum_ShouldThrowArgumentOutOfRangeException(
        int maximum)
    {
        var request = new PagedRequest();

        Assert.Throws<ArgumentOutOfRangeException>(
            () => request.ApplyDefaultPageSize(maximum));
    }

    [Theory]
    [InlineData(1, 1)]
    [InlineData(10, 10)]
    [InlineData(20, 20)]
    [InlineData(50, 20)]
    [InlineData(100, 20)]
    public void ApplyDefaultPageSize_ShouldRespectConfiguredMaximum(
        int maximum,
        int expected)
    {
        var request = new PagedRequest();

        request.ApplyDefaultPageSize(maximum);

        Assert.Equal(expected, request.PageSize);
    }

    [Fact]
    public void ApplyDefaultPageSize_WithExplicitPageSize_ShouldPreserveValue()
    {
        var request = new PagedRequest
        {
            PageSize = 15
        };

        request.ApplyDefaultPageSize(50);

        Assert.Equal(15, request.PageSize);
    }

    [Fact]
    public void GetOffset_WithMultipleInvalidFields_ShouldReturnAllErrors()
    {
        var request = new PagedRequest
        {
            PageNumber = 0,
            PageSize = 0
        };

        var result = request.GetOffset(PagedRequest.MaxPageSize);

        Assert.True(result.IsFailure);
        Assert.Equal(2, result.Error.Fields.Count);

        Assert.Contains(
            result.Error.Fields,
            error => error.Field == "pageNumber");

        Assert.Contains(
            result.Error.Fields,
            error => error.Field == "pageSize");
    }
}
