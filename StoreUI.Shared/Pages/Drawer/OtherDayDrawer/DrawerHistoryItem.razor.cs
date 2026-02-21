using System.ComponentModel.DataAnnotations;
using Microsoft.AspNetCore.Components;
using Microsoft.AspNetCore.Components.Web;
using Nextended.Core.Extensions;
using StoreApi;
using StoreInterface.Models.Drawer;
using StoresUI.Shared.Resources;

namespace StoreUI.Pages.Pages.Drawer.OtherDayDrawer;

public partial class DrawerHistoryItem : ComponentBase
{
    #region Properties

    /// <summary>
    /// Gets or sets the drawer item to display in the history list.
    /// </summary>
    [Parameter, Required]
    public DrawerModel? DrawerItem { get; set; }

    /// <summary>
    /// Event callback triggered when a drawer action (close/reopen) is performed.
    /// Passes the DrawerId as a string parameter.
    /// </summary>
    [Parameter]
    public EventCallback<string> OnDrawerAction { get; set; }

    /// <summary>
    /// Gets the open date of the drawer converted to the user's local time, or null if unavailable.
    /// </summary>
    private DateTime? OpenDateUser =>
        DrawerItem is null
            ? null
            : DrawerItem.OpenDate.Kind != DateTimeKind.Local
                ? TerminalData.DataApi.StoreUser.TimeUtcToUser(DrawerItem.OpenDate)
                : DrawerItem.OpenDate;

    /// <summary>
    /// Gets the Drawer date of the drawer converted to the user's local time, or null if unavailable.
    /// </summary>
    private DateOnly? DrawerDateUser => DrawerItem?.DrawerDate;

    /// <summary>
    /// Gets the close date of the drawer in the user's local time, or null if not closed.
    /// </summary>
private DateTime? CloseDateUser =>
    DrawerItem?.CloseDate is null
        ? null
        : DrawerItem.CloseDate.Value.Kind != DateTimeKind.Local
            ? TerminalData.DataApi.StoreUser.TimeUtcToUser(DrawerItem.CloseDate.Value)
            : DrawerItem.CloseDate;

    /// <summary>
    /// Indicates whether the drawer has a close date.
    /// </summary>
    private bool ShowCloseDate => DrawerItem?.CloseDate.HasValue ?? false;

    /// <summary>
    /// Indicates whether the drawer has a close amount.
    /// </summary>
    private bool ShowCloseAmount => DrawerItem?.CloseAmount.HasValue ?? false;

    /// <summary>
    /// Indicates whether the drawer item has event.
    /// </summary>
    private bool HasEvent => !string.IsNullOrWhiteSpace(DrawerItem?.EventName) &&
                             !string.IsNullOrWhiteSpace(DrawerItem?.EventId);

    /// <summary>
    /// Indicates whether the drawer item has location.
    /// </summary>
    private bool HasLocation => !string.IsNullOrWhiteSpace(DrawerItem?.LocationId) &&
                                !string.IsNullOrWhiteSpace(DrawerItem?.LocationName);


    /// <summary>
    /// Gets the appropriate action button text based on the drawer's state.
    /// </summary>
    private string ActionButtonText =>
        DrawerItem is null ? string.Empty
        : DrawerItem.CloseAmount.HasValue ? Strings.ReOpenDrawer
        : DrawerItem.Open ? Strings.CloseDrawer
        : string.Empty;

    #endregion

    #region Commands

    /// <summary>
    /// Handles the action button click event and invokes the <see cref="OnDrawerAction"/> callback with the DrawerId.
    /// </summary>
    /// <param name="arg">The mouse event arguments.</param>
    private void OnAction(MouseEventArgs arg)
    {
        if (OnDrawerAction.HasDelegate && DrawerItem is not null)
        {
            OnDrawerAction.InvokeAsync(DrawerItem.DrawerId);
        }
    }

    #endregion
}