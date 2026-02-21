using Heron.MudCalendar;
using Microsoft.AspNetCore.Components;

namespace StoreUI.Pages.Pages.Drawer.OtherDayDrawer;

/// <summary>
/// Represents a custom calendar component for selecting other days, extending <see cref="MudCalendar"/>.
/// </summary>
public partial class OtherDayCalendar : MudCalendar
{
    /// <summary>
    /// Event callback triggered when the add icon is clicked for a calendar cell.
    /// </summary>
    [Parameter]
    public EventCallback<CalendarCell> OnMonthAddAction { get; set; }

    /// <summary>
    /// Gets or sets a value indicating whether the add icon should be displayed on the calendar cells.
    /// </summary>
    [Parameter]
    public bool ShowAddIcon { get; set; } = true;

    /// <summary>
    /// Gets or sets the currently selected day in the calendar.
    /// SelectedDay is used to highlight a specific date in the calendar.
    /// </summary>
    [Parameter]
    public DateOnly? SelectedDay { get; set; }
    
    /// <summary>
    /// Gets or sets a value indicating whether the calendar cell content should be displayed in a compact format.
    /// </summary>
    [Parameter]
    public bool ShowCompactCellContent { get; set; }
    
    [Parameter]
    public EventCallback OnCalendarRendered { get; set; }

    protected override async Task OnAfterRenderAsync(bool firstRender)
    {
        await base.OnAfterRenderAsync(firstRender);
        if (firstRender)
        {
            if (OnCalendarRendered.HasDelegate)
            {
                await OnCalendarRendered.InvokeAsync();
            }
        }
    }

    /// <summary>
    /// Handles the click event on the add icon for a calendar cell.
    /// Invokes the <see cref="OnMonthAddAction"/> callback if it has been set.
    /// </summary>
    /// <param name="cell">The calendar cell associated with the add action.</param>
    private async Task OnAddIconClicked(CalendarCell cell)
    {
        if (OnMonthAddAction.HasDelegate)
        {
            await OnMonthAddAction.InvokeAsync(cell);
        }
    }
}