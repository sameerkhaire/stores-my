using Microsoft.AspNetCore.Components;
using StoreInterface.Models.Drawer;

namespace StoreUI.Pages.Pages.Drawer.ManageDrawers;

public partial class DrawerHistorySideDrawer : ComponentBase
{
    #region Parameters

    /// <summary>
    /// The drawer whose history should be displayed inside the side drawer.
    /// When not provided, a new empty <see cref="DrawerModel"/> is used as a safe default.
    /// </summary>
    [Parameter]
    public DrawerModel? Drawer { get; set; } = new DrawerModel();

    /// <summary>
    /// Flag indicating whether the side drawer is currently open (<c>true</c>) or closed (<c>false</c>).
    /// </summary>
    [Parameter]
    public bool Open { get; set; }

    /// <summary>
    /// Callback invoked when the open state changes. Parents should handle this to synchronize state.
    /// The callback receives the new open state as a <see cref="bool"/> (true = open, false = closed).
    /// </summary>
    [Parameter]
    public EventCallback<bool> OpenChanged { get; set; }

    #endregion

    /// <summary>
    /// Requests that the side drawer be closed by invoking the <see cref="OpenChanged"/> callback with <c>false</c>.
    /// </summary>
    private async Task Close()
    {
        if (OpenChanged.HasDelegate)
        {
            await OpenChanged.InvokeAsync(false);
        }
    }
}