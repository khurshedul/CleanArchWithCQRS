namespace CleanArchWithCQRS.Application.Common.Models;

/// <summary>
/// Generic paged result wrapper for list queries.
/// Lives in Common.Models so every feature can reuse it without
/// taking a dependency on another feature's namespace.
/// </summary>
public record PagedResult<T>(IEnumerable<T> Items, int TotalCount, int Page, int PageSize)
{
    public int TotalPages => (int)Math.Ceiling(TotalCount / (double)PageSize);
}
