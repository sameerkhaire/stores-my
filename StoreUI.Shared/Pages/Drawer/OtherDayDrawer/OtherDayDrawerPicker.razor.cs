using Common.Utility.Comparers.Drawer;
using Common.Utility.Models.Drawer;
using EmbeddedApiInterface.Requests;
using Heron.MudCalendar;
using Microsoft.AspNetCore.Components;
using Microsoft.JSInterop;
using MudBlazor;
using StoreApi;
using StoreInterface.Enums;
using StoreInterface.Models.Drawer;
using StoresUI.Shared.Resources;
using StoresUI.Shared.Utils;
using StoreUI.Pages.Navigation;
using StoreUI.Pages.Pages.Base;
using StoreUI.Pages.Services;

namespace StoreUI.Pages.Pages.Drawer.OtherDayDrawer;

public partial class OtherDayDrawerPicker : AuthPageBase
{
    #region Fields

    /// <summary>
    /// Provides access to the application state.
    /// </summary>

    [Inject] public IBrowserViewportService? BrowserViewportService { get; set; }

    private readonly DrawerModelComparer _drawerModelComparer = new();

    #endregion

    #region Properties

    /// <summary>
    /// Gets today's date in the user's local time.
    /// </summary>
    private static DateTime UserToday => TerminalData.DataApi.StoreUser.TimeUtcUserToday();

    /// <summary>
    /// Gets or sets the list of calendar items representing drawers for the calendar UI.
    /// </summary>
    private List<CalendarItem> DrawersCalendarItems { get; set; } = [];

    /// <summary>
    /// Gets or sets the currently selected date range in the calendar.
    /// </summary>
    private DateRange? CurrentDateRange { get; set; }

    /// <summary>
    /// Stores drawers grouped by date for the current date range.
    /// </summary>
    private Dictionary<DateOnly, List<DrawerModel>> _currentDateRangeDrawers = [];

    /// <summary>
    /// Gets or sets the drawers grouped by date for the current date range.
    /// Updates the calendar items and UI when set.
    /// </summary>
    private Dictionary<DateOnly, List<DrawerModel>> CurrentDateRangeDrawers
    {
        get => _currentDateRangeDrawers;
        set
        {
            _currentDateRangeDrawers = value;
            UpdateDrawersCalendarItems();
            _ = InvokeAsync(StateHasChanged);
        }
    }

    private DateOnly? _selectedDateTime;

    /// <summary>
    /// Gets or sets the currently selected date in the calendar.
    /// Selecting the same date again will deselect it.
    /// </summary>
    private DateOnly? SelectedDate
    {
        get => _selectedDateTime;
        set
        {
            _selectedDateTime = _selectedDateTime == value ? null : value;
            _ = InvokeAsync(StateHasChanged);
        }
    }

    /// <summary>
    /// Gets the list of drawers for the currently selected date.
    /// </summary>
    private List<DrawerModel> DrawersForSelectedDate =>
        SelectedDate is null
            ? []
            : CurrentDateRangeDrawers.TryGetValue(SelectedDate.Value, out var drawers)
                ? drawers
                : [];

    private Breakpoint CurrentBreakPoint { get; set; } = Breakpoint.None;

    /// <summary>
    /// Gets a value indicating whether the drawer history panel should be shown.
    /// </summary>
    private bool ShowDrawerHistory => SelectedDate is not null;

    /// <summary>
    /// Determines whether to show compact cell content in the calendar UI,
    /// based on the current breakpoint and whether the drawer history panel is shown.
    /// </summary>
    private bool ShowCompactCellContent =>
        ShowDrawerHistory ? CurrentBreakPoint <= Breakpoint.Md : CurrentBreakPoint <= Breakpoint.Sm;

    /// <summary>
    /// Determines whether to show the quick add drawer button in the UI.
    /// The button is shown if the drawer history panel is not visible,
    /// or if the current breakpoint is larger than <see cref="Breakpoint.Sm"/>.
    /// </summary>
    private bool ShowQuickAddDrawerButton =>
        !ShowDrawerHistory || CurrentBreakPoint > Breakpoint.Sm;

    // Track last requested range to avoid stale fetches
    private DateRange? _pendingDateRange;

    private bool HasViewPermission => TerminalData.DataApi.StoreUser.HasAnyPermissions(Permission.DrawerViewOther);

    #endregion

    #region Commands

    protected override Task OnAuthenticatedInitializedAsync()
    {
        if (MainLayout != null)
        {
            MainLayout.AppBarTitle = Strings.Drawer;
        }

        return Task.CompletedTask;
    }

