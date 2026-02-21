namespace StoresUI.Shared.Controllers.Pagination;

/// <summary>
/// Immutable container for a page of items plus pagination metadata.
/// </summary>
/// <typeparam name="T">The item type contained in the page.</typeparam>
public sealed class PaginatedResult<T>
{
    /// <summary>
    /// Gets the items in the current page.
    /// </summary>
    public IReadOnlyList<T> Items { get; }

    /// <summary>
    /// Gets the total number of items across all pages.
    /// </summary>
    public int TotalCount { get; }

    /// <summary>
    /// Gets the 1-based current page number.
    /// </summary>
    public int PageNumber { get; }

    /// <summary>
    /// Gets the page size used to generate this result.
    /// </summary>
    public int PageSize { get; }
    
    /// <summary>
    /// Gets total number of pages (minimum 1).
    /// </summary>
    public int TotalPages => TotalCount == 0 ? 1 : (int)Math.Ceiling((double)TotalCount / PageSize);
    
    /// <summary>
    /// Initializes a new instance of the <see cref="PaginatedResult{T}"/> class.
    /// </summary>
    private PaginatedResult(IReadOnlyList<T> items, int total, int pageNumber, int pageSize)
    {
        Items = items;
        TotalCount = total;
        PageNumber = pageNumber;
        PageSize = pageSize;
    }
    
    /// <summary>
    /// Creates a new paginated result.
    /// </summary>
    /// <param name="items">Items belonging to the current page.</param>
    /// <param name="total">Total number of items across all pages.</param>
    /// <param name="pageNumber">1-based page number for this data slice.</param>
    /// <param name="pageSize">Page size used to generate the slice.</param>
    /// <returns>A new <see cref="PaginatedResult{T}"/> instance.</returns>
    public static PaginatedResult<T> Create(IEnumerable<T> items, int total, int pageNumber, int pageSize)
        => new(items.ToList(), total, pageNumber, pageSize);

}