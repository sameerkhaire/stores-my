using System.ComponentModel.DataAnnotations;
using Common.Utility.Models.Drawer;
using Microsoft.AspNetCore.Components;
using StoresUI.Shared.Utils;
using StoresUI.Shared.Validator.Drawer;

namespace StoreUI.Pages.Pages.Drawer.Components
{
    public partial class StoreDrawerListFilterComponent
    {
        #region Component Parameters

        /// <summary>
        /// What is this param:
        ///   Indicates whether the filter drawer UI is currently open (true) or hidden (false).
        /// What is use of this param:
        ///   Controls the visibility state of the filter drawer; toggled when user opens, applies, or closes filters.
        /// Where it is being used:
        ///   Evaluated by the associated Razor markup to conditionally render the drawer; mutated in
        ///   internal close/apply/reset handlers (e.g., OnClickOfCloseFilter).
        /// </summary>
        [Parameter, Required]
        public bool IsFiltersOpen { get; set; } = false;

        /// <summary>
        /// What is this param:
        ///   Callback invoked when the filter drawer is explicitly closed.
        /// What is use of this param:
        ///   Notifies the parent component/page of the updated open/close state so the parent can
        ///   synchronize its own state or trigger additional logic (e.g., UI refresh).
        /// Where it is being used:
        ///   Called in the private method OnClickOfCloseFilter (and indirectly by apply/reset handlers)
        ///   after setting IsFiltersOpen = false.
        /// </summary>
        [Parameter, Required]
        public EventCallback<bool> OnClickOfClose { get; set; }

        /// <summary>
        /// What is this param:
        ///   Callback that emits the aggregated/current <see cref="DrawerFilterState"/> when the user applies filters.
        /// What is use of this param:
        ///   Allows the parent to receive and persist the chosen filter criteria, then refresh the drawer list
        ///   or perform a search using the supplied state.
        /// Where it is being used:
        ///   Invoked inside OnClickOfApplyFilters after assembling the DrawerFilters values from user selections.
        /// </summary>
        [Parameter, Required]
        public EventCallback<DrawerFilterState> OnApplyFilter { get; set; }

        /// <summary>
        /// What is this param:
        ///   Callback signaling a full reset of all filter criteria was requested by the user.
        /// What is use of this param:
        ///   Enables the parent to clear its stored filter state and reload unfiltered data.
        /// Where it is being used:
        ///   Invoked in OnClickOfResetFilters before local fields are cleared and the drawer is closed.
        /// </summary>
        [Parameter, Required]
        public EventCallback OnResetFilter { get; set; }

        /// <summary>
        /// What is this param:
        ///   The current mutable filter state object representing selected statuses, entity IDs, and date range.
        /// What is use of this param:
        ///   Acts as the working model bound to UI inputs and emitted to the parent via OnApplyFilter; also
        ///   used to pre-populate local date backing fields on initialization.
        /// Where it is being used:
        ///   Read and updated in SelectedStartDate / SelectedEndDate, OnClickOfApplyFilters, and OnInitialized.
        /// </summary>
        [Parameter, Required]
        public DrawerFilterState DrawerFilters { get; set; } = new DrawerFilterState();

        /// <summary>
        /// What is this param:
        ///   Aggregated API/data container holding master lists and user-selected entity/status collections.
        /// What is use of this param:
        ///   Supplies selectable source lists (e.g., terminals, locations, events, users, statuses) and captures
        ///   the user’s current selections used to populate DrawerFilters during apply.
        /// Where it is being used:
        ///   Its Selected* collections are read in OnClickOfApplyFilters and cleared in ResetFields; also
        ///   bound by the Razor markup for multi-select UI components.
        /// </summary>
        [Parameter, Required]
        public DrawerApi DrawersApi { get; set; } = new DrawerApi();

        #endregion

        #region Private Properties

