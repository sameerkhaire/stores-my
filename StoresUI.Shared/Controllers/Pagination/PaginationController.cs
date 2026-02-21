using System.Collections.ObjectModel;

namespace StoresUI.Shared.Controllers.Pagination;

/// <summary>
/// Orchestrates asynchronous paginated data loading for a given item type.
/// </summary>
/// <typeparam name="T">The item type returned per page.</typeparam>
/// <param name="pageSize">Initial page size.</param>
/// <param name="fetch">
/// Delegate that, given a <see cref="PageRequest"/>, asynchronously returns a <see cref="PaginatedResult{T}"/>.
/// </param>
public sealed class PaginationController<T>(
    int pageSize,
    Func<PageRequest, Task<PaginatedResult<T>>> fetch) : IDisposable
{
    private readonly SemaphoreSlim _gate = new(1, 1);
    
    private bool _disposed;
    
    /// <summary>
    /// Gets the mutable pagination state (current page, size, totals).
    /// </summary>
    public PaginationState State { get; } = new(pageSize);

    /// <summary>
    /// Gets the items for the most recently loaded page.
    /// </summary>
    public IReadOnlyList<T> CurrentItems { get; private set; } = [];

    /// <summary>
    /// Indicates whether a load operation is currently in progress.
    /// </summary>
    public bool IsLoading { get; private set; }

    /// <summary>
    /// Raised after any successful state or data change (completion of a load or page navigation).
    /// </summary>
    public event Action? Changed;

    /// <summary>
    /// Loads (or reloads) the current page using the configured fetch delegate.
    /// </summary>
    public async Task LoadAsync()
    {
        await _gate.WaitAsync();
        try
        {
            IsLoading = true;
            var req = new PageRequest(State.Page, State.PageSize);
            var result = await fetch(req);
            State.SetTotal(result.TotalCount);
            CurrentItems = new ReadOnlyCollection<T>(result.Items.ToList());
        }
        finally
        {
            IsLoading = false;
            _gate.Release();
            Changed?.Invoke();
        }
    }
    
    /// <summary>
    /// Navigates to a specified page (if different) and loads its data.
    /// </summary>
    /// <param name="page">1-based page index.</param>
    public async Task GoToAsync(int page)
    {
        if (!State.SetPage(page)) return;
        await LoadAsync();
    }
    
    /// <summary>
    /// Reloads the current page.
    /// </summary>
    public async Task RefreshAsync() => await LoadAsync();

    /// <summary>
    /// Resets the current page to 1 and reloads data.
    /// </summary>
    public async Task ResetAndReloadAsync()
    {
        State.SetPage(1);
        await LoadAsync();
    }
    
    public void Dispose()
    {
        if (_disposed) return;
        _gate.Dispose();
        _disposed = true;
    }
}