namespace UniversitySIS.Application.Common.Pagination
{
    public sealed class PagedResult<T>
    {
        public IReadOnlyList<T> Items { get; }

        public long TotalCount { get; }

        public int PageNumber { get; }

        public int PageSize { get; }

        public long TotalPages =>
            (long)Math.Ceiling(TotalCount / (decimal)PageSize);

        public bool HasPreviousPage => PageNumber > 1;

        public bool HasNextPage => PageNumber < TotalPages;

        public PagedResult(
            IReadOnlyList<T> items,
            long totalCount,
            int pageNumber,
            int pageSize)
        {
            ArgumentNullException.ThrowIfNull(items);

            if (totalCount < 0)
            {
                throw new ArgumentOutOfRangeException(
                    nameof(totalCount),
                    "Total count cannot be negative.");
            }

            if (pageNumber < 1)
            {
                throw new ArgumentOutOfRangeException(
                    nameof(pageNumber),
                    "Page number must be greater than zero.");
            }

            if (pageSize < 1 || pageSize > PagedRequest.MaxPageSize)
            {
                throw new ArgumentOutOfRangeException(
                    nameof(pageSize),
                    $"Page size must be between 1 and {PagedRequest.MaxPageSize}.");
            }

            if (items.Count > pageSize)
            {
                throw new ArgumentException(
                    "Items count cannot exceed the page size.",
                    nameof(items));
            }

            if (items.Count > totalCount)
            {
                throw new ArgumentException(
                    "Items count cannot exceed the total count.",
                    nameof(items));
            }

            Items = Array.AsReadOnly(items.ToArray());
            TotalCount = totalCount;
            PageNumber = pageNumber;
            PageSize = pageSize;
        }
    }
}