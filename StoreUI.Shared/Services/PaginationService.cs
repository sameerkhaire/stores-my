using StoresUI.Shared.Controllers.Pagination;
using StoreUI.Pages.Interfaces;

namespace StoreUI.Pages.Services;

/// <summary>
/// Default implementation of <see cref="IPaginationService"/> for constructing pagination controllers.
/// </summary>
public class PaginationService : IPaginationService
{
    /// <summary>
    /// Creates a new <see cref="PaginationController{T}"/> with the supplied fetch delegate and page size.
    /// </summary>
    /// <typeparam name="T">Type of items managed by the pagination controller.</typeparam>
    /// <param name="fetch">Delegate that retrieves a paginated result for a page request.</param>
    /// <param name="pageSize">Initial page size (defaults to 10).</param>
    /// <returns>A configured <see cref="PaginationController{T}"/>.</returns>
    public PaginationController<T> Create<T>(
        Func<PageRequest, Task<PaginatedResult<T>>> fetch,
        int pageSize = 10)
        => new(pageSize, fetch);
}