using StoreInterface.Models.Drawer;

namespace StoreUI.Pages.Services.Drawer;

/// <summary>
/// Event arguments for drawer state changes.
/// </summary>
public class DrawerStateChangeArgs : EventArgs
{
    /// <summary>
    /// The previous drawer model prior to the state change, or <c>null</c> if none.
    /// </summary>
    public DrawerModel? Previous { get; init; }

    /// <summary>
    /// The current drawer model after the state change, or <c>null</c> if the drawer is closed.
    /// </summary>
    public DrawerModel? Current { get; init; }

    /// <summary>
    /// Returns <c>true</c> when the drawer is open.
    /// </summary>
    public bool IsOpen => Current?.Open ?? false;

    /// <summary>
    /// The reason for the drawer state change. Defaults to <see cref="DrawerStateChangeReason.ServerSync"/>.
    /// </summary>
    public DrawerStateChangeReason Reason { get; init; } = DrawerStateChangeReason.ServerSync;
}