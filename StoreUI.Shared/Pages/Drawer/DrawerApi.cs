using Common.Utility.Models.Drawer;
using EmbeddedApiInterface.Service;
using StoreApi;
using StoreInterface.Models.Drawer;
using StoreInterface.Models.Event;
using StoreInterface.Models.Location;
using StoreInterface.Models.Terminal;
using StoreInterface.Models.User;
using StoresUI.Shared.Controllers.Pagination;
using StoresUI.Shared.Resources;

namespace StoreUI.Pages.Pages.Drawer
{
    public class DrawerApi
    {
        #region Public Properties

        /// <summary>
        /// Cached list of all terminals.
        /// </summary>
        /// <remarks>
        /// What is this param:
        /// A list containing terminal records retrieved from the API.
        /// 
        /// What is use of this param:
        /// Populated by <see cref="GetAllTerminalData(TerminalSearchRequest)"/> and
        /// used to display terminal options and to build filter requests.
        /// 
        /// Where it is being used:
        /// Used by UI components and filter logic within this class and any consuming
        /// components/pages that need the complete terminal set.
        /// </remarks>
        public List<TerminalModel> TerminalList = new();

        /// <summary>
        /// Currently selected terminals for filtering.
        /// </summary>
        /// <remarks>
        /// What is this param:
        /// A list of terminals chosen by the user to filter drawers by terminal.
        /// 
        /// What is use of this param:
        /// Used to construct drawer queries and to reflect selection state in the UI.
        /// 
        /// Where it is being used:
        /// Used when applying filters 
        /// (for example in <see cref="UpdateDrawerListRequestWithFilters(DrawerSearchRequest, DrawerFilterState?)"/>) 
        /// and in UI selection controls.
        /// </remarks>
        public List<TerminalModel> SelectedTerminalList = new();

        /// <summary>
        /// Cached list of all locations.
        /// </summary>
        /// <remarks>
        /// What is this param:
        /// A list containing location records retrieved from the API.
        /// 
        /// What is use of this param:
        /// Populated by <see cref="GetAllLocations(LocationSearchRequest)"/> and used to display
        /// location options and to build filter requests.
        /// 
        /// Where it is being used:
        /// Used by UI components and filter logic that require the full set of locations.
        /// </remarks>
        public List<LocationModel> LocationList = new();

        /// <summary>
        /// Currently selected locations for filtering.
        /// </summary>
        /// <remarks>
        /// What is this param:
        /// A list of locations chosen by the user to filter drawers by location.
        /// 
        /// What is use of this param:
        /// Used when composing drawer search requests and to reflect selection in UI controls.
        /// 
        /// Where it is being used:
        /// Used in filter application logic and by UI selection components within the drawer
        /// pages.
        /// </remarks>
        public IReadOnlyCollection<LocationModel> SelectedLocationList = [];

        /// <summary>
        /// Cached list of all events.
        /// </summary>
        /// <remarks>
        /// What is this param:
        /// A list containing event records retrieved from the API.
        /// 
        /// What is use of this param:
        /// Populated by <see cref="GetAllEvents(EventSearchRequest)"/> and used to populate 
        /// event selectors and filtering.
        /// 
        /// Where it is being used:
        /// Used in UI event selectors and when composing filter requests for drawer queries.
        /// </remarks>
        public List<EventModel> EventList = new();

        /// <summary>
        /// Currently selected events for filtering.
        /// </summary>
        /// <remarks>
        /// What is this param:
        /// A list of events chosen by the user to filter drawers by event.
        /// 
        /// What is use of this param:
        /// Applied to drawer search requests and to reflect selection state in the UI.
        /// 
        /// Where it is being used:
        /// Used by filter construction logic and UI components that display selected events.
        /// </remarks>
        public List<EventModel> SelectedEventList = new();

        /// <summary>
        /// Cached list of all users.
        /// </summary>
        /// <remarks>
        /// What is this param:
        /// A list containing user records retrieved from the API.
        /// 
        /// What is use of this param:
        /// Populated by <see cref="GetAllUsers(UserSearchRequest)"/> and used to populate user 
        /// selectors and filtering.
        /// 
        /// Where it is being used:
        /// Used in UI components and in filter logic that needs the complete user set.
        /// </remarks>
        public List<UserModel> UserList = new();

