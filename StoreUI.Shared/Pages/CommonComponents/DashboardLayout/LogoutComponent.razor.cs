using Microsoft.AspNetCore.Components;
using MudBlazor;
using StoreApi;
using StoreInterface.Models.User;
using StoreUI.Pages.Navigation;
using StoreUI.Pages.Pages.Authentication;
using StoreUI.Pages.Pages.Authentication.AuthenticatorApp;
using System.ComponentModel.DataAnnotations;
using StoreUI.Pages.Logging;
using StoreUI.Pages.Services.Sharing;
using System.Threading.Tasks;


namespace StoreUI.Pages.Pages.CommonComponents.DashboardLayout
{
    partial class LogoutComponent
    {
        [Inject] public IDialogService DialogService { get; set; }
        
        [Inject] private ILogService? LogService { get; set; }
        
        [Inject] private IShareService? ShareService { get; set; }

        [CascadingParameter] public MudDialogInstance? MudDialog { get; set; }

        /// <summary>
        /// Profileimage parameter use to show profile image.
        /// </summary>
        [Parameter]
        public string ProfileImage { get; set; } = string.Empty;
        //TODO use this property to show profile image in logout component.

        /// <summary>
        /// TenantName parameter use to show user name.
        /// </summary>
        [Parameter, Required]
        public string TenantName { get; set; } = string.Empty;

        /// <summary>
        /// TenantName parameter use to show user name.
        /// </summary>
        [Parameter, Required]
        public string TerminalName { get; set; } = string.Empty;

        /// <summary>
        /// UserName parameter use to show user name and location.
        /// </summary>
        [Parameter]
        public string UserName { get; set; } = string.Empty;



        public List<string> UserRoles { get; set; } = [];


        /// <summary>
        /// NavigationPath parameter use to nagivate on another page after logout.
        /// </summary>
        [Parameter, Required]
        public string NavigationPath { get; set; }


        /// <summary>
        /// OnClickOfLogout parameter use to perform action after click on button and return string value.
        /// </summary>
        [Parameter, Required]
        public EventCallback<string?> OnClickOfLogout { get; set; }

        /// <summary>
        /// Event callback to notify when the popover should be closed.
        /// </summary>
        [Parameter]
        public EventCallback OnClose { get; set; }

        public bool IsUserName { get; set; }

        private bool IsAuthenticatorAppConfigured { get; set; }

        /// <summary>
        /// The current responsive breakpoint for the layout.
        /// </summary>
        private Breakpoint CurrentBreakpoint { get; set; }

        /// <summary>
        /// Service for handling page navigation within the application.
        /// </summary>
        [Inject]
        protected NavigationManager? NavigationManager { get; set; }


        /// <summary>
        /// When user click on button then this method invoke.
        /// </summary>
        /// <returns></returns>
        public void OnClickOfLogoutButton()
        {
            if (OnClickOfLogout.HasDelegate)
            {
                _ = OnClickOfLogout.InvokeAsync(NavigationPath);
            }

            MudDialog?.Close();
        }


        /// <summary>
        /// OnInitialized use to set value in properties.
        /// </summary>
        protected async override void OnInitialized()
        {
            base.OnInitialized();
            IsUserName = UserName == string.Empty ? false : true;
            UserRoles = TerminalData.DataApi.StoreUser.RoleNames;
        }

        protected override async Task OnInitializedAsync()
        {
            await base.OnInitializedAsync();
            await VerifyAuthenticatorAppSetup();
        }

        private void OnBreakpointChanged(Breakpoint breakpoint)
        {
            CurrentBreakpoint = breakpoint;
        }

        private async Task OpenChangePasswordDialog()
        {
            if (CurrentBreakpoint != Breakpoint.Xs)
            {
                var options = new DialogOptions
                {
                    CloseButton = false,
                    MaxWidth = MaxWidth.Large,
                    FullWidth = false,
                    NoHeader = true
                };

                var dialog = DialogService.Show<ChangePassword>("", options: options);
                var result = await dialog.Result;
                if (!result.Canceled)
                {


                    var passwordChangedOptions = new DialogOptions
                    {
                        CloseButton = false,
                        MaxWidth = MaxWidth.Medium,
                        FullWidth = false,
                        NoHeader = true
                    };

                    var passwordChangeddialog = DialogService.Show<ChangePasswordConfirm>("", options: passwordChangedOptions);
                    await passwordChangeddialog.Result;

                }
            }
            else
            {
                NavigationManager?.NavigateTo(Routes.Auth.ChangePassword, replace: false);
            }
        }

        private async Task OpenAuthenticatorAppSetupDialog()
        {
            if (DialogService == null)
                return;

            await ClosePopover();

            var dialog = await DialogService.ShowAsync<AuthenticatorAppSetupDialog>(null, AuthenticatorAppSetupDialog.DefaultDialogOptions());

            var result = await dialog.Result;
            if (result is { Canceled: false })
            {

            }
        }

        private async Task VerifyAuthenticatorAppSetup()
        {

            var userId = TerminalData.DataApi.StoreUser.Email;

            var request = new UserIdRequest
            {
                UserId = userId
            };

            var response = await TerminalData.DataApi.UserGet(request);

            if (response.IsSuccess)
            {
                IsAuthenticatorAppConfigured = response?.Data?.AuthenticatorSetup ?? false;
                await InvokeAsync(StateHasChanged);
            }
            
        }

        private async Task OnLogShare()
        {
            try
            {
                if (LogService == null)
                    return;
                
                var fragments = await LogService.CollectFragmentsAsync();

                var fileFragment = fragments
                    .Where(f => f.TargetName == "FileLog")
                    .SelectMany(f => f.Files ?? [])
                    .OrderByDescending(f => f)
                    .FirstOrDefault();

                if (fileFragment == null)
                {
                    await DialogService.ShowMessageBox("No Logs", "No log files available to share.");
                    return;
                }
                
                if (ShareService == null)
                    return;
                
                await ShareService.ShareFileAsync(fileFragment, "i3Store Logs");
            }
            catch (Exception e)
            {
                Console.WriteLine(e);
            }
        }

        private async Task ClosePopover()
        {
            if (OnClose.HasDelegate)
                await OnClose.InvokeAsync();
        }
    }
}
