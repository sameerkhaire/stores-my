using Common.Utility.Models.Drawer;
using Common.Utility.Models.ScreenLayoutModels;
using Microsoft.AspNetCore.Components;
using MudBlazor;
using Nextended.Core.DeepClone;
using Nextended.Core.Extensions;
using StoreApi;
using StoreInterface.Enums;
using StoreInterface.Models.Drawer;
using StoreInterface.Models.Location;
using StoresUI.Shared.Controllers.Pagination;
using StoresUI.Shared.Resources;
using StoreUI.Pages.Interfaces;
using StoreUI.Pages.Navigation;
using StoreUI.Pages.Pages.Base;

namespace StoreUI.Pages.Pages.Drawer.ManageDrawers;

public partial class ManageDrawers : AuthPageBase
{
    #region Private Fields

    /// <summary>
    /// What is this param:
    ///  Internal flag indicating whether a search operation is currently in progress.
    ///  
    /// What is use of this param:
    ///  Prevents re-entrant search requests and can be bound in the UI to show a loader or disable inputs.
    ///  
    /// Where it is being used:
    ///  Toggled in OnSearch (set true before executing search, false in finally block); may be referenced 
    ///  in the .razor markup to control visual state.
    /// </summary>
    private bool _isSearching;

    /// <summary>
    /// What is this param:
    ///  Injected pagination service abstraction for creating pagination controllers.
    ///  
    /// What is use of this param:
    ///  Used to instantiate a PaginationController&lt;DrawerModel&gt; with a fetch delegate supplying
    ///  drawer data.
    ///  
    /// Where it is being used:
    ///  Consumed in OnAuthenticatedInitializedAsync to create the _paginator instance.
    /// </summary>
    [Inject] private IPaginationService? PaginationService { get; set; }

    /// <summary>
    /// What is this param:
    ///  Page-scoped pagination controller managing paging state and asynchronous loading of drawer data.
    ///  
    /// What is use of this param:
    ///  Loads, refreshes, resets, and navigates pages; provides CurrentItems for UI binding; raises Changed
    ///  events for re-render.
    ///  
    /// Where it is being used:
    ///  Initialized in OnAuthenticatedInitializedAsync; event subscribed/unsubscribed in RegisterEvents/UnregisterEvents;
    ///  accessed by Drawers, TotalPages, CurrentPage properties; manipulated in OnSearch, OnEdit, OnPageChanged,
    ///  OnClickOfApplyFilter, OnClickOfFilterReset, and initially loaded via LoadAsync; FetchAsync is its data source.
    /// </summary>
    private PaginationController<DrawerModel>? _paginator;

    /// <summary>
    /// What is this param:
    ///  The current free‑text search string entered by the user.
    ///  
    /// What is use of this param:
    ///  Passed into DrawersApi.GetDrawersListRequest to filter drawers server-side by text.
    ///  
    /// Where it is being used:
    ///  Updated in OnSearch; read in FetchAsync when constructing the paged request.
    /// </summary>
    private string _searchInput = string.Empty;

    /// <summary>
    /// Supresses the initial search trigger.
    /// </summary>
    private bool _supressInitialSearch = false;

    /// <summary>
    /// What is this param:
    ///  The mutable, in-progress filter state representing the user's current selections in the filter UI.
    ///  
    /// What is use of this param:
    ///  Applied to drawer search requests (via UpdateDrawerListRequestWithFilters) to constrain results by date,
    ///  status, user, terminal, etc.
    ///  
    /// Where it is being used:
    ///  Read in FetchAsync; replaced in OnClickOfApplyFilter and OnClickOfFilterClose; reset in OnClickOfFilterReset.
    /// </summary>
	private DrawerFilterState _drawerfilters = new();

    /// <summary>
    /// What is this param:
    ///  A snapshot of the last successfully applied (committed) filter state.
    ///  
    /// What is use of this param:
    ///  Enables comparison to avoid unnecessary reloads, restores selections when closing filter without applying,
    ///  and serves as the authoritative applied filter baseline.
    ///  
    /// Where it is being used:
    ///  Compared in OnClickOfApplyFilter and OnClickOfFilterReset; cloned/assigned in OnClickOfApplyFilter; used
    ///  in OnClickOfFilterClose and the ResetSelected* helper methods to reconstruct selected lookup collections.
    /// </summary>
    private DrawerFilterState appliedFilters = new();