        /// <summary>
        /// What is this param:
        ///   Represents the currently selected start date in the UI date picker (nullable). Acts as the UI-facing
        ///   DateTime? wrapper around the underlying <see cref="DrawerFilterState.DrawerStartDate"/> (which is a DateOnly?).
        /// What is use of this param:
        ///   Provides two-way binding for the start date picker. When set, it updates <c>DrawerFilters.DrawerStartDate</c>;
        ///   when first accessed (and not yet locally initialized) it lazily hydrates itself from the existing filter state.
        /// Where it is being used:
        ///   - Initialized in <c>OnInitialized()</c> to reflect any pre-existing filter.
        ///   - Cleared in <c>ResetFields()</c> during a filter reset.
        ///   - Bound in the Razor markup (date picker) for user interaction.
        ///   - Indirectly consumed when applying filters (the mapped <c>DrawerFilters.DrawerStartDate</c> is sent).
        /// </summary>
        private DateTime? selectedStartDate = null;
        public DateTime? SelectedStartDate
        {
            get
            {
                if (selectedStartDate == null && !selectedStartDate.HasValue && DrawerFilters.DrawerStartDate.HasValue)
                {
                    selectedStartDate = DrawerFilters.DrawerStartDate.HasValue
                        ? DrawerFilters.DrawerStartDate.Value.ToDateTime(TimeOnly.MinValue)
                        : (DateTime?)null;
                }
                return selectedStartDate;
            }
            set
            {
                selectedStartDate = value;
                if (value.HasValue)
                {
                    DrawerFilters.DrawerStartDate = DateOnly.FromDateTime(value.Value);
                    StartDateErrorMessage = string.Empty;
                }
                else
                {
                    DrawerFilters.DrawerStartDate = null;
                }
            }
        }

        /// <summary>
        /// What is this param:
        ///   Represents the currently selected end date in the UI date picker (nullable). Serves as the DateTime? companion
        ///   to <see cref="DrawerFilterState.DrawerEndDate"/> which stores the persisted DateOnly? value.
        /// What is use of this param:
        ///   Enables two-way binding for the end date picker. Setting it synchronizes <c>DrawerFilters.DrawerEndDate</c>;
        ///   first access performs lazy hydration from the filter state if not already initialized locally.
        /// Where it is being used:
        ///   - Initialized in <c>OnInitialized()</c> to mirror any existing filter.
        ///   - Cleared in <c>ResetFields()</c> when the user resets filters.
        ///   - Bound in the Razor markup (date picker) for user input.
        ///   - Indirectly utilized during filter application via the updated <c>DrawerFilters.DrawerEndDate</c>.
        /// </summary>
        private DateTime? selectedEndDate = null;
        public DateTime? SelectedEndDate
        {
            get
            {
                if (selectedEndDate == null && !selectedEndDate.HasValue && DrawerFilters.DrawerEndDate.HasValue)
                {
                    selectedEndDate = DrawerFilters.DrawerEndDate.HasValue
                        ? DrawerFilters.DrawerEndDate.Value.ToDateTime(TimeOnly.MinValue)
                        : (DateTime?)null;
                }
                return selectedEndDate;
            }
            set
            {
                selectedEndDate = value;
                if (value.HasValue)
                {
                    DrawerFilters.DrawerEndDate = DateOnly.FromDateTime(value.Value);
                    EndDateErrorMessage = string.Empty;
                }
                else
                {
                    DrawerFilters.DrawerEndDate = null;
                }
            }
        }

        /// <summary>
        /// What is this param:
        ///   Holds the current validation error message (if any) for the selected start date field.
        ///   
        /// What is use of this param:
        ///   Set when date validation fails in <c>OnClickOfApplyFilters()</c> (via <c>DrawerFilterDateValidator</c>)
        ///   so the UI can display feedback; cleared when a valid value is assigned in the
        ///   <c>SelectedStartDate</c> setter or after successful validation.
        ///   
        /// Where it is being used:
        ///   - Assigned in <c>OnClickOfApplyFilters()</c> when validation returns an error for <c>DrawerStartDate</c>.
        ///   - Cleared in the <c>SelectedStartDate</c> setter when a non-null valid date is provided.
        ///   - Cleared again in <c>OnClickOfApplyFilters()</c> when validation succeeds.
        ///   - Read/bound in the Razor markup to conditionally render the start date error message.
        /// </summary>
        private string StartDateErrorMessage { get; set; } = string.Empty;

        /// <summary>
        /// What is this param:
        ///   Stores the current validation error message (if any) for the selected end date field.
        ///   
        /// What is use of this param:
        ///   Populated when date validation fails in <c>OnClickOfApplyFilters()</c> (via <c>DrawerFilterDateValidator</c>)
        ///   to surface user-facing feedback; cleared when a valid value is assigned in the
        ///   <c>SelectedEndDate</c> setter or after successful validation.
        ///   
        /// Where it is being used:
        ///   - Assigned in <c>OnClickOfApplyFilters()</c> when validation reports an error for <c>DrawerEndDate</c>.
        ///   - Cleared in the <c>SelectedEndDate</c> setter when a non-null valid date is provided.
        ///   - Cleared again in <c>OnClickOfApplyFilters()</c> when validation succeeds.
        ///   - Read/bound in the Razor markup to conditionally display the end date error message.
        /// </summary>
        private string EndDateErrorMessage { get; set; } = string.Empty;

        #endregion

        #region lifecycle method

