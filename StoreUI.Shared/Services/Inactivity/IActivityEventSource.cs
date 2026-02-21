using Microsoft.JSInterop;

namespace StoreUI.Pages.Services.Inactivity;

/// <summary>
/// Defines a pluggable source of activity events for the inactivity subsystem.
/// </summary>
public interface IActivityEventSource
{
    /// <summary>
    /// Raised when activity is observed by the underlying event source.
    /// Consumers (the InactivityService) subscribe to this event to reset timers.
    /// </summary>
    event Action? Activity;

    /// <summary>
    /// Initialize the event source with the provided options.
    /// </summary>
    /// <param name="options">Configuration used to initialize the event source.</param>
    Task InitializeAsync(InactivityOptions options);

    /// <summary>
    /// Begin listening for activity events. Called when the inactivity tracking is started.
    /// </summary>
    /// <returns>
    /// <c>True</c> if the event source was successfully started; <c>false</c> otherwise.
    /// </returns>
    Task<bool> StartAsync();

    /// <summary>
    /// Stop listening for activity events and release any runtime resources used while started.
    /// </summary>
    Task StopAsync();
}