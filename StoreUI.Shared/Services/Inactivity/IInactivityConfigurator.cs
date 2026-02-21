namespace StoreUI.Pages.Services.Inactivity;

/// <summary>
/// Provides runtime configurator methods for the inactivity subsystem.
/// This interface intentionally separates mutation operations from the
/// read/observe surface so callers that only need to subscribe or observe
/// do not receive configuration methods.
/// </summary>
public interface IInactivityConfigurator
{
    /// <summary>
    /// Set a new inactivity timeout. Optionally resets the inactivity timer.
    /// Implementations should apply the value for subsequent timeout calculations.
    /// </summary>
    /// <param name="timeout">The new inactivity timeout interval.</param>
    /// <param name="resetTimer">If true, reset the last-activity timestamp to now.</param>
    void SetTimeout(TimeSpan timeout, bool resetTimer = true);
}