    /// <summary>
    /// Handles date selection from the calendar.
    /// </summary>
    /// <param name="dateTime">The selected date.</param>
    private void OnDateSelection(DateTime dateTime)
    {
        //Restricting user from selecting future date
        var tenantNow = TerminalData.DataApi.StoreUser.TimeUtcToUser(DateTime.UtcNow);
        if (dateTime.Date > tenantNow.Date)
            return;

        SelectedDate = DateOnly.FromDateTime(dateTime);
    }

    /// <summary>
    /// Handles changes to the selected date range and fetches drawers if in Existing mode.
    /// </summary>
    /// <param name="dateRange">The new date range.</param>
    private void DateRangeChanged(DateRange dateRange)
    {
        _pendingDateRange = dateRange;
        // Resetting the selected date when the date range changes
        SelectedDate = null;
        CurrentDateRange = dateRange;

        _ = ExecuteWhenReady(() => FetchDrawersForDateRange(dateRange));
    }

    /// <summary>
    /// This method is used to cancel the dialog.
    /// 
    /// This method will be called from the UI upon click of the 
    /// back arrow button before the title.
    /// </summary>
    private async Task Cancel()
    {
        await NavigateBack();
    }

    /// <summary>
    /// Handles actions on a drawer (such as re-opening).
    /// </summary>
    /// <param name="drawerId">The ID of the drawer to act on.</param>
    private async Task OnDrawerAction(string drawerId)
    {
        var drawer = CurrentDateRangeDrawers
            .SelectMany(entry => entry.Value)
            .FirstOrDefault(d => d.DrawerId == drawerId);

        if (drawer is null)
            return;

        if (drawer.CanClose())
        {
            CloseDrawerAsync(drawerId);
        }
        else if (drawer.CanReOpen())
        {
            await ReOpenDrawerAsync(drawerId);
        }
    }

    /// <summary>
    /// Handles the action of adding a new drawer from a calendar month cell.
    /// Opens the dialog to create a new drawer for the specified date.
    /// </summary>
    /// <param name="cell">The calendar cell containing the date to add a drawer for.</param>
    private void OnMonthCellAddAction(CalendarCell cell)
    {
        OpenNewOtherDayDrawer(DateOnly.FromDateTime(cell.Date));
    }

    private void OnBreakPointChanged(Breakpoint breakpoint)
    {
        CurrentBreakPoint = breakpoint;
        _ = InvokeAsync(StateHasChanged);
    }

    /// <summary>
    /// Closes the dialog.
    /// </summary>
    private async Task OnCancel()
    {
        await NavigateBack();
    }

    #endregion

    /// <summary>
    /// Opens the dialog for creating a new drawer for a specific date.
    /// </summary>
    /// <param name="date">The date for the new drawer.</param>
    private void OpenNewOtherDayDrawer(DateOnly date)
    {
        var dateTime = date.ToDateTime(TimeOnly.MinValue, DateTimeKind.Utc);
        string dateInMilliseconds = new DateTimeOffset(dateTime).ToUnixTimeMilliseconds().ToString();
        NavigationManager?.NavigateTo(Routes.GetRouteWithParam(Routes.Drawers.OpenNewDrawer, Strings.Date, dateInMilliseconds));
    }

    /// <summary>
    /// Fetches drawers from the API for the specified date range and updates the calendar.
    /// </summary>
    /// <param name="dateRange">The date range to fetch drawers for.</param>
    private async Task FetchDrawersForDateRange(DateRange dateRange)
    {
        if (!dateRange.Start.HasValue && !dateRange.End.HasValue)
            return;

        var startDateUser = dateRange.Start.HasValue ? DateOnly.FromDateTime(dateRange.Start.Value) : (DateOnly?)null;
        var endDateUser = dateRange.End.HasValue ? DateOnly.FromDateTime(dateRange.End.Value) : (DateOnly?)null;

        await IsBusyFor(async () =>
        {
            var standardPagedRequest = new StandardPagedRequest
            {
                Order = -1, // Fetching the latest drawer first
            };

            var allDrawers = await PagingService<DrawerModel>.FetchAllAsync(
                baseRequest: standardPagedRequest,
                call: async pagingRequest =>
                {
                    //Passing the terminal id for the non-browser devices.
                    //and user id for the browser.
                    var searchDrawerRequest = new DrawerSearchRequest
                    {
                        Offset = pagingRequest.Offset,
                        Limit = pagingRequest.Limit,
                        StartDate = startDateUser,
                        EndDate = endDateUser,
                        Order = pagingRequest.Order
                    };

                    return await TerminalData.DataApi.DrawerSearch(searchDrawerRequest);
                },
                errorHandler: async response =>
                {
                    await ShowDialog(title: Strings.DrawerError,
                        contentText: response.Error?.Message ?? string.Empty,
                        showNegativeButton: false,
                        positiveBtnText: Strings.Ok,
                        negativeBtnText: null);

                    return true;
                });
            CurrentDateRangeDrawers = allDrawers
                .GroupBy(drawer => drawer.DrawerDate)
                .ToDictionary(group => group.Key, group => group.ToList());
        });

    }