        /// <summary>
        /// Currently selected users for filtering.
        /// </summary>
        /// <remarks>
        /// What is this param:
        /// A list of users chosen by the user to filter drawers by user.
        /// 
        /// What is use of this param:
        /// Applied to drawer search requests and used to reflect selection state in the UI.
        /// 
        /// Where it is being used:
        /// Used in the drawer filtering logic and in UI controls that show selected users.
        /// </remarks>
        public List<UserModel> SelectedUserList = new();

        /// <summary>
        /// Function to render a drawer status value as text for display.
        /// </summary>
        /// <remarks>
        /// What is this param:
        /// A delegate that converts a <see cref="DrawerStatus"/> value into a display string.
        /// 
        /// What is use of this param:
        /// Used by UI components to render status labels consistently (e.g., in dropdowns or 
        /// lists).
        /// 
        /// Where it is being used:
        /// Consumed by UI rendering code within drawer pages and any components that need to 
        /// present a drawer status.
        /// </remarks>
        public Func<DrawerStatus, string> DeviceDisplayFunc => value => value == DrawerStatus.None ? string.Empty : value.ToString();

        /// <summary>
        /// Function to render a terminal model as text for display.
        /// </summary>
        /// <remarks>
        /// What is this param:
        /// A delegate that returns the display name for a <see cref="TerminalModel"/>.
        /// 
        /// What is use of this param:
        /// Used by UI selectors and lists to get a human readable name for a terminal.
        /// 
        /// Where it is being used:
        /// Used in UI components that present terminals (for example dropdowns, chips, or selectio
        /// n lists).
        /// </remarks>
        public Func<TerminalModel, string> TerminalDisplayFunc => value => value.Name;

        /// <summary>
        /// Function to render a location model as text for display.
        /// </summary>
        /// <remarks>
        /// What is this param:
        /// A delegate that returns the display name for a <see cref="LocationModel"/>.
        /// 
        /// What is use of this param:
        /// Used by UI selectors and lists to get a human readable name for a location.
        /// 
        /// Where it is being used:
        /// Used in UI components that present locations (for example dropdowns, chips, or 
        /// selection lists).
        /// </remarks>
        public Func<LocationModel, string> LocationDisplayFunc => value => value.Name;

        /// <summary>
        /// Function to render an event model as text for display.
        /// </summary>
        /// <remarks>
        /// What is this param:
        /// A delegate that returns the display name for an <see cref="EventModel"/>.
        /// 
        /// What is use of this param:
        /// Used by UI selectors and lists to get a human readable name for an event.
        /// 
        /// Where it is being used:
        /// Used in UI components that present events (for example dropdowns, chips, or 
        /// selection lists).
        /// </remarks>
        public Func<EventModel, string> EventDisplayFunc => value => value.Name;

        /// <summary>
        /// Function to render a user model as text for display.
        /// </summary>
        /// <remarks>
        /// What is this param:
        /// A delegate that returns the display name for a <see cref="UserModel"/>.
        /// 
        /// What is use of this param:
        /// Used by UI selectors and lists to get a human readable name for a user.
        /// 
        /// Where it is being used:
        /// Used in UI components that present users (for example dropdowns, chips, or 
        /// selection lists).
        /// </remarks>
        public Func<UserModel, string> UserDisplayFunc => value => value.Name;

        /// <summary>
        /// Selected drawer statuses used for filtering.
        /// </summary>
        /// <remarks>
        /// What is this param:
        /// A list of <see cref="DrawerStatus"/> values that the user has chosen to include 
        /// in the filter.
        /// 
        /// What is use of this param:
        /// Converted into API filter criteria 
        /// (e.g., in <see cref="UpdateDrawerListRequestWithFilters(DrawerSearchRequest, DrawerFilterState?)"/>)
        /// to limit results to status.
        /// 
        /// Where it is being used:
        /// Used when building the <c>Status</c> portion of <see cref="DrawerSearchRequest"/>
        /// and by UI components that show active status filters.
        /// </remarks>
        public List<DrawerStatus> SelectedDrawerStatusList { get; set; } = new();

