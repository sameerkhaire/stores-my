namespace StoresUI.Shared.Controllers.Pagination;

/// <summary>
/// Represents mutable pagination state (page index, size, total count) and provides helpers
/// to safely change page and total while clamping values within valid bounds.
/// </summary>
/// <param name="pageSize">
/// The fixed number of items per page. Must be a positive integer. Defaults to 10.
/// </param>
public sealed class PaginationState(int pageSize = 10)
{
    /// <summary>
    /// Gets the current 1-based page number.
    /// </summary>
    public int Page { get; private set; } = 1;

    /// <summary>
    /// Gets the configured page size (items per page).
    /// </summary>
    public int PageSize { get; } = pageSize;

    /// <summary>
    /// Gets the total number of items across all pages.
    /// </summary>
    public int TotalItemCount { get; private set; }
    
    /// <summary>
    /// Gets the total number of pages inferred from <see cref="TotalItemCount"/> and <see cref="PageSize"/>.
    /// Returns at least 1 even if the total count is 0.
    /// </summary>
    public int TotalPages => TotalItemCount == 0
        ? 1
        : (int)Math.Ceiling((double)TotalItemCount / PageSize);
    
    /// <summary>
    /// Sets the total item count and adjusts the current page if it exceeds bounds.
    /// </summary>
    /// <param name="total">The new total item count.</param>
    /// <returns><c>true</c> if the total changed; otherwise <c>false</c>.</returns>
    public bool SetTotal(int total)
    {
        var changed = TotalItemCount != total;
        TotalItemCount = total;
        
        if (Page > TotalPages) 
            Page = TotalPages;
        
        if (Page < 1) 
            Page = 1;
        
        return changed;
    }
    
    /// <summary>
    /// Attempts to change the current page, clamping to the valid range.
    /// </summary>
    /// <param name="page">Desired 1-based page index.</param>
    /// <returns><c>true</c> if the page actually changed; otherwise <c>false</c>.</returns>
    public bool SetPage(int page)
    {
        page = Math.Max(1, Math.Min(page, TotalPages));
        if (page == Page) 
            return false;
        
        Page = page;
        return true;
    }
    
    /// <summary>
    /// Gets the number of items to skip for data queries (zero-based offset).
    /// </summary>
    public int Skip => (Page - 1) * PageSize;
    
    /// <summary>
    /// Gets the number of items to take for the current page (equals <see cref="PageSize"/>).
    /// </summary>
    public int Take => PageSize;
}