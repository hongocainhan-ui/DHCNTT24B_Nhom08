namespace UniLib.Application.Common.Results;

/// <summary>
/// Dữ liệu phân trang, đúng định dạng spec mục 12:
/// <c>{ "items": [...], "page": 1, "pageSize": 20, "totalItems": 134, "totalPages": 7 }</c>
/// </summary>
public sealed record PagedResult<T>(IReadOnlyList<T> Items, int Page, int PageSize, int TotalItems)
{
    public int TotalPages => PageSize <= 0 ? 0 : (int)Math.Ceiling(TotalItems / (double)PageSize);
}

/// <summary>Tham số phân trang dùng chung cho các query danh sách.</summary>
public record PageRequest
{
    public const int MaxPageSize = 100;

    public int Page { get; init; } = 1;
    public int PageSize { get; init; } = 20;

    /// <summary>Số trang tối thiểu là 1, kích thước trang trong khoảng 1–100.</summary>
    public (int Page, int PageSize) Normalize() =>
        (Math.Max(1, Page), Math.Clamp(PageSize, 1, MaxPageSize));
}