    /// <summary>
    /// Provides access to drawer-related lookup data (terminals, locations, events, users) and
    /// helper methods to build and execute drawer list search requests for this page.
    /// </summary>
    /// <remarks>
    /// What is this param:
    /// A concrete, page-scoped instance of <see cref="DrawerApi"/> (not injected) encapsulating
    /// drawer search request construction plus cached lookup & selection collections.
    ///
    /// What is use of this param:
    ///  - Loads and caches reference data (TerminalList, LocationList, EventList, UserList).
    ///  - Maintains selected filter lists (SelectedTerminalList, SelectedLocationList, SelectedEventList, SelectedUserList, SelectedDrawerStatusList).
    ///  - Builds base and filter-enriched drawer search requests via
    ///    <see cref="DrawerApi.GetDrawersListRequest(PageRequest, string)"/> and
    ///    <see cref="DrawerApi.UpdateDrawerListRequestWithFilters(DrawerSearchRequest, DrawerFilterState?)"/>.
    ///  - Executes drawer list retrieval through <see cref="DrawerApi.GetDrawersList(DrawerSearchRequest)"/>.
    ///
    /// Where it is being used:
    ///  - Initialized and its lookup data populated in <c>OnAuthenticatedInitializedAsync</c>.
    ///  - Consumed in <c>FetchAsync</c> to compose and execute paginated drawer queries with search and filters.
    ///  - Accessed in filter workflow methods:
    ///      <c>OnClickOfFilterClose</c>, <c>OnClickOfApplyFilter</c>, <c>OnClickOfFilterReset</c>
    ///      and the reset helpers (<c>ResetSelectedTerminals</c>, <c>ResetSelectedLocations</c>,
    ///      <c>ResetSelectedEvents</c>, <c>ResetSelectedUsers</c>) to synchronize UI selections with request state.
    ///  - Provides selected status list assignment in <c>OnClickOfFilterClose</c>.
    /// </remarks>
	private readonly DrawerApi DrawersApi = new();

    private bool _isDrawerHistoryOpen = false;

    #endregion

    #region Properties

    /// <summary>
    /// Gets the current page of drawer items loaded by the paginator.
    /// Returns an empty collection if the paginator is not initialized.
    /// </summary>
    private IReadOnlyList<DrawerModel> Drawers => _paginator?.CurrentItems ?? [];

    /// <summary>
    /// Gets the total number of pages available according to the paginator state.
    /// </summary>
	private int TotalPages => _paginator?.State.TotalPages ?? 1;

    /// <summary>
    /// Gets the currently selected page index (1-based) in the paginator state.
    /// </summary>
	private int CurrentPage => _paginator?.State.Page ?? 1;

    /// <summary>
    /// The drawer currently displayed in the drawer-history side panel (if any).
    /// </summary>
    private DrawerModel? CurrentViewedDrawer { get; set; } = null;

    #endregion

    protected override void OnInitialized()
    {
        base.OnInitialized();

        // setup pagination
        _paginator = PaginationService?.Create(FetchAsync, pageSize: 10);
    }

    /// <summary>
    /// Use: Performs page-scoped asynchronous initialization after the user has been authenticated
    ///       and store context is ready. Creates the pagination controller, loads all lookup
    ///       reference data (terminals, locations, events, users) and triggers the initial
    ///       drawers page load.
    /// From where it is being called: Invoked by the authentication lifecycle in
    ///       <see cref="AuthPageBase"/> after successful authentication and store initialization.
    ///       This override supplies the page-specific initialization logic for ManageDrawers.
    /// Return Type: Asynchronous <see cref="Task"/> that completes when initialization work finishes.
    /// </summary>
    protected override async Task OnAuthenticatedInitializedAsync()
    {

        // Load all lookup data in parallel:
        var terminalTask = DrawersApi.GetAllTerminalData(DrawersApi.GetTerminalListRequest());
        var locationTask = DrawersApi.GetAllLocationTree(DrawersApi.GetLocationTreeRequest());
        var evetnTask = DrawersApi.GetAllEvents(DrawersApi.GetEventListRequest());
        var userTask = DrawersApi.GetAllUsers(DrawersApi.GetUserListRequest());

        await Task.WhenAll(terminalTask, locationTask, evetnTask, userTask);

        await LoadSavedStateIfAny();
    }