        /// <summary>
        /// What is use of this method:
        ///   Initializes component state by syncing local date picker backing fields with values supplied
        ///   in DrawerFilters so UI reflects existing filter state.
        ///   
        /// From where it is being called:
        ///   Automatically invoked by the Blazor framework during the component initialization phase 
        ///   before first render.
        /// </summary>
        protected override void OnInitialized()
        {
            base.OnInitialized();
            SelectedStartDate = DrawerFilters.DrawerStartDate.HasValue
                ? DrawerFilters.DrawerStartDate.Value.ToDateTime(TimeOnly.MinValue)
                : (DateTime?)null;
            SelectedEndDate = DrawerFilters.DrawerEndDate.HasValue
                ? DrawerFilters.DrawerEndDate.Value.ToDateTime(TimeOnly.MinValue)
                : (DateTime?)null;
        }

        #endregion

        #region OnClick Methods

        /// <summary>
        /// What is use of this method:
        ///   Closes the filter drawer UI by setting IsFiltersOpen to false and notifies the parent via
        ///   OnClickOfClose callback.
        ///   
        /// From where it is being called:
        ///   Invoked by the close button/action within the filter drawer UI.
        /// </summary>
        private void OnClickOfCloseFilter()
        {
            IsFiltersOpen = false;
            OnClickOfClose.InvokeAsync(IsFiltersOpen);
        }

        
        /// <summary>
        /// Applies the currently selected filter criteria from the UI to the <see cref="DrawerFilters"/> state,
        /// validates the date range, and notifies the parent component to apply the filters.
        /// 
        /// - What is use of this method:
        ///   This method aggregates all user-selected filter values (statuses, terminals, locations,
        ///   events, users, and date range), validates the date range using <see cref="DrawerFilterDateValidator"/>,
        ///   and if valid, emits the filter state to the parent via <see cref="OnApplyFilter"/> and closes the
        ///   filter drawer.
        ///   
        /// - From where it is being called:
        ///   Invoked by the Apply/Filter button action within the filter drawer UI.
        /// </summary>
        private void OnClickOfApplyFilters()
        {
            var dateValidator = new DrawerFilterDateValidator();
            var dateValidation = dateValidator.Validate(DrawerFilters);

            if (dateValidation != null && dateValidation.Errors.Any())
            {
                StartDateErrorMessage = dateValidation.GetErrorForProperty(nameof(DrawerFilterState.DrawerStartDate));
                EndDateErrorMessage = dateValidation.GetErrorForProperty(nameof(DrawerFilterState.DrawerEndDate));
                return;
            }
            else
            {
                StartDateErrorMessage = string.Empty;
                EndDateErrorMessage = string.Empty;
            }

            DrawerFilters.Statuses = DrawersApi.SelectedDrawerStatusList;
            DrawerFilters.TerminalId = string.Join(",", DrawersApi.SelectedTerminalList.Select(data => data.TerminalId));
            DrawerFilters.LocationId = string.Join(",", DrawersApi.SelectedLocationList.Select(data => data.LocationId));
            DrawerFilters.EventId = string.Join(",", DrawersApi.SelectedEventList.Select(data => data.EventId));
            DrawerFilters.UserId = string.Join(",", DrawersApi.SelectedUserList.Select(data => data.UserId));
            OnApplyFilter.InvokeAsync(DrawerFilters);
            OnClickOfCloseFilter();
        }

        /// <summary>
        /// What is use of this method:
        ///   Initiates a full filter reset by invoking the parent OnResetFilter callback, clearing local 
        ///   selections, and closing the filter drawer.
        ///   
        /// From where it is being called:
        ///   Activated by the Reset / Clear button within the filter drawer UI.
        /// </summary>
        private void OnClickOfResetFilters()
        {
            OnResetFilter.InvokeAsync();
            ResetFields();
            OnClickOfCloseFilter();
        }

        #endregion

        #region Helper Methods

        /// <summary>
        /// What is use of this method:
        ///   Clears all locally tracked filter selection state (dates and selected entity/status lists) without 
        ///   emitting external callbacks.
        ///   
        /// From where it is being called:
        ///   Internally invoked by OnClickOfResetFilters after notifying the parent component.
        /// </summary>
        private void ResetFields()
        {
            SelectedStartDate = null;
            SelectedEndDate = null;
            DrawersApi.SelectedDrawerStatusList.Clear();
            DrawersApi.SelectedTerminalList.Clear();
            DrawersApi.SelectedLocationList = [];
            DrawersApi.SelectedEventList.Clear();
            DrawersApi.SelectedUserList.Clear();
        }
        #endregion
    }
}