        /// <summary>
        /// All possible drawer statuses available for selection.
        /// </summary>
        /// <remarks>
        /// What is this param:
        /// A list containing all enumerated <see cref="DrawerStatus"/> values except 
        /// <see cref="DrawerStatus.None"/>.
        /// 
        /// What is use of this param:
        /// Used to populate status selection controls and to initialize selection defaults.
        /// 
        /// Where it is being used:
        /// Populated in the constructor and used by UI selection components that allow choosing
        /// one or more statuses.
        /// </remarks>
        public List<DrawerStatus> AllDrawerStatusList { get; set; } = new();

        #endregion

        #region Constructor

        public DrawerApi()
        {
            AllDrawerStatusList = [.. Enum.GetValues(typeof(DrawerStatus))
                                          .Cast<DrawerStatus>()
                                          .ToList()
                                          .Where(value => value != DrawerStatus.None)];
        }

        #endregion

        #region API call For Drawer

        /// <summary>
        /// Fetches terminal data from the backend and updates the local cached terminal list.
        /// 
        /// What is use of this method:
        /// This method retrieves terminal records from the TerminalData API using the provided
        /// <see cref="TerminalSearchRequest"/> and updates the instance-level `TerminalList` cache.
        /// It centralizes the terminal-data retrieval logic so UI components and other callers
        /// can request and rely on a populated `TerminalList`.
        /// 
        /// From where it is being called:
        /// Typically invoked by UI pages or components that require the full set of terminals,
        /// such as drawer pages, filter initialization code, or components responsible for
        /// presenting terminal selection lists. It may be called during page initialization
        /// or when the user requests a refresh of terminal data.
        /// 
        /// What are the parameters that are accepted:
        /// The method accepts a single parameter of type <see cref="TerminalSearchRequest"/> which
        /// contains paging, filtering and inclusion options used by the API to return terminal data.
        /// </summary>
        /// 
        /// <param name="request">
        /// The search request describing how to query terminals (paging, filters, include inactive, etc.).
        /// </param>
        /// 
        /// <returns>
        /// Returns null on success (indicating TerminalList was updated).
        /// Returns a non-null string containing an error message when the API call failed or returned an error.
        /// </returns>
        public async Task<string?> GetAllTerminalData(TerminalSearchRequest request)
        {
            var responseWrapper = await TerminalData.DataApi.TerminalSearch(request);
            if (responseWrapper != null && responseWrapper.IsSuccess && responseWrapper.Data != null)
            {
                TerminalList.Clear();
                TerminalList.AddRange(responseWrapper.Data);
                return null;
            }
            else
            {
                return responseWrapper?.Error?.Errors.FirstOrDefault()?.Message ?? Strings.SomethingWentWrong;
            }
        }

        /// <summary>
        /// Fetches location data from the backend and updates the local cached location list.
        /// 
        /// What is use of this method:
        /// This method retrieves location records from the TerminalData API using the provided
        /// <see cref="LocationSearchRequest"/> and updates the instance-level `LocationList` cache.
        /// It centralizes location-data retrieval so UI components and other callers can request
        /// and rely on a populated `LocationList` for rendering selectors and applying filters.
        /// 
        /// From where it is being called:
        /// Typically invoked by UI pages or components that require the full set of locations,
        /// such as drawer pages, filter initialization code, or components responsible for
        /// presenting location selection lists. It may be called during page initialization
        /// or when the user requests a refresh of location data.
        /// 
        /// What are the parameters that are accepted:
        /// The method accepts a single parameter of type <see cref="LocationSearchRequest"/> which
        /// contains paging, filtering and inclusion options used by the API to return location data.
        /// </summary>
        /// 
        /// <param name="request">
        /// The search request describing how to query locations (paging, filters, include inactive, etc.).
        /// </param>
        /// 
        /// <returns>
        /// Returns null on success (indicating LocationList was updated).
        /// Returns a non-null string containing an error message when the API call failed or returned an error.
        /// </returns>
        public async Task<string?> GetAllLocations(LocationSearchRequest request)
        {
           var responseWrapper = await TerminalData.DataApi.LocationSearch(request);
            if (responseWrapper != null && responseWrapper.IsSuccess && responseWrapper.Data != null)
            {
                LocationList = responseWrapper.Data;
                return null;
            }
            else
            {
                return responseWrapper?.Error?.Errors.FirstOrDefault()?.Message ?? Strings.SomethingWentWrong;
            }
        }