    /// <summary>
    /// Use: Subscribes to runtime events required for this page—currently the paginator's
    ///      Changed event—to trigger UI re-rendering when page data updates.
    /// From where it is being called: Called by the base page lifecycle (StorePageBase/AuthPageBase)
    ///      during component/event registration phase.
    /// (No parameters)
    /// (No return value - void)
    /// </summary>
    protected override void RegisterEvents()
    {
        base.RegisterEvents();
        if (_paginator != null)
        {
            _paginator.Changed += StateHasChanged;
        }
    }

    /// <summary>
    /// Use: Cleans up event subscriptions established in <see cref="RegisterEvents"/> to prevent
    ///      memory leaks and unintended callbacks after disposal.
    /// From where it is being called: Called by the base class disposal/unregistration lifecycle
    ///      when the component is being torn down.
    /// (No parameters)
    /// (No return value - void)
    /// </summary>
    protected override void UnregisterEvents()
    {
        base.UnregisterEvents();
        if (_paginator != null)
        {
            _paginator.Changed -= StateHasChanged;
        }
    }

    /// <summary>
    /// Use: Retrieves a single page of drawer data based on the supplied paging request,
    ///      applying current search text and filter state, handling API errors by showing
    ///      a dialog, and wrapping the result into a <see cref="PaginatedResult{DrawerModel}"/>.
    /// From where it is being called: Invoked by the <see cref="PaginationController{T}"/> as
    ///      its configured fetch delegate during initial load, page changes, refresh, search,
    ///      and filter (apply/reset) operations.
    /// </summary>
    /// <param name="req">Paging request containing page number and size used to build the API request.</param>
    /// Return Type: Returns a <see cref="Task{TResult}"/> producing a <see cref="PaginatedResult{DrawerModel}"/>
    ///              that the pagination controller consumes to update its state.
    private async Task<PaginatedResult<DrawerModel>> FetchAsync(PageRequest req)
    {
        return await IsBusyFor(async () =>
        {
            var request = DrawersApi.UpdateDrawerListRequestWithFilters(DrawerApi.GetDrawersListRequest(req, _searchInput), _drawerfilters);
            var drawersListResponse = await DrawersApi.GetDrawersList(request);
            if (drawersListResponse.Item3.IsNullOrEmpty())
            {
                var items = drawersListResponse.Item1 ?? [];
                // Determine total count:
                var total = drawersListResponse.Item2 is > 0
                    ? drawersListResponse.Item2
                    : items.Count;
                return PaginatedResult<DrawerModel>.Create(items, total, req.PageNumber, req.PageSize);
            }
            else
            {
                //show dialog
                await ShowDialog(title: Strings.Error,
                    contentText: drawersListResponse.Item3,
                    showNegativeButton: false,
                    positiveBtnText: Strings.Ok,
                    negativeBtnText: null);

                // Graceful empty result
                return PaginatedResult<DrawerModel>.Create([], 0, req.PageNumber, req.PageSize);
            }
        });
    }

    /// <summary>
    /// Use: Updates the current free-text search string and triggers a paginator reset/reload
    ///      (returning to the first page) to reflect the new query while preventing overlapping searches.
    /// From where it is being called: Bound from the UI search input component (e.g., search box,
    ///      debounce handler, or button action) to initiate a new filtered data load.
    /// </summary>
    /// <param name="search">The user-entered free-text search value applied to drawer retrieval.</param>
    /// Return Type: Asynchronous <see cref="Task"/> completing when the paginator reload finishes (if initialized).
    private async Task OnSearch(string search)
    {
        if (_supressInitialSearch)
        {
            _supressInitialSearch = false;
            return;
        }

        try
        {
            _isSearching = true;
            _searchInput = search;
            if (_paginator != null)
                await _paginator.ResetAndReloadAsync();
        }
        finally
        {
            _isSearching = false;
        }
    }

