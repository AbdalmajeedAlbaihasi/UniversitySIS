using UniversitySIS.Application.Common.Results;

namespace UniversitySIS.Application.Common.Pagination;

public class PagedRequest
{
    public const int MaxPageSize = 100;
    public int PageNumber { get; init; } = 1;
    private int? _pageSize;
    public int PageSize
    {
        get => _pageSize ?? 20;
        init => _pageSize = value;
    }

    public void ApplyDefaultPageSize(int maximum)
    {
        if (maximum is < 1 or > MaxPageSize)
            throw new ArgumentOutOfRangeException(nameof(maximum));

        _pageSize ??= Math.Min(20, maximum);
    }

    public Result<int> GetOffset(int maxPageSize = MaxPageSize)
    {
        if (maxPageSize is < 1 or > MaxPageSize)
            throw new ArgumentOutOfRangeException(nameof(maxPageSize));

        var fields = new List<FieldError>();

        if (PageNumber < 1)
            fields.Add(new("pageNumber", "Pagination.InvalidPageNumber",
                "Page number must be positive."));

        if (PageSize < 1 || PageSize > maxPageSize)
            fields.Add(new("pageSize", "Pagination.InvalidPageSize",
                $"Page size must be between 1 and {maxPageSize}."));

        long offset = ((long)PageNumber - 1) * PageSize;

        if (fields.Count == 0 && offset > int.MaxValue)
            fields.Add(new("pageNumber", "Pagination.OffsetTooLarge",
                "The requested page exceeds the supported range."));

        if (fields.Count > 0)
            return Result<int>.Failure(new Error(
                "Pagination.InvalidRequest", "Invalid pagination parameters.",
                ErrorType.Validation, fields));

        return Result<int>.Success((int)offset);
    }
}