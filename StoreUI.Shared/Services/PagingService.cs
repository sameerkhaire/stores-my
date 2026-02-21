using EmbeddedApiInterface.Requests;
using EmbeddedApiInterface.Service;

namespace StoreUI.Pages.Services;

/// <summary>
/// Provides a service to fetch all paged data of type <typeparamref name="T"/> using a standard paged request.
/// </summary>
/// <typeparam name="T">The type of data to fetch.</typeparam>
public static class PagingService<T>
{
    /// <summary>
    /// Asynchronously fetches all items across all pages using the provided paging function.
    /// </summary>
    /// <param name="baseRequest">The initial <see cref="StandardPagedRequest"/> specifying paging parameters.</param>
    /// <param name="call">
    /// A delegate that takes a <see cref="StandardPagedRequest"/> and returns a <see cref="Task{ResponseWrapper{List{T}}}"/>
    /// representing the API response for that page.
    /// </param>
    /// <param name="errorHandler">
    /// An optional delegate to handle errors in the API response. If provided and returns true, the paging loop will break.
    /// </param>
    /// <returns>
    /// A <see cref="Task{List{T}}"/> representing the asynchronous operation, containing all fetched items.
    /// </returns>
    public static async Task<List<T>> FetchAllAsync(
        StandardPagedRequest baseRequest,
        Func<StandardPagedRequest, Task<ResponseWrapper<List<T>>>> call,
        Func<ResponseWrapper<List<T>>, Task<bool>>? errorHandler = null)
    {
        var offset = baseRequest.Offset;
        const int limit = int.MaxValue;
        var hasMore = true;
        var allItems = new List<T>();

        while (hasMore)
        {
            var currentRequest = new StandardPagedRequest
            {
                Offset = offset,
                Limit = limit,
                Order = baseRequest.Order,
                SortBy = baseRequest.SortBy,
                ReturnCount = true,
                IncludeInactive = baseRequest.IncludeInactive
            };

            var response = await call(currentRequest);
            if (response.IsError)
            {
                if (errorHandler != null)
                {
                    // If true is returned, break out of the loop.
                    var shouldBreak = await errorHandler(response);
                    if (shouldBreak)
                        break;
                }
                else
                {
                    break;
                }
            }

            var items = response.Data?.ToList() ?? [];
            allItems.AddRange(items);

            if (items.Count < limit)
            {
                hasMore = false;
            }
            else
            {
                offset += limit;
            }
        }

        return allItems;
    }

    /// <summary>
    /// Asynchronously fetches a specific page of items using the provided paging function.
    /// </summary>
    /// <param name="pageNumber">
    /// The page number to fetch (1-based).
    /// </param>
    /// <param name="baseRequest">
    /// A base <see cref="StandardPagedRequest"/> containing common paging parameters.
    /// </param>
    /// <param name="call">
    /// A delegate that takes a <see cref="StandardPagedRequest"/> and returns a <see cref="Task{ResponseWrapper{List{T}}}"/>
    /// representing the API response.
    /// </param>
    /// <param name="errorHandler">
    /// An optional delegate to handle errors in the API response.
    /// </param>
    /// <returns>
    /// A <see cref="Task{List{T}}"/> representing the asynchronous operation, containing the items for the requested page.
    /// </returns>
    public static async Task<List<T>> FetchPageAsync(
        int pageNumber,
        StandardPagedRequest baseRequest,
        Func<StandardPagedRequest, Task<ResponseWrapper<List<T>>>> call,
        Func<ResponseWrapper<List<T>>, Task<bool>>? errorHandler = null)
    {
        var offset = (pageNumber - 1) * baseRequest.Limit;
        var currentRequest = new StandardPagedRequest
        {
            Offset = offset,
            Limit = baseRequest.Limit,
            Order = baseRequest.Order,
            SortBy = baseRequest.SortBy,
            ReturnCount = baseRequest.ReturnCount,
            IncludeInactive = baseRequest.IncludeInactive
        };

        var response = await call(currentRequest);

        if (response.IsError && errorHandler != null)
        {
            await errorHandler(response);
        }

        return response.Data?.ToList() ?? [];
    }
}