    /// <summary>
    /// Opens the edit/view dialog for the provided drawer.
    /// When the dialog returns a non-canceled result the paginator is refreshed.
    /// </summary>
    /// <param name="drawerModel">The drawer to edit or view.</param>
    /// <param name="mode">The dialog mode (View or Edit).</param>
	private async Task OnEdit(DrawerModel drawerModel, EditDrawerDialogMode mode)
    {
        if (DialogService is null)
            return;

        var parameters = new DialogParameters<EditDrawerDialog>
        {
            { dialog => dialog.Drawer, drawerModel },
            { dialog => dialog.Mode, mode },
        };

        var dialog = await DialogService.ShowAsync<EditDrawerDialog>(
            title: null,
            parameters: parameters,
            options: EditDrawerDialog.DefaultDialogOptions());

        var result = await dialog.Result;

        // Result canceled - do nothing
        if (result is { Canceled: true })
            return;

        // If data exists, handle intent
        if (result?.Data is Dictionary<string, string> data)
        {
            if (data.TryGetValue("intent", out var intent) && intent == "closeDrawer")
            {
                var drawerId = data.TryGetValue("drawerId", out var did)
                    ? did
                    : drawerModel.DrawerId;

                var modeStr = data.TryGetValue("mode", out var m)
                    ? m
                    : mode.ToString();

                var parsedMode = Enum.TryParse(modeStr, true, out EditDrawerDialogMode parsed)
                    ? parsed
                    : mode;

                NavigateToCloseDrawer(parsedMode, drawerId);
                return;
            }
        }

        if (_paginator != null)
            await _paginator.RefreshAsync();
    }

    /// <summary>
    /// Navigates to the Close Drawer page, preserving the current page state in navigation state.
    /// </summary>
    /// <param name="mode">The dialog mode (View or Edit).</param>
    /// <param name="drawerId">The ID of the drawer to close.</param>
    private void NavigateToCloseDrawer(EditDrawerDialogMode mode, string drawerId)
    {
        var currentState = new ManageDrawerPageState
        {
            Search = _searchInput,
            DrawerFilterState = appliedFilters.CloneDeep(),
            CurrentPage = _paginator?.State.Page ?? 1,
            EditDrawerDialogMode = mode,
            DrawerId = drawerId
        };

        NavigationState?.SetState(nameof(ManageDrawerPageState), currentState);
        NavigationManager?.NavigateTo(Routes.Drawers.CloseDrawerById.Replace("{drawerId}", drawerId));
    }

    /// <summary>
    /// Loads any saved page state from navigation state (search, filters, page, edit dialog)
    /// </summary>
    private async Task LoadSavedStateIfAny()
    {
        var savedState = NavigationState?.GetState<ManageDrawerPageState>(nameof(ManageDrawerPageState));

        if (savedState == null)
        {
            if (_paginator != null)
                await _paginator.LoadAsync();
            return;
        }

        // supress initial search trigger
        _supressInitialSearch = true;
        _searchInput = savedState.Search;

        _drawerfilters = savedState.DrawerFilterState.CloneDeep();
        appliedFilters = savedState.DrawerFilterState.CloneDeep();

        RehydrateSelectedListsFromFilter(_drawerfilters);

        var targetPage = savedState.CurrentPage > 0 ? savedState.CurrentPage : 1;

        if (_paginator is null)
            return;

        // Initial load
        await _paginator.LoadAsync();

        // Navigate to target page if needed
        if (targetPage > 1 && targetPage != _paginator.State.Page)
            await _paginator.GoToAsync(targetPage);

        //reseting the state after consumption
        NavigationState?.ClearState(nameof(ManageDrawerPageState));

        // Reopen edit/View drawer dialog if already opened.
        if (savedState.EditDrawerDialogMode != EditDrawerDialogMode.None && !string.IsNullOrWhiteSpace(savedState.DrawerId))
        {
            var drawer = Drawers.FirstOrDefault(d => d.DrawerId == savedState.DrawerId);

            if (drawer != null)
                await OnEdit(drawer, savedState.EditDrawerDialogMode);
        }

        await InvokeAsync(StateHasChanged);
    }

