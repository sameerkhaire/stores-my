using Common.Utility.Models;
using StoreInterface.Models.Drawer;
using StoreInterface.Models.Event;

namespace StoreUI.Pages.Interfaces;

/// <summary>
/// Monitors event expiry based on the currently active drawer's event reference and raises a notification when the event expires.
/// </summary>
public interface IEventExpiryMonitor : IDisposable
{
    /// <summary>
    /// Gets the currently monitored <see cref="EventModel"/>, or <c>null</c> when not monitoring.
    /// </summary>
    EventModel? MonitoredEvent { get; }

    /// <summary>
    /// Gets a value indicating whether an event is currently being monitored.
    /// </summary>
    bool IsMonitoring { get; }
    
    /// <summary>
    /// Raised when the monitored event is determined to have expired.
    /// The event receives the expired <see cref="EventModel"/>.
    /// </summary>
    event Action<EventModel>? EventExpired;
    
    /// <summary>
    /// Raised when the monitored event reference changes.
    /// The event receives the new <see cref="EventModel"/>.
    /// </summary>
    event Action<EventModel?>? EventChanged;

    /// <summary>
    /// Start monitoring based on the provided event id or update the monitor if the event reference changed.
    /// </summary>
    /// <param name="currentDrawer">The current drawer model which may contain an event reference.</param>
    Task StartOrUpdateAsync(DrawerModel? currentDrawer);

    /// <summary>
    /// Refreshes the monitor by re-evaluating the currently active drawer.
    /// </summary>
    Task RefreshAsync();

    /// <summary>
    /// Confirms that the currently monitored event's expiry has been acknowledged and persists the confirmation
    /// into terminal configuration.
    /// </summary>
    /// <param name="info">A <see cref="DrawerEventInfoModel"/> containing the event id and confirmation flag to save.</param>
    /// <returns>
    /// <c>true</c> when the confirmation was successfully saved; otherwise <c>false</c>.
    /// </returns>
    Task<bool> ConfirmExpiryAsync(DrawerEventInfoModel info);
    
    /// <summary>
    /// Stops monitoring for the currently tracked event.
    /// </summary>
    /// <param name="silent">
    /// If <c>true</c>, stop monitoring without raising <see cref="EventChanged"/>.
    /// </param>
    void Stop(bool silent = false);
}