        public async Task<string?> GetAllLocationTree(LocationTreeRequest request)
        {
            var responseWrapper = await TerminalData.DataApi.LocationTree(request, returnDetail: true);
            if (responseWrapper != null && responseWrapper.IsSuccess && responseWrapper.Data != null)
            {
                LocationList = responseWrapper.Data;
                return null;
            }
            else
            {
                return responseWrapper?.Error?.Message ?? Strings.SomethingWentWrong;
            }
        }

        /// <summary>
        /// Fetches event data from the backend and updates the local cached event list.
        /// 
        /// What is use of this method:
        /// This method retrieves event records from the TerminalData API using the provided
        /// <see cref="EventSearchRequest"/> and updates the instance-level `EventList` cache.
        /// It centralizes event-data retrieval logic so UI components and other callers
        /// can request and rely on a populated `EventList`.
        /// 
        /// From where it is being called:
        /// Typically invoked by UI pages or components that require the full set of events,
        /// such as drawer pages, filter initialization code, or components responsible for
        /// presenting event selection lists. It may be called during page initialization
        /// or when the user requests a refresh of event data.
        /// 
        /// What are the parameters that are accepted:
        /// The method accepts a single parameter of type <see cref="EventSearchRequest"/> which
        /// contains paging, filtering and inclusion options used by the API to return event data.
        /// </summary>
        /// 
        /// <param name="request">
        /// The search request describing how to query events (paging, filters, include inactive, etc.).
        /// </param>
        /// 
        /// <returns>
        /// Returns null on success (indicating EventList was updated).
        /// Returns a non-null string containing an error message when the API call failed or returned 
        /// an error.
        /// </returns>
        public async Task<string?> GetAllEvents(EventSearchRequest request)
        {
            ResponseWrapper<List<EventModel>> responseWrapper = await TerminalData.DataApi.EventSearch(request, returnFirstLocation: true);
            EventList.Clear();
            if (responseWrapper != null && responseWrapper.IsSuccess && responseWrapper.Data != null)
            {
                EventList.Clear();
                EventList.AddRange(responseWrapper.Data);
                return null;
            }
            else
            {
                return responseWrapper?.Error?.Errors.FirstOrDefault()?.Message ?? Strings.SomethingWentWrong;
            }
        }

        /// <summary>
        /// Fetches user data from the backend and updates the local cached user list.
        /// 
        /// What is use of this method:
        /// This method retrieves user records from the TerminalData API using the provided
        /// <see cref="UserSearchRequest"/> and updates the instance-level `UserList` cache.
        /// It centralizes user-data retrieval so UI components and other callers can rely
        /// on a populated `UserList` for selectors and filtering logic.
        /// 
        /// From where it is being called:
        /// Typically invoked by UI pages or components that require the full set of users,
        /// such as drawer pages, filter initialization routines, or components responsible
        /// for presenting user selection lists. It may be called during page load or when
        /// the user requests a refresh of user data.
        /// 
        /// What are the parameters that are accepted:
        /// The method accepts a single parameter of type <see cref="UserSearchRequest"/> which
        /// contains paging, filtering and inclusion options used by the API to return user data.
        /// </summary>
        /// 
        /// <param name="request">
        /// The search request describing how to query users (paging, filters, include inactive, etc.).
        /// </param>
        /// 
        /// <returns>
        /// Returns null on success (indicating UserList was updated). Returns a non-null string containing an error message when the API call failed or returned an error.
        /// </returns>
        public async Task<string?> GetAllUsers(UserSearchRequest request)
        {
            ResponseWrapper<List<UserModel>> responseWrapper = await TerminalData.DataApi.UserSearch(request);
            if (responseWrapper != null && responseWrapper.IsSuccess && responseWrapper.Data != null)
            {
                UserList.Clear();
                UserList.AddRange(responseWrapper.Data);
                return null;
            }
            else
            {
                return responseWrapper?.Error?.Errors.FirstOrDefault()?.Message ?? Strings.SomethingWentWrong;
            }
        }