    /// <summary>
    /// Rebuilds the selected lookup lists in DrawersApi from the provided filter state.
    /// </summary>
    /// <param name="source">The filter state to use for rebuilding the lookup lists.</param>
    private void RehydrateSelectedListsFromFilter(DrawerFilterState source)
    {
        // Statuses
        DrawersApi.SelectedDrawerStatusList = source.Statuses?.ToList() ?? [];

        // Terminals
        var terminalIds = (source.TerminalId ?? string.Empty)
            .Split(',', StringSplitOptions.RemoveEmptyEntries | StringSplitOptions.TrimEntries)
            .ToHashSet();
        DrawersApi.SelectedTerminalList = [.. DrawersApi.TerminalList.Where(t => terminalIds.Contains(t.TerminalId))];

        // Locations
        var locationIds = (source.LocationId ?? string.Empty)
            .Split(',', StringSplitOptions.RemoveEmptyEntries | StringSplitOptions.TrimEntries)
            .ToHashSet();
        var allLocations = FlattenLocations(DrawersApi.LocationList);
        DrawersApi.SelectedLocationList = [.. allLocations.Where(l => locationIds.Contains(l.LocationId))];

        // Events
        var eventIds = (source.EventId ?? string.Empty)
            .Split(',', StringSplitOptions.RemoveEmptyEntries | StringSplitOptions.TrimEntries)
            .ToHashSet();
        DrawersApi.SelectedEventList = [.. DrawersApi.EventList.Where(e => eventIds.Contains(e.EventId))];

        // Users
        var userIds = (source.UserId ?? string.Empty)
            .Split(',', StringSplitOptions.RemoveEmptyEntries | StringSplitOptions.TrimEntries)
            .ToHashSet();
        DrawersApi.SelectedUserList = [.. DrawersApi.UserList.Where(u => userIds.Contains(u.UserId))];
    }

    /// <summary>
    /// Determines whether the current user has permission to edit the specified drawer based on its open or closed
    /// state.
    /// </summary>
    /// <param name="drawer">The drawer to check for edit permissions. Must not be null.</param>
    /// <returns>true if the user has the required permission to edit the drawer in its current state; otherwise, false.</returns>
    private static bool HasDrawerEditPermission(DrawerModel drawer) =>
        drawer.Open
            ? TerminalData.DataApi.StoreUser.HasAnyPermissions(Permission.DrawerEditClosed)
            : TerminalData.DataApi.StoreUser.HasAnyPermissions(Permission.DrawerEditOpen);

    /// <summary>
    /// Determines whether the current user has permission to view the specified drawer.
    /// </summary>
    /// <param name="drawer">The drawer to check for view permissions. Must not be null.</param>
    /// <returns>true if the user has permission to view the drawer; otherwise, false.</returns>
    private static bool HasDrawerViewPermission(DrawerModel drawer)
    {
        // Permission check
        var tanentNow = TerminalData.DataApi.StoreUser.TimeUtcToUser(DateTime.UtcNow);
        var todayDrawer = drawer.DrawerDate == DateOnly.FromDateTime(tanentNow);

        return todayDrawer
            ? TerminalData.DataApi.StoreUser.HasAnyPermissions(Permission.DrawerView)
            : TerminalData.DataApi.StoreUser.HasAnyPermissions(Permission.DrawerViewOther);
    }

    /// <summary>
    /// Handler invoked to show the drawer history side-panel for a given drawer.
    /// </summary>
    /// <param name="drawerModel">The drawer whose history should be displayed.</param>
	private async Task OnDrawerHistory(DrawerModel drawerModel)
    {
        CurrentViewedDrawer = drawerModel;
        _isDrawerHistoryOpen = true;
        await InvokeAsync(StateHasChanged);
    }

    private void OnDrawerClose(DrawerModel drawerModel)
    {
        NavigateToCloseDrawer(EditDrawerDialogMode.None, drawerModel.DrawerId);
    }

    /// <summary>
    /// Handles changes to the drawer history's open state and updates the component accordingly.
    /// </summary>
    /// <param name="open">A value indicating whether the drawer history should be open.</param>
    private async Task OnDrawerHisotryOpenChanged(bool open)
    {
        _isDrawerHistoryOpen = open;

        if (!open)
            CurrentViewedDrawer = null;

        await InvokeAsync(StateHasChanged);
    }

    /// <summary>
    /// Navigates the paginator to the specified page index.
    /// </summary>
    /// <param name="page">Target 1-based page index.</param>
	private async Task OnPageChanged(int page)
    {
        if (_paginator is null)
            return;

        await _paginator.GoToAsync(page);
    }

    /// <summary>
    /// What is use of this method:
    /// Restores the in-progress (mutable) filter state to the last applied (committed) snapshot
    /// discarding any un-applied changes the user may have made in the filter UI.
    /// From where it is being called:
    /// Invoked by the filter panel close/cancel action (e.g., when the user dismisses the filter dialog/drawer without applying).
    /// </summary>
    private void OnClickOfFilterClose()
    {
        _drawerfilters = appliedFilters.Clone();
        DrawersApi.SelectedDrawerStatusList = _drawerfilters.Statuses;
        ResetSelectedTerminals();
        ResetSelectedLocations();
        ResetSelectedEvents();
        ResetSelectedUsers();
    }

