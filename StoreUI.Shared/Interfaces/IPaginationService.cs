using StoresUI.Shared.Controllers.Pagination;

namespace StoreUI.Pages.Interfaces;

/// <summary>
/// Defines a factory for creating pagination controllers.
/// </summary>
public interface IPaginationService
{
    /// <summary>
    /// Creates a new pagination controller with the given fetch delegate and optional page size.
    /// </summary>
    /// <typeparam name="T">Type of items to paginate.</typeparam>
    /// <param name="fetch">Delegate that fetches a <see cref="PaginatedResult{T}"/> for a <see cref="PageRequest"/>.</param>
    /// <param name="pageSize">Desired page size; defaults to 10.</param>
    /// <returns>A configured <see cref="PaginationController{T}"/> instance.</returns>
    PaginationController<T> Create<T>(
        Func<PageRequest, Task<PaginatedResult<T>>> fetch,
        int pageSize = 10);
}