        /// <summary>
        /// Retrieves a paged list of drawers from the backend based on the supplied <see cref="DrawerSearchRequest"/>.
        /// 
        /// What is use of this method:
        /// Executes the drawer search API call, wrapping the results into a tuple containing:
        /// (1) the resulting drawer collection (or empty list on failure),
        /// (2) the total record count for pagination (0 if unavailable),
        /// (3) an error message (null when successful).
        /// Centralizes handling of success/error response mapping for drawer list retrieval.
        /// 
        /// From where it is being called:
        /// Invoked by UI pages/components responsible for displaying drawer grids/lists,
        /// typically after constructing a request via <see cref="GetDrawersListRequest(PageRequest, string)"/>
        /// and optionally enriching it with filters via <see cref="UpdateDrawerListRequestWithFilters(DrawerSearchRequest, DrawerFilterState?)"/>.
        /// Used during initial page load, pagination changes, searching, or filter application.
        /// </summary>
        /// 
        /// <param name="request">
        /// Drawer search criteria including pagination, ordering, embedding options, and applied filters.
        /// </param>
        /// 
        /// <returns>
        /// Tuple:
        /// Item1: List of <see cref="DrawerModel"/> (empty if request failed).
        /// Item2: Total count of matching drawers (for pagination).
        /// Item3: Error message string when failed; null on success.
        /// </returns>
        public async Task<Tuple<List<DrawerModel>, int, string?>> GetDrawersList(DrawerSearchRequest request)
        {
            ResponseWrapper<List<DrawerModel>> responseWrapper = await TerminalData.DataApi.DrawerSearch(request);
            if (responseWrapper != null && responseWrapper.IsSuccess && responseWrapper.Data != null)
            {
                return Tuple.Create<List<DrawerModel>, int, string?>(responseWrapper.Data ?? [], responseWrapper.TotalCount ?? 0, null);
            }
            else
            {
                return Tuple.Create<List<DrawerModel>, int, string?>([], responseWrapper?.TotalCount ?? 0, responseWrapper?.Error?.Errors.FirstOrDefault()?.Message ?? Strings.SomethingWentWrong);
            }
        }

        #endregion.

        #region Request methods

        /// <summary>
        /// Creates a fully populated terminal list request object.
        /// 
        /// What is use of this method:
        /// Provides a standardized, reusable request with default values to retrieve all terminals 
        /// (including inactive) without filtering.
        /// 
        /// From where it is being called:
        /// Called by UI initialization logic and data-loading routines that need to populate 
        /// terminal selection/filter lists.
        /// </summary>
        /// 
        /// <returns>
        /// A new <see cref="TerminalSearchRequest"/> configured to return all terminals with count 
        /// metadata.
        /// </returns>
        public TerminalSearchRequest GetTerminalListRequest()
        {
            return new()
            {
                Order = 1,
                Limit = int.MaxValue,
                ReturnCount = true,
                IncludeInactive = true,
                SearchBy = string.Empty,
                Offset = 0,
            };
        }

        /// <summary>
        /// Creates a fully populated location list request object.
        /// 
        /// What is use of this method:
        ///   Supplies a consistent request template to retrieve all locations (including inactive)
        ///   for population of UI filters and selectors.
        ///   
        /// From where it is being called:
        ///   Invoked by pages/components that must load the complete location set prior to applying
        ///   user filters.
        /// </summary>
        /// 
        /// <returns>
        /// A new <see cref="LocationSearchRequest"/> configured to return all locations with count 
        /// metadata.
        /// </returns>
        public LocationSearchRequest GetLocationListRequest()
        {
            return new LocationSearchRequest()
            {
                Offset = 0,
                ReturnCount = true,
                Limit = int.MaxValue,
                Order = 1,
                IncludeInactive = true,
                SearchBy = string.Empty
            };
        }

        public LocationTreeRequest GetLocationTreeRequest()
        {
            return new LocationTreeRequest()
            {
                Embed = "detail"
            };
        }

        /// <summary>
        /// Creates a fully populated event list request object.
        /// 
        /// What is use of this method:
        ///   Provides a standardized query to retrieve every event (including inactive) for filter
        ///   and selection UIs.
        ///   
        /// From where it is being called:
        ///   Called during page load or filter panel initialization when event data is required.
        /// </summary>
        /// 
        /// <returns>
        /// A new <see cref="EventSearchRequest"/> configured to return all events with count metadata.
        /// </returns>
        public EventSearchRequest GetEventListRequest()
        {
            return new EventSearchRequest()
            {
                Limit = int.MaxValue,
                ReturnCount = true,
                Offset = 0,
                Order = 1,
                SearchBy = string.Empty,
                IncludeInactive = true,
            };
        }

