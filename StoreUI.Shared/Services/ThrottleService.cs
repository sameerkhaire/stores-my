namespace StoreUI.Pages.Services;

public static class ThrottleService
{
    /// <summary>
    /// Executes tasks in parallel with throttling.
    /// </summary>
    /// <typeparam name="T">The return type of each task</typeparam>
    /// <param name="items">The input collection</param>
    /// <param name="maxDegreeOfParallelism">Maximum allowed parallel tasks</param>
    /// <param name="taskFactory">Factory function to create each task</param>
    /// <returns>List of results</returns>
    public static async Task<List<T>> RunThrottledAsync<T>(
        IEnumerable<T> items,
        int maxDegreeOfParallelism,
        Func<T, Task<T>> taskFactory)
    {
        var throttler = new SemaphoreSlim(maxDegreeOfParallelism);
        var tasks = new List<Task<T>>();

        foreach (var item in items)
        {
            await throttler.WaitAsync();

            tasks.Add(Task.Run(async () =>
            {
                try
                {
                    return await taskFactory(item);
                }
                finally
                {
                    throttler.Release();
                }
            }));
        }

        return (await Task.WhenAll(tasks)).ToList();
    }

    /// <summary>
    /// Executes tasks in parallel with throttling.
    /// </summary>
    /// <typeparam name="TInput">The type of input items</typeparam>
    /// <typeparam name="TResult">The type of results</typeparam>
    /// <param name="items">The input collection</param>
    /// <param name="maxDegreeOfParallelism">Maximum allowed parallel tasks</param>
    /// <param name="taskFactory">Factory function to create each task</param>
    /// <returns>List of results</returns>
    public static async Task<List<TResult>> RunThrottledAsync<TInput, TResult>(
        IEnumerable<TInput> items,
        int maxDegreeOfParallelism,
        Func<TInput, Task<TResult>> taskFactory)
    {
        var throttler = new SemaphoreSlim(maxDegreeOfParallelism);
        var tasks = new List<Task<TResult>>();

        foreach (var item in items)
        {
            await throttler.WaitAsync();

            tasks.Add(Task.Run(async () =>
            {
                try
                {
                    return await taskFactory(item);
                }
                finally
                {
                    throttler.Release();
                }
            }));
        }

        return (await Task.WhenAll(tasks)).ToList();
    }
}