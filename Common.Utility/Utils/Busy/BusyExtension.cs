namespace Common.Utility.Utils.Busy;

/// <summary>
/// Provides helpers to execute asynchronous operations while marking a BusyState as busy for their duration.
/// </summary>
public static class BusyExtension
{
    /// <summary>
    /// Executes the specified asynchronous action while the given BusyState is marked as busy.
    /// The busy flag is cleared in a finally block. Exceptions are propagated.
    /// </summary>
    /// <param name="busy">The BusyState instance to update.</param>
    /// <param name="action">The asynchronous action to execute.</param>
    /// <returns>A task that completes when the action finishes.</returns>
    public static async Task IsBusyFor(BusyState? busy, Func<Task> action)
    {
        busy?.Enter();
        try
        {
            await action();
        }
        finally
        {
            busy?.Exit();
        }
    }

    /// <summary>
    /// Executes the specified asynchronous function while the given BusyState is marked as busy,
    /// returning the function's result. The busy flag is cleared in a finally block. Exceptions are propagated.
    /// </summary>
    /// <typeparam name="T">The result type.</typeparam>
    /// <param name="busy">The BusyState instance to update.</param>
    /// <param name="func">The asynchronous function to execute.</param>
    /// <returns>A task that completes with the function's result.</returns>
    public static async Task<T> IsBusyFor<T>(BusyState? busy, Func<Task<T>> func)
    {
        busy?.Enter();
        try
        {
            return await func();
        }
        finally
        {
            busy?.Exit();
        }
    }
}