        /// <summary>
        /// Creates a fully populated user list request object.
        /// 
        /// What is use of this method:
        ///   Supplies a standardized request to load all users (including inactive) for assignment
        ///   and filtering interfaces.
        ///   
        /// From where it is being called:
        ///   Used by initialization code for filter drawers, user selection components, and refresh
        ///   operations.
        /// </summary>
        /// 
        /// <returns>
        /// A new <see cref="UserSearchRequest"/> configured to return all users with count metadata.
        /// </returns>
        public UserSearchRequest GetUserListRequest()
        {
            return new UserSearchRequest()
            {
                Limit = int.MaxValue,
                ReturnCount = true,
                Offset = 0,
                Order = 1,
                IncludeInactive = true,
                SearchBy = string.Empty,
            };
        }

        /// <summary>
        /// Builds a paged drawer search request using paging parameters and optional free-text search.
        /// 
        /// What is use of this method:
        ///   Centralizes creation of a baseline drawer search request (ordering, embedding, pagination,
        ///   search text) before optional filter enrichment.
        ///   
        /// From where it is being called:
        ///   Invoked by grid/list components and paging handlers prior to applying additional filter
        ///   criteria via UpdateDrawerListRequestWithFilters.
        /// </summary>
        /// 
        /// <param name="req">
        /// Paging information containing page size and offset values.
        /// </param>
        /// 
        /// <param name="searchInput">
        /// Optional free-text search string applied when not null/whitespace.
        /// </param>
        /// 
        /// <returns>
        /// A new <see cref="DrawerSearchRequest"/> ready for execution or further filter augmentation.
        /// </returns>
        public static DrawerSearchRequest GetDrawersListRequest(PageRequest req, string searchInput)
        {

            var tanentNow = TerminalData.DataApi.StoreUser.TimeUtcToUser(DateTime.UtcNow);
            var today = DateOnly.FromDateTime(tanentNow);

            return new DrawerSearchRequest
            {
                Order = -1, // latest first
                ReturnCount = true,
                Embed = "history",
                Limit = req.Take,
                Offset = req.Skip,
                StartDate = DateOnly.FromDateTime(DateTime.Today.AddYears(-100)), // last 100 years
                EndDate = today,
                SearchBy = string.IsNullOrWhiteSpace(searchInput) ? null : searchInput
            };
        }

        /// <summary>
        /// Applies the provided drawer filter state to an existing drawer search request by mapping
        /// user-selected filter criteria (user, terminal, date range, status, etc.) onto the request
        /// object. If the supplied filter is null or represents a default (empty) state, the request
        /// is returned unchanged.
        /// 
        /// What is use of this method:
        /// Centralizes the translation of UI-maintained filter state into API-ready request
        /// parameters, ensuring consistent filter application across drawer list retrievals.
        /// 
        /// From where it is being called:
        /// Invoked by drawer list/grid loading logic after constructing a base request
        /// (e.g., from GetDrawersListRequest) and before executing the drawer search
        /// (e.g., via GetDrawersList).
        /// </summary>
        /// 
        /// <param name="request">
        /// The existing DrawerSearchRequest to enrich with filter criteria.
        /// </param>
        /// 
        /// <param name="drawerFilter">
        /// The current UI filter state; if null or effectively empty, no changes are applied.
        /// </param>
        /// 
        /// <returns>
        /// The same DrawerSearchRequest instance with filter fields populated when applicable.
        /// </returns>
        public DrawerSearchRequest UpdateDrawerListRequestWithFilters(DrawerSearchRequest request, DrawerFilterState? drawerFilter)
        {
            if (drawerFilter != null && !drawerFilter.Equals(new()))
            {
                request.UserId = drawerFilter.UserId;
                request.TerminalId = drawerFilter.TerminalId;
                request.StartDate = drawerFilter.DrawerStartDate != null ? drawerFilter.DrawerStartDate : request.StartDate;
                request.EndDate = drawerFilter.DrawerEndDate != null ? drawerFilter.DrawerEndDate : request.EndDate;
                request.HideEmptyDrawers = drawerFilter.HideEmptyDrawers;
                request.AutoClosed = drawerFilter.AutoClosedDrawersOnly;
                request.LocationId = drawerFilter.LocationId;
                request.EventId = drawerFilter.EventId;
                request.Status = drawerFilter.Statuses.ToFilterApi();
            }
            return request;
        }

        #endregion

    }
}
