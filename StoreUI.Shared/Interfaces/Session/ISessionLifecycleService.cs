namespace StoreUI.Pages.Interfaces.Session;

/// <summary>
/// Service responsible for managing the lifecycle of a user session.
/// Implementations should handle starting, refreshing and ending sessions,
/// including any required storage and navigation behavior.
/// </summary>
public interface ISessionLifecycleService
{
    /// <summary>
    /// Start or refresh a user session with the specified timeout.
    /// </summary>
    Task StartSessionAsync();

    /// <summary>
    /// End the current user session, optionally navigating to the login page.
    /// This should clear stored credentials and stop any session-related services.
    /// </summary>
    Task<bool> EndSessionAsync();

    Task EnsureSessionStartedAsync();

    /// <summary>
    /// Indicates whether all <see cref="ISessionInitializer"/> are currently active.
    /// </summary>
    bool IsSessionActive { get; }
}