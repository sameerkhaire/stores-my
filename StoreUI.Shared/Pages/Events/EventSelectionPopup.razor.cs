using Common.Utility.Comparers.Drawer;
using Common.Utility.Comparers.Events;
using Microsoft.AspNetCore.Components;
using MudBlazor;
using StoreApi;
using StoreInterface.Models.Drawer;
using StoreInterface.Models.Event;
using StoresUI.Shared.Utils;
using StoreUI.Pages.Interfaces;
using StoreUI.Pages.Pages.CommonComponents.DashboardLayout;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace StoreUI.Pages.Pages.Events
{
    public partial class EventSelectionPopup
    {
        [Inject] private IDrawerService? DrawerService { get; set; }
        [CascadingParameter] private MudDialogInstance? MudDialog { get; set; }
        [Parameter] public string? DialogTitle { get; set; }
        [Inject] private IAppState? AppState { get; set; }
        [Inject] private IWidgetState? WidgetState { get; set; }
        private EventModel? _selectedEvent;
        private readonly EventModelComparer _eventModelComparer = new();
        [Parameter, EditorRequired]
        public List<EventModel> Events { get; set; } = [];
        private readonly DrawerModelComparer _drawerModelComparer = new();
        public bool IsLoading { get; set; }
        [Parameter]
        public EventModel? SelectedEvent { get; set; }
        private List<EventModel> AvailableEvents { get; set; } = [];

        protected override async Task OnInitializedAsync()
        {
            await GetSelectedLocationAndAvailableEvents();
        }
        /// <summary>
        /// Action on Savebutton clicked
        /// </summary>
        private async void Submit()
        {
            if (_selectedEvent == null)
                return;

            IsLoading = true;
            await InvokeAsync(StateHasChanged);

            var drawerUpdateRequest = new DrawerUpdateLocationRequest()
            {
                EventId = _selectedEvent?.EventId,
            };
            var response = await TerminalData.DataApi.DrawerUpdateCurrent(drawerUpdateRequest);

            if (response.IsSuccess)
            {
                DrawerService?.ApplyServerState(response.Data);
                MudDialog?.Close(DialogResult.Ok(true));
            }

            IsLoading = false;
            await InvokeAsync(StateHasChanged);
            
            MudDialog?.Close();
        }

        /// <summary>
        /// Cancel button action
        /// </summary>
        private void Cancel()
        {
            MudDialog?.Cancel();
        }


        /// <summary>
        /// This method fetched the available events based on selected location
        /// </summary>
        /// <returns></returns>
        private async Task GetSelectedLocationAndAvailableEvents()
        {
            IsLoading = true;
            await InvokeAsync(StateHasChanged);

            var currentDrawer = DrawerService?.CurrentDrawer;

            if (currentDrawer == null)
                return;

            var request = new EventSearchRequest
            {
                Limit = int.MaxValue,
                LocationId = currentDrawer.LocationId,
                DateTime = DateTime.UtcNow,
            };

            var response = await TerminalData.DataApi.EventSearch(request);

            if (response is { IsError: true })
            {
                return;
            }

            var events = response.Data?.ToList() ?? [];
            AvailableEvents = events;

            IsLoading = false;
            await InvokeAsync(StateHasChanged);
        }

        /// <summary>
        /// Handles the change of the selected event.
        /// Invokes the <see cref="SelectedEventChanged"/> event callback.
        /// </summary>
        /// <param name="value">The newly selected <see cref="EventModel"/> or null.</param>
        private async Task OnEventSelectionChanged(EventModel? value)
        {
            if (_eventModelComparer.Equals(_selectedEvent, value))
                return;

            _selectedEvent = value;
        }
    }
}
