using Common.Utility.Models.Drawer;
using StoreUI.Pages.Navigation;
using StoreUI.Pages.Navigation.State;

namespace StoreUI.Pages.Pages.Drawer.ManageDrawers;

/// <summary>
/// Captures transient UI/navigation state for the Manage Drawers page so it can be
/// preserved across workflow hops (e.g. navigating to Close Drawer and returning) or
/// page refreshes.
/// </summary>
/// <remarks>
/// Typical usage:
/// <code>
/// var state = new ManageDrawerPageState { DrawerId = id, CurrentPage = paginator.State.Page };
/// navigationState.SetState(state.PageKey, state);
/// // Later...
/// var restored = navigationState.GetState&lt;ManageDrawerPageState&gt;(state.PageKey);
/// </code>
/// </remarks>
public class ManageDrawerPageState : PageStateBase
{
    /// <summary>
    /// Unique logical key used by <see cref="NavigationState"/> to build its storage key.
    /// </summary>
    public override string PageKey => nameof(ManageDrawerPageState);

    /// <summary>
    /// Default route to navigate back to if no explicit return URL is provided.
    /// </summary>
    public override string? DefaultReturnUrl => Routes.Drawers.ManageDrawers;

    /// <summary>
    /// The currently focused drawer identifier (e.g. the drawer whose edit dialog is open).
    /// Empty string when no drawer is in focus.
    /// </summary>
    public string DrawerId { get; set; } = string.Empty;

    /// <summary>
    /// Current free‑text search term applied to the drawer list.
    /// </summary>
    public string Search { get; set; } = string.Empty;

    /// <summary>
    /// Snapshot of the applied filter state (dates, statuses, entity selections) for the drawer list.
    /// </summary>
    public DrawerFilterState DrawerFilterState { get; set; } = new();

    /// <summary>
    /// 1‑based index of the active page in the paginator.
    /// </summary>
    public int CurrentPage { get; set; } = 1;

    /// <summary>
    /// Mode in which the edit drawer dialog should be (re)opened when state is restored.
    /// <see cref="EditDrawerDialogMode.None"/> indicates no dialog should open.
    /// </summary>
    public EditDrawerDialogMode EditDrawerDialogMode { get; set; } = EditDrawerDialogMode.None;

    /// <summary>
    /// Resets all stored values back to their defaults so the instance behaves as a fresh state object.
    /// </summary>
    public void Clear()
    {
        DrawerId = string.Empty;
        Search = string.Empty;
        DrawerFilterState.Reset();
        CurrentPage = 1;
        EditDrawerDialogMode = EditDrawerDialogMode.None;
    }
}
