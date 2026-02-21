namespace StoreUI.Pages.Interfaces;

/// <summary>
/// Schedules async work to run once a readiness condition is met.
/// Thread-safe.
/// </summary>
public interface IDeferredWorkScheduler
{
    /// <summary>
    /// True when readiness has been signaled successfully.
    /// </summary>
    bool IsReady { get; }

    /// <summary>
    /// Task that completes when ready (or faults/cancels if failed/canceled).
    /// </summary>
    Task WhenReady { get; }

    /// <summary>
    /// Enqueue work to run after readiness. Runs immediately if already ready.
    /// </summary>
    Task Enqueue(Func<Task> work);

    /// <summary>
    /// Mark as ready and flush queued work.
    /// </summary>
    void SignalReady();

    /// <summary>
    /// Cancel readiness (drops queued work).
    /// </summary>
    void Cancel();

    /// <summary>
    /// Reset to initial state (clears queue & readiness).
    /// </summary>
    void Reset();
}