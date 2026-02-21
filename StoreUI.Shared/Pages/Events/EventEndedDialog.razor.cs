using Common.Utility.Comparers.Drawer;
using Microsoft.AspNetCore.Components;
using MudBlazor;
using StoreApi;
using StoreInterface.Models.Drawer;
using StoreUI.Pages.Interfaces;
using StoreUI.Pages.Pages.CommonComponents.DashboardLayout;

namespace StoreUI.Pages.Pages.Events
{
    public partial class EventEndedDialog
    {
        [CascadingParameter] private MudDialogInstance? MudDialog { get; set; }
        [Parameter] public string? DialogTitle { get; set; }
        [Parameter] public string? DialogMessage { get; set; }
        [Parameter] public string? EventName { get; set; }
        [Inject] private IWidgetState? WidgetState { get; set; }
        [Inject] private IAppState? AppState { get; set; }
        
        [Inject] private IDrawerService? DrawerService { get; set; }

        private readonly DrawerModelComparer _drawerModelComparer = new();
        private bool IsLoading { get; set; }
        [Inject]
        protected IDialogService? DialogService { get; set; }

        /// <summary>
        /// Action on Continue with no Event clicked
        /// </summary>
        private async void NoEventClicked()
        {
            try
            {
                IsLoading = true;
                await InvokeAsync(StateHasChanged);

                var drawerUpdateRequest = new DrawerUpdateLocationRequest()
                {
                    EventId = string.Empty,
                };
                var response = await TerminalData.DataApi.DrawerUpdateCurrent(drawerUpdateRequest);

                IsLoading = false;
                await InvokeAsync(StateHasChanged);

                if (response.IsSuccess)
                {
                    DrawerService?.ApplyServerState(response.Data);
                    MudDialog?.Close(DialogResult.Ok(true));
                }
                
            }
            catch(Exception ex)
            {
                Console.WriteLine($"Exception {ex.Message}");
            }
            finally
            {
                IsLoading = false;
                await InvokeAsync(StateHasChanged);
                MudDialog?.Close();
            }
        }

        /// <summary>
        /// Action on Continue with Same Event Clicked
        /// </summary>
        private void CurrentEventClicked()
        {
            MudDialog?.Close();
        }


        /// <summary>
        /// Action on Select New Event button click
        /// </summary>
        private async Task NewEventClicked()
        {
            if (DialogService == null)
                return;
            
            var dialog = await DialogService.ShowAsync<EventSelectionPopup>("", new DialogParameters<EventSelectionPopup>(), new DialogOptions
            {
                NoHeader = false,
                FullWidth = false,
                CloseButton = false,
                BackdropClick = false,
                CloseOnEscapeKey = false,
                MaxWidth = MaxWidth.Small,
                BackgroundClass = "background-blur-class"
            });
            
            var result = await dialog.Result;
            if (result is { Canceled: false }) 
                MudDialog?.Close(DialogResult.Ok(result.Data));
        }
    }
}
