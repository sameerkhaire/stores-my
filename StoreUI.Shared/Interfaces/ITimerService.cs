namespace StoreUI.Pages.Interfaces;

/// <summary>
/// Abstraction for a lightweight timer scheduler that supports multiple periodic subscriptions.
/// </summary>
public interface ITimerService : IDisposable
{
    /// <summary>
    /// Subscribes an asynchronous callback to be executed periodically.
    /// </summary>
    /// <param name="interval">The period between callback invocations.</param>
    /// <param name="callback">The asynchronous callback to invoke.</param>
    /// <param name="fireImmediately">Whether to invoke the callback immediately upon subscription.</param>
    /// <returns>A unique identifier for the subscription that can be used to unsubscribe.</returns>
    /// <exception cref="ArgumentOutOfRangeException">Thrown when <paramref name="interval"/> is less than or equal to <see cref="TimeSpan.Zero"/>.</exception>
    /// <exception cref="ArgumentNullException">Thrown when <paramref name="callback"/> is null.</exception>
    Guid Subscribe(TimeSpan interval, Func<Task> callback, bool fireImmediately = false);

    /// <summary>
    /// Schedules a single one-shot asynchronous callback to run after the specified <paramref name="delay"/>.
    /// </summary>
    /// <param name="delay">The delay to wait before invoking the callback. Must be greater than <see cref="TimeSpan.Zero"/>.</param>
    /// <param name="callback">The asynchronous callback to invoke once after the delay.</param>
    /// <returns>A unique identifier for the scheduled callback that can be used to cancel it via <see cref="Unsubscribe"/>.</returns>
    /// <exception cref="ArgumentOutOfRangeException">Thrown when <paramref name="delay"/> is less than or equal to <see cref="TimeSpan.Zero"/>.</exception>
    /// <exception cref="ArgumentNullException">Thrown when <paramref name="callback"/> is null.</exception>
    Guid ScheduleOneShot(TimeSpan delay, Func<Task> callback);

    /// <summary>
    /// Schedules a single asynchronous callback to run at the specified absolute UTC time.
    /// </summary>
    /// <param name="dueUtc">The UTC time when the callback should be invoked.</param>
    /// <param name="callback">The asynchronous callback to invoke at the specified time.</param>
    /// <returns>A unique identifier for the scheduled callback that can be used to cancel it via <see cref="Unsubscribe"/>.</returns>
    /// <exception cref="ArgumentNullException">Thrown when <paramref name="callback"/> is null.</exception>
    Guid ScheduleAt(DateTimeOffset dueUtc, Func<Task> callback);

    /// <summary>
    /// Cancels a previously created subscription.
    /// </summary>
    /// <param name="id">The subscription identifier returned from <see cref="Subscribe"/>.</param>
    /// <returns>True if the subscription was found and removed; otherwise false.</returns>
    bool Unsubscribe(Guid id);

    /// <summary>
    /// Gets the number of active subscriptions.
    /// </summary>
    int Count { get; }
}