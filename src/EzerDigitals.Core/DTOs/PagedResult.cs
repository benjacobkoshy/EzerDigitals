namespace EzerDigitals.Core.DTOs;

/// <summary>One page of a larger result set.</summary>
public sealed record PagedResult<T>(IReadOnlyList<T> Items, int TotalCount, int Page, int PageSize)
{
    public int TotalPages => TotalCount == 0 ? 1 : (int)Math.Ceiling(TotalCount / (double)PageSize);

    /// <summary>1-based number of the first item on this page, or 0 when empty.</summary>
    public int FirstItemNumber => Items.Count == 0 ? 0 : ((Page - 1) * PageSize) + 1;

    public int LastItemNumber => Items.Count == 0 ? 0 : FirstItemNumber + Items.Count - 1;

    public bool HasPreviousPage => Page > 1;

    public bool HasNextPage => Page < TotalPages;
}
