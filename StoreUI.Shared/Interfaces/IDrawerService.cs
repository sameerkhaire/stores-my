using StoreInterface.Models.Drawer;
using StoreUI.Pages.Services.Drawer;

namespace StoreUI.Pages.Interfaces;

/// <summary>
/// Provides access to the current drawer state and allows applying server-provided drawer state.
/// Also exposes an event to notify subscribers when the drawer state changes.
/// </summary>
public interface IDrawerService : IDisposable
{
    /// <summary>
    /// Gets the current drawer model, or <c>null</c> if no drawer is loaded.
    /// </summary>
    DrawerModel? CurrentDrawer { get; }

    /// <summary>
    /// Gets a value indicating whether the drawer is currently open.
    /// </summary>
    bool IsOpen { get; }

    /// <summary>
    /// Gets a value indicating whether the cash drawer is currently connected and available for use.
    /// </summary>
    bool IsCashDrawerConnected { get; }

    /// <summary>
    /// Gets the UTC time when the drawer state was last synchronized from the server, or <c>null</c>.
    /// </summary>
    DateTime? LastSync { get; }

    /// <summary>
    /// Occurs when the drawer state changes. The event args provide previous and current state.
    /// </summary>
    event Action<DrawerStateChangeArgs>? DrawerStateChanged;

    /// <summary>
    /// Occurs when the state of the printer changes. Used to track cash drawer connectivity.
    /// </summary>
    event EventHandler<PrinterStateEventArgs>? PrinterStateChanged;

    /// <summary>
    /// Applies the drawer state received from the server.
    /// Updates <see cref="CurrentDrawer"/> and raises <see cref="DrawerStateChanged"/> as needed.
    /// </summary>
    /// <param name="drawer">The drawer state to apply, or <c>null</c> to clear the state.</param>
    /// <param name="force">If true, forces applying the state even if it matches the current state.</param>
    /// <param name="reason">The reason for the state change. Defaults to <see cref="DrawerStateChangeReason.ServerSync"/>.</param>
    void ApplyServerState(
        DrawerModel? drawer,
        bool force = false,
        DrawerStateChangeReason reason = DrawerStateChangeReason.ServerSync);

    /// <summary>
    /// Synchronizes the local drawer state with the server.
    /// </summary>
    /// <param name="force">
    /// If true, forces applying the state even if it is considered equal to the current state.
    /// </param>
    Task SyncDrawer(bool force = false);

    /// <summary>
    /// Ensures the local drawer state is synchronized with the server.
    /// </summary>
    /// <remarks>
    /// Checks if the <see cref="LastSync"/> has value.
    /// </remarks>
    Task EnsureSyncedAsync();

    /// <summary>
    /// Clears the current drawer state.
    /// </summary>
    /// <param name="reason">
    /// The reason for clearing the drawer state. Defaults to <see cref="DrawerStateChangeReason.ServerSync"/>.
    /// </param>
    void Clear(DrawerStateChangeReason reason = DrawerStateChangeReason.ServerSync);

    /// <summary>
    /// Opens the connected cash drawer hardware.
    /// </summary>
    void OpenCashDrawerHardware();
}