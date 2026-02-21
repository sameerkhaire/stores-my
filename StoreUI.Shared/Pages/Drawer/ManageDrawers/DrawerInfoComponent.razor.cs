using Microsoft.AspNetCore.Components;
using StoreApi;
using StoreInterface.Models.Drawer;

namespace StoreUI.Pages.Pages.Drawer.ManageDrawers;

public partial class DrawerInfoComponent : ComponentBase
{
    #region Private Fields

    /// <summary>
    /// Tracks whether the drawer history panel/section is currently expanded in the UI.
    /// </summary>
    private bool _isHistoryExpanded;

    #endregion
    
    #region Parameters

    /// <summary>
    /// The drawer whose metadata (open & close times, identifiers, etc.) is being displayed.
    /// </summary>
    [Parameter, EditorRequired] public DrawerModel Drawer { get; set; }

    #endregion

    #region Private Properties

    /// <summary>
    /// Gets the localized (tenant/user-time-zone) drawer open date/time value.
    /// </summary>
    private DateTime OpenDate => TerminalData.DataApi.StoreUser.TimeUtcToUser(Drawer.OpenDate);
    
    /// <summary>
    /// Gets the localized (tenant/user-time-zone) drawer close date/time value, or null if still open.
    /// </summary>
    private DateTime? CloseDate => Drawer.CloseDate.HasValue 
        ? TerminalData.DataApi.StoreUser.TimeUtcToUser(Drawer.CloseDate.Value) 
        : null;

    #endregion

    /// <summary>
    /// Toggles the expanded state of the drawer history region and requests a UI re-render.
    /// </summary>
    private async Task OnDrawerHistory()
    {
        _isHistoryExpanded = !_isHistoryExpanded;
        await InvokeAsync(StateHasChanged);
    }
}