    /// <summary>
    /// Updates the calendar items based on the current drawers grouped by date.
    /// </summary>
    private void UpdateDrawersCalendarItems()
    {
        DrawersCalendarItems = [];
        DrawersCalendarItems = CurrentDateRangeDrawers
            .Select(item => new CalendarItem
            {
                AllDay = true,
                Start = item.Key.ToDateTime(TimeOnly.MinValue),
                Text = item.Value.Count.ToString()
            })
            .ToList();
    }

    /// <summary>
    /// Resets the calendar selection and drawer data.
    /// </summary>
    private void ResetCalender()
    {
        CurrentDateRangeDrawers = [];
        SelectedDate = null;
    }

    /// <summary>
    /// Resets the calendar and refetches drawers for the current date range.
    /// </summary>
    private async Task ResetAndReFetchCalender()
    {
        ResetCalender();
        if (CurrentDateRange is null) return;
        await FetchDrawersForDateRange(CurrentDateRange);
    }

    /// <summary>
    ///  Re-opens a closed drawer session by its ID.
    /// </summary>
    /// <param name="drawerId">The ID of the drawer to re-open.</param>
    private async Task ReOpenDrawerAsync(string drawerId)
    {

        await IsBusyFor(async () =>
        {
            var drawer = CurrentDateRangeDrawers
                .SelectMany(entry => entry.Value)
                .FirstOrDefault(d => d.DrawerId == drawerId);

            if (drawer is null)
            {
                await ShowDialog(title: Strings.ReOpenDrawerError,
                    contentText: Strings.DrawerNotFound,
                    showNegativeButton: false,
                    positiveBtnText: Strings.Ok,
                    negativeBtnText: null);
                return;
            }

            //Permission Check
            var tanentNow = TerminalData.DataApi.StoreUser.TimeUtcToUser(DateTime.UtcNow);
            var todayDrawer = drawer.DrawerDate == DateOnly.FromDateTime(tanentNow);

            var hasReOpenPermission = todayDrawer
                ? TerminalData.DataApi.StoreUser.HasAnyPermissions(Permission.DrawerReOpen)
                : TerminalData.DataApi.StoreUser.HasAnyPermissions(Permission.DrawerReOpenOther);

            if (!hasReOpenPermission)
            {
                await ShowDialog(title: Strings.PermissionDenied,
                    contentText: string.Format(Strings.DoNotHavePermission, "re-open drawer"),
                    showNegativeButton: false,
                    positiveBtnText: Strings.Ok,
                    negativeBtnText: null);
                return;
            }

            if (!drawer.CanReOpen())
            {
                await ShowDialog(title: Strings.ReOpenDrawerError,
                    contentText: Strings.CanNotReOpenDrawer,
                    showNegativeButton: false,
                    positiveBtnText: Strings.Ok,
                    negativeBtnText: null);
                return;
            }

            //Re-Open Drawer
            var request = new DrawerIdRequest
            {
                DrawerId = drawerId
            };
            var reOpenResponse = await TerminalData.DataApi.DrawerReOpen(request);

            if (reOpenResponse.IsError)
            {
                await ShowDialog(title: Strings.ReOpenDrawerError,
                    contentText: reOpenResponse.Error?.Message ?? string.Empty,
                    showNegativeButton: false,
                    positiveBtnText: Strings.Ok,
                    negativeBtnText: null);

                return;
            }

            if (reOpenResponse.Data is not null)
            {
                DrawerService?.ApplyServerState(reOpenResponse.Data);
            }
        });

        NavigationManager?.NavigateTo(Routes.NavRoutes.Home, false, true);
    }

    /// <summary>
    /// Opens a dialog to confirm closing the drawer.
    /// </summary>
    private void CloseDrawerAsync(string drawerId)
    {
        NavigationManager?.NavigateTo(Routes.Drawers.CloseDrawerById.Replace("{drawerId}", drawerId));
    }
}