    /// <summary>
    /// What is use of this method:
    /// Commits (applies) the provided filter state, updates the working filter snapshot, and reloads the data from page 1 if changes occurred.
    /// From where it is being called:
    /// Triggered by the user clicking an Apply/Save/Filter button within the filter UI component.
    /// </summary>
    /// <param name="drawerFilter">The newly selected filter state to commit and apply to subsequent data queries.</param>
    private async void OnClickOfApplyFilter(DrawerFilterState drawerFilter)
    {
        if (drawerFilter.Equals(appliedFilters))
        {
            return;
        }

        _drawerfilters = drawerFilter.Clone();
        appliedFilters = drawerFilter.Clone();

        if (_paginator != null)
            await _paginator.ResetAndReloadAsync();

        await InvokeAsync(StateHasChanged);
    }

    /// <summary>
    /// What is use of this method:
    /// Clears all applied filters (reverting to an unfiltered state) and reloads the first page of data if any filters had been active.
    /// From where it is being called:
    /// Invoked by a Reset / Clear Filters button in the filter UI.
    /// </summary>
    /// Return Type: Asynchronous Task that completes after filters are cleared and (if needed) the paginator is reset and reloaded.
    private async Task OnClickOfFilterReset()
    {
        if (appliedFilters.Equals(new()))
        {
            return;
        }

        _drawerfilters.Reset();
        appliedFilters.Reset();

        if (_paginator != null)
            await _paginator.ResetAndReloadAsync();
        await InvokeAsync(StateHasChanged);
    }

    /// <summary>
    /// What is use of this method:
    /// Rebuilds the SelectedTerminalList based on the currently applied filter snapshot, ensuring UI selection reflects committed state.
    /// From where it is being called:
    /// Called internally after closing the filter panel without applying or when synchronizing applied filters back to UI selections.
    /// </summary>
    private void ResetSelectedTerminals()
    {
        var list = appliedFilters.TerminalId.Split(",").ToList();

        DrawersApi.SelectedTerminalList.Clear();
        DrawersApi.SelectedTerminalList = [.. DrawersApi.TerminalList.Where(terminal => list.Contains(terminal.TerminalId))];
    }

    /// <summary>
    /// What is use of this method:
    /// Rebuilds the SelectedLocationList from the applied filter snapshot so the UI reflects the last committed location filters.
    /// From where it is being called:
    /// Internally invoked during filter close/reset workflows to sync applied state to UI selections.
    /// </summary>
    private void ResetSelectedLocations()
    {
        var locationIds = appliedFilters.LocationId
            .Split(',', StringSplitOptions.RemoveEmptyEntries | StringSplitOptions.TrimEntries)
            .ToHashSet();

        var allLocations = FlattenLocations(DrawersApi.LocationList);
        DrawersApi.SelectedLocationList = [.. allLocations.Where(location => locationIds.Contains(location.LocationId))];
    }

    /// <summary>
    /// What is use of this method:
    /// Reconstructs the SelectedEventList to mirror the currently applied (committed) event filter values.
    /// From where it is being called:
    /// Used internally when reverting un-applied changes or restoring applied filter state to the UI.
    /// </summary>
    private void ResetSelectedEvents()
    {
        var list = appliedFilters.EventId.Split(",").ToList();

        DrawersApi.SelectedEventList.Clear();
        DrawersApi.SelectedEventList = [.. DrawersApi.EventList.Where(_event => list.Contains(_event.EventId))];
    }

    /// <summary>
    /// What is use of this method:
    /// Recreates the SelectedUserList from the applied filter snapshot ensuring user selections match the committed filter state.
    /// From where it is being called:
    /// Invoked internally during filter cancellation/close or synchronization steps after restoring applied filters.
    /// </summary>
    private void ResetSelectedUsers()
    {
        var list = appliedFilters.UserId.Split(",").ToList();

        DrawersApi.SelectedUserList.Clear();
        DrawersApi.SelectedUserList = [.. DrawersApi.UserList.Where(user => list.Contains(user.UserId))];
    }

    private static IEnumerable<LocationModel> FlattenLocations(IEnumerable<LocationModel> locations)
    {
        foreach (var location in locations)
        {
            yield return location;
            if (location.Children is { Count: > 0 })
            {
                foreach (var child in FlattenLocations(location.Children))
                {
                    yield return child;
                }
            }
        }
    }
}