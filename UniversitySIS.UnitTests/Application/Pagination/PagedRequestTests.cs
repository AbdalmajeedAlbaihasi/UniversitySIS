using UniversitySIS.Application.Common.Pagination;
using UniversitySIS.Application.Common.Results;
using Xunit;

namespace UniversitySIS.UnitTests.Application.Common.Pagination;

public sealed class PagedRequestTests
{
    [Fact]
    public void Defaults_ShouldReturnFirstPage()
    {
        var request = new PagedRequest();
        Assert.Equal(1, request.PageNumber);
        Assert.Equal(20, request.PageSize);
        Assert.Equal(0, request.GetOffset().Value);
    }

    [Theory]
    [InlineData(1, 1, 0)]
    [InlineData(2, 99, 99)]
    [InlineData(3, 100, 200)]
    [InlineData(1073741824, 2, 2147483646)]
    public void GetOffset_ValidRequest_ShouldReturnOffset(int page, int size, int expected)
    {
        var request = new PagedRequest { PageNumber = page, PageSize = size };
        Assert.Equal(expected, request.GetOffset().Value);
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
        var result = request.GetOffset();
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
}
