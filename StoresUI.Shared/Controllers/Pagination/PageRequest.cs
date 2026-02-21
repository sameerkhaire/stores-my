namespace StoresUI.Shared.Controllers.Pagination;

/// <summary>
/// Represents a request for a specific page of data.
/// </summary>
/// <param name="PageNumber">1-based page number.</param>
/// <param name="PageSize">Number of items per page.</param>
public record PageRequest(int PageNumber, int PageSize)
{
    /// <summary>
    /// Gets the number of rows to skip (zero-based offset).
    /// </summary>
    public int Skip => (PageNumber - 1) * PageSize;

    /// <summary>
    /// Gets the number of rows to take (equals <see cref="PageSize"/>).
    /// </summary>
    public int Take => PageSize;
}