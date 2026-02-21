using System.Collections.Concurrent;
using StoreUI.Pages.Interfaces;

namespace StoreUI.Pages.Services.Deferred;

/// <summary>
/// Default implementation of <see cref="IDeferredWorkScheduler"/> using a FIFO queue.
/// Enqueues asynchronous work and flushes it when <see cref="SignalReady"/> is called.
/// </summary>
public sealed class DeferredWorkScheduler : IDeferredWorkScheduler
{
    private readonly ConcurrentQueue<Func<Task>> _queue = new();
    private TaskCompletionSource<bool> _readyTcs = NewTcs();
    private volatile int _state; // 0 = not ready, 1 = ready, 2 = canceled

    /// <summary>
    /// Gets a value indicating whether the scheduler has been signaled ready.
    /// </summary>
    public bool IsReady => _readyTcs.Task.IsCompletedSuccessfully;

    /// <summary>
    /// Task that completes when the scheduler is signaled ready or canceled.
    /// Await this to run logic that depends on readiness.
    /// </summary>
    public Task WhenReady => _readyTcs.Task;

    /// <summary>
    /// Enqueues an asynchronous work item to be executed when the scheduler is ready.
    /// If the scheduler is already ready the work will be executed immediately.
    /// </summary>
    /// <param name="work">The asynchronous work to run. If null, the method returns immediately.</param>
    /// <returns>A task that completes when the enqueue operation (or immediate execution) finishes.</returns>
    public async Task Enqueue(Func<Task> work)
    {
        if (work == null)
            return;

        if (IsReady)
        {
            await SafeRun(work);
            return;
        }

        _queue.Enqueue(work);
        
        if (IsReady && _queue.TryDequeue(out var late))
            await SafeRun(late);
    }

    /// <summary>
    /// Signals that the scheduler is ready and begins flushing queued work items.
    /// Subsequent enqueued items may run immediately.
    /// </summary>
    public void SignalReady()
    {
        if (IsReady) 
            return;
        
        if (Interlocked.CompareExchange(ref _state, 1, 0) != 0) 
            return;
        
        _readyTcs.TrySetResult(true);
        _ = FlushAsync();
    }

    /// <summary>
    /// Cancels the scheduler, marking the ready task as canceled and dropping any queued work.
    /// </summary>
    public void Cancel()
    {
        if (Interlocked.Exchange(ref _state, 2) == 2) 
            return;
        
        _readyTcs.TrySetCanceled();
        while (_queue.TryDequeue(out _))
        {
        }
    }

    /// <summary>
    /// Resets the scheduler to the initial state, cancelling existing waiters and clearing the queue.
    /// </summary>
    public void Reset()
    {
        _state = 0;
        _readyTcs.TrySetCanceled(); // complete old waiters
        while (_queue.TryDequeue(out _))
        {
        }

        _readyTcs = NewTcs();
    }

    /// <summary>
    /// Creates a new <see cref="TaskCompletionSource{TResult}"/> configured to run continuations asynchronously.
    /// </summary>
    private static TaskCompletionSource<bool> NewTcs() =>
        new(TaskCreationOptions.RunContinuationsAsynchronously);

    /// <summary>
    /// Flushes the internal queue by running each queued work item sequentially.
    /// Exceptions from individual work items are swallowed to avoid aborting flush.
    /// </summary>
    private async Task FlushAsync()
    {
        while (_queue.TryDequeue(out var work))
            await SafeRun(work);
    }

    /// <summary>
    /// Executes a work delegate and suppresses any exceptions thrown by it.
    /// </summary>
    /// <param name="work">The work to execute.</param>
    private static async Task SafeRun(Func<Task> work)
    {
        try
        {
            await work();
        }
        catch
        {
            /*ignore*/
        }
    }
}