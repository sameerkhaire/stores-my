using System.ComponentModel.DataAnnotations;
using Microsoft.AspNetCore.Components;
using StoreInterface.Models.Drawer;

namespace StoreUI.Pages.Pages.Drawer.OtherDayDrawer;

public partial class DrawerHistoryPanel : ComponentBase
{
    #region Properties

    /// <summary>
    /// Gets or sets the date for which the drawer history is displayed.
    /// </summary>
    [Parameter, Required]
    public DateOnly HistoryDate { get; set; }

    /// <summary>
    /// Gets the name of the day of the week for the history date.
    /// </summary>
    private string HistoryDay => HistoryDate.DayOfWeek.ToString();

    [Parameter] public EventCallback<DateOnly> OnOpenNewDrawer { get; set; }

    /// <summary>
    /// Gets or sets the list of drawers for the specified history date.
    /// </summary>
    [Parameter]
    public List<DrawerModel> Drawers { get; set; } = [];

    /// <summary>
    /// Gets a value indicating whether there are any drawers for the specified date.
    /// </summary>
    private bool HasDrawers => Drawers.Count > 0;

    /// <summary>
    /// Event callback triggered when a drawer action (such as close or reopen) is performed.
    /// Passes the DrawerId as a string parameter.
    /// </summary>
    [Parameter]
    public EventCallback<string> OnDrawerAction { get; set; }

    #endregion

    #region commands

    /// <summary>
    /// Handles the click event to open a new drawer for the specified history date.
    /// Invokes the <see cref="OnOpenNewDrawer"/> callback if it has been set.
    /// </summary>
    private async Task OnOpenNewDrawerClicked()
    {
        if (OnOpenNewDrawer.HasDelegate)
        {
            await OnOpenNewDrawer.InvokeAsync(HistoryDate);
        }
    }

    #endregion
}