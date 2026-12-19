using UniversitySIS.Application.Common.Pagination;
using Xunit;

namespace UniversitySIS.UnitTests.Application.Common.Pagination
{
    public sealed class PagedResultTests
    {
        [Fact]
        public void PagedRequest_ShouldHaveCorrectDefaultValues()
        {
            var request = new PagedRequest();

            Assert.Equal(1, request.PageNumber);
            Assert.Equal(20, request.PageSize);
            Assert.Equal(100, PagedRequest.MaxPageSize);
        }

        [Theory]
        [InlineData(0, 20, 0)]
        [InlineData(1, 20, 1)]
        [InlineData(20, 20, 1)]
        [InlineData(21, 20, 2)]
        [InlineData(101, 10, 11)]
        [InlineData(200000, 20, 10000)]
        public void TotalPages_ShouldCalculateCorrectly(
            long totalCount,
            int pageSize,
            long expectedPages)
        {
            var result = new PagedResult<int>(
                Array.Empty<int>(),
                totalCount,
                1,
                pageSize);

            Assert.Equal(expectedPages, result.TotalPages);
        }

        [Theory]
        [InlineData(1, false, true)]
        [InlineData(3, true, true)]
        [InlineData(5, true, false)]
        public void Pagination_ShouldReturnCorrectNavigationValues(
            int pageNumber,
            bool hasPreviousPage,
            bool hasNextPage)
        {
            var result = new PagedResult<int>(
                Array.Empty<int>(),
                100,
                pageNumber,
                20);

            Assert.Equal(hasPreviousPage, result.HasPreviousPage);
            Assert.Equal(hasNextPage, result.HasNextPage);
        }

        [Theory]
        [InlineData(0)]
        [InlineData(-1)]
        [InlineData(101)]
        public void Constructor_WithInvalidPageSize_ShouldThrowArgumentOutOfRangeException(
            int pageSize)
        {
            Assert.Throws<ArgumentOutOfRangeException>(() =>
                new PagedResult<int>(
                    Array.Empty<int>(),
                    100,
                    1,
                    pageSize));
        }

        [Theory]
        [InlineData(0)]
        [InlineData(-5)]
        public void Constructor_WithInvalidPageNumber_ShouldThrowArgumentOutOfRangeException(
            int pageNumber)
        {
            Assert.Throws<ArgumentOutOfRangeException>(() =>
                new PagedResult<int>(
                    Array.Empty<int>(),
                    100,
                    pageNumber,
                    20));
        }

        [Fact]
        public void Constructor_WithNegativeTotalCount_ShouldThrowArgumentOutOfRangeException()
        {
            Assert.Throws<ArgumentOutOfRangeException>(() =>
                new PagedResult<int>(
                    Array.Empty<int>(),
                    -1,
                    1,
                    20));
        }

        [Fact]
        public void Constructor_WithNullItems_ShouldThrowArgumentNullException()
        {
            Assert.Throws<ArgumentNullException>(() =>
                new PagedResult<int>(null!, 100, 1, 20));
        }

        [Fact]
        public void Constructor_WithItemsExceedingPageSize_ShouldThrowArgumentException()
        {
            var items = new List<int> { 1, 2, 3 };

            Assert.Throws<ArgumentException>(() =>
                new PagedResult<int>(items, 100, 1, 2));
        }

        [Fact]
        public void Constructor_WithItemsExceedingTotalCount_ShouldThrowArgumentException()
        {
            var items = new List<int> { 1, 2, 3 };

            Assert.Throws<ArgumentException>(() =>
                new PagedResult<int>(items, 2, 1, 20));
        }

        [Fact]
        public void Items_WhenOriginalListChanges_ShouldRemainUnchanged()
        {
            var items = new List<int> { 1, 2, 3 };

            var result = new PagedResult<int>(
                items,
                3,
                1,
                20);

            items.Clear();

            Assert.Equal(new[] { 1, 2, 3 }, result.Items);
        }
    }
}