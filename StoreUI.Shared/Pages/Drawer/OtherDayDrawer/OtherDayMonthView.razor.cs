using Heron.MudCalendar;
using Microsoft.AspNetCore.Components;
using MudBlazor;
using MudBlazor.Utilities;

namespace StoreUI.Pages.Pages.Drawer.OtherDayDrawer;

public partial class OtherDayMonthView : MonthView
{
    /// <summary>
    /// Event callback triggered when the add action is invoked for a <see cref="CalendarCell"/>.
    /// </summary>
    [Parameter]
    public EventCallback<CalendarCell> OnAddAction { get; set; }

    /// <summary>
    /// Determines whether the add icon should be displayed.
    /// </summary>
    private bool ShowAddIcon => Calendar is OtherDayCalendar { ShowAddIcon: true };

    protected override string DayClassname(CalendarCell calendarCell)
    {
        var cssString = base.DayClassname(calendarCell);
        var cssBuilder = new CssBuilder(cssString);
        cssBuilder = cssBuilder.AddClass("mud-cal-month-outside", calendarCell.Date > DateTime.Today.Date);
        return cssBuilder.Build();
    }

    protected override string DayStyle(CalendarCell calendarCell, int index)
    {
        var styleString = base.DayStyle(calendarCell, index);
        var styleBuilder = new StyleBuilder(styleString, string.Empty);

        // Check if the cell's date matches the SelectedDay
        if (Calendar is OtherDayCalendar { SelectedDay: not null } customCalendar &&
            calendarCell.Date.Date == customCalendar.SelectedDay.Value.ToDateTime(TimeOnly.MinValue))
        {
            styleBuilder = styleBuilder.AddStyle("border",
                $"2px solid var(--mud-palette-{Calendar.Color.ToDescriptionString()})");
        }

        return styleBuilder.Build();
    }

    protected override RenderFragment RenderDayTitle(int day)
    {
        if (Calendar is OtherDayCalendar { ShowCompactCellContent: true })
        {
            return builder => builder.AddContent(1, Cells[day].Date.ToString("ddd"));
        }

        return builder => builder.AddContent(1, Cells[day].Date.ToString("dddd"));
    }

    private async Task OnAddIconClicked(CalendarCell cell)
    {
        if (OnAddAction.HasDelegate)
        {
            await OnAddAction.InvokeAsync(cell);
        }
    }
}