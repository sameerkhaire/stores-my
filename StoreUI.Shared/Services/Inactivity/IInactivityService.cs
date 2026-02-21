namespace StoreUI.Pages.Services.Inactivity;

/// <summary>
/// Read-only surface for the inactivity subsystem.
/// </summary>
public interface IInactivityService
{
    /// <summary>
    /// Raised whenever user activity is observed (mouse/keyboard/touch/etc.).
    /// Subscribers can use this to update UI or cancel pending warnings.
    /// </summary>
    event Action? Activity;

    /// <summary>
    /// Raised once when the warning threshold is reached. The provided
    /// <see cref="TimeSpan"/> represents the remaining time until timeout.
    /// </summary>
    event Action<TimeSpan>? Warning;

    /// <summary>
    /// Raised when the inactivity timeout has been reached.
    /// </summary>
    event Action? Timeout;

    /// <summary>
    /// True if the inactivity tracker is currently running.
    /// </summary>
    bool IsRunning { get; }

    /// <summary>
    /// Remaining time until timeout from now. Returns <see cref="TimeSpan.Zero"/>
    /// when the timeout has already been reached.
    /// </summary>
    TimeSpan Remaining { get; }

    /// <summary>
    /// Start the inactivity tracker. Does nothing if already running.
    /// </summary>
    Task StartAsync();

    /// <summary>
    /// Stop the inactivity tracker. Does nothing if already stopped.
    /// </summary>
    Task StopAsync();

    /// <summary>
    /// Reset the inactivity timer as if a new activity was observed now.
    /// </summary>
    void Reset();
}