namespace UniversitySIS.Application.Common.Pagination
{
    public class PagedRequest
    {
        public const int MaxPageSize = 100;

        public int PageNumber { get; init; } = 1;

        public int PageSize { get; init; } = 20;
    }
}