using Common.Utility.Barcode.Policy;
using Common.Utility.Models;
using Common.Utility.Models.Configs;
using EmbeddedApiInterface.Service;
using Microsoft.AspNetCore.Components;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Options;
using Microsoft.JSInterop;
using MudBlazor;
using StoreApi;
using StoreInterface.Models.Auth;
using StoreInterface.Models.Terminal;
using StoresUI.Shared;
using StoresUI.Shared.Resources;
using StoresUI.Shared.Utils;
using StoresUI.Shared.Validations;
using StoreUI.Pages.Interfaces;
using StoreUI.Pages.Navigation;
using StoreUI.Pages.Pages.Base;
using System.Net;
using Nextended.Core.Extensions;

// Enum to represent authentication mode
internal enum AuthMode
{
    Register,
    Login
}

namespace StoreUI.Pages.Pages
{
    public partial class Login : NonAuthPageBase
    {
        // Injected services
        [Inject] public IHostEnvironment HostEnvironment { get; set; }
        [Inject] IDialogService? DialogService { get; set; }
        [Inject] IBarcodeHelper? BarcodeHelper { get; set; }
        [Inject] IOptions<ApiSettings>? ApiSettings { get; set; }
        [Inject] IJSRuntime JSRuntime { get; set; }
        [Inject] ISnackbar? Snackbar { get; set; }
        [Inject] private NavigationManager NavigationManager { get; set; }


        /// <summary>
        /// Service for launching URLs.
        /// </summary>
        [Inject]
        protected IUrlService? UrlService { get; set; }

        [Inject] private ITwoFactorService? TwoFactorService { get; set; }

        public List<string> AutoFilCredentialForTenants { get; set; } = ["localhost", "dev", "qa"];

        /// <summary>
        /// Indicates whether Single Sign-On (SSO) is required for authentication.
        /// - This parameter is a boolean property used to determine if SSO login 
        /// options should be presented to the user.
        /// - It is set based on the response from the SSO options API and controls
        /// the login UI flow.
        /// - Used in <see cref="FetchSsoOptions"/> to set its value, and referenced
        /// in <see cref="GetTitle"/> to adjust the page title and login options.
        /// </summary>
        private bool IsSsoRequired { get; set; } = false;

        /// <summary>
        /// Holds the list of available SSO providers for authentication.
        /// - This parameter is a collection of <see cref="SsoProviderInfo"/> 
        /// objects representing external SSO providers.
        /// - It is used to display SSO login options to the user when SSO is 
        /// required.
        /// - Populated in <see cref="FetchSsoOptions"/> and referenced in the 
        /// login page UI to render SSO provider buttons.
        /// </summary>
        private List<SsoProviderInfo> SsoProviders { get; set; } = new();
        
        [Inject] private ILogger<Login> Logger { get; set; }
        
        #region Properties

        // Holds QR code data for terminal registration
        private ValidatableObject<string> QrCodeData { get; set; } = new()
        {
            Value = string.Empty
        };

        // Current authentication mode (login or register)
        private AuthMode AuthMode { get; set; } = AuthMode.Login;

        // User email/username
        private ValidatableObject<string> UserName { get; set; } = new()
        {
            Value = string.Empty
        };

        // User password
        private ValidatableObject<string> Password { get; set; } = new()
        {
            Value = string.Empty
        };

        /// <summary>
        /// Indicates whether the password is visible in the UI.
        /// </summary>
        private bool IsPasswordVisible { get; set; }

        #endregion

        /// <summary>
        /// Hides the app bar on the login page if present.
        /// </summary>
        
        protected override void OnInitialized()
        {
            if (MainLayout != null)
            {
                MainLayout.ShowAppBar = false;
            }
            base.OnInitialized();
        }

        /// <summary>
        /// Initializes the page, sets up barcode handler, validations, and mock credentials if running in browser.
        /// </summary>
        protected override async Task OnInitializedAsync()
        {
            await base.OnInitializedAsync();
            await IsBusyFor(async () =>
            {
                // Remove previous handler to avoid duplicate events
                BarcodeHelper!.BarcodeResultHandler -= BarcodeHelper_BarcodeResultHandler;
                BarcodeHelper.BarcodeResultHandler += BarcodeHelper_BarcodeResultHandler;

                AddValidations();

                // Use mock credentials in browser (for debugging)
                // #if DEBUG
                if (OperatingSystem.IsBrowser())
                {
                    InitialisedWithMockCredentials();
                }
                // #endif

                CheckAuthMode();
                await FetchSsoOptions();
                return Task.CompletedTask;
            });
            
            Logger.LogDebug("Login page initialized.");
        }

        /// <summary>
        /// Sets mock credentials for browser debugging if running on known tenants.
        /// </summary>
        private void InitialisedWithMockCredentials()
        {
            var apiSettings = ApiSettings?.Value;
            var apiUrl = apiSettings?.BaseUrl;
            var baseUrl = HostEnvironment.BaseAddress;
            var subdomain = GetSubdomain(baseUrl);
            Console.WriteLine("ApiUrl" + apiUrl);
            Console.WriteLine("BaseUrl" + baseUrl);
            Console.WriteLine("SubDomain" + subdomain);
#if DEBUG
            if (baseUrl.Contains("localhost", StringComparison.InvariantCultureIgnoreCase) || baseUrl.Contains("172"))
            {
                subdomain = "localhost";
            }
#endif
            if (string.IsNullOrEmpty(apiUrl) || string.IsNullOrEmpty(subdomain))
            {
                return;
            }

            // Use dev credentials for localhost, otherwise use subdomain
            var effectiveSubdomain = subdomain == "localhost" ? "dev" : subdomain;
            if (AutoFilCredentialForTenants.Contains(subdomain))
            {
                UserName.Value = $"web{effectiveSubdomain}@i3verticals.com";
                if (AutoFilCredentialForTenants.Where(t => t != "qa").Contains(subdomain))
                {
                    Password.Value = "Store@123456";
                }
                else
                {
                    Password.Value = "Store1234!";
                }
            }
        }

        /// <summary>
        /// Extracts the subdomain from the given base address.
        /// </summary>
        private string GetSubdomain(string baseAddress)
        {
            var uri = new Uri(baseAddress);
            var hostParts = uri.Host.Split('.');

            // Assuming subdomain.domain.tld (e.g., dev.i3store.com)
            if (hostParts.Length > 2)
            {
                return hostParts[0]; // First part is subdomain
            }

            // No subdomain
            return string.Empty;
        }

        /// <summary>
        /// Handles terminal registration and login using QR code.
        /// </summary>
        public async Task InitializeTerminal()
        {
            if (!ValidateFields())
                return;

            await IsBusyFor(async () =>
            {
                // Parse QR code for allocation code
                var terminalAllocationCode = TerminalData.ParseQrCodeData(QrCodeData.Value.Trim());

                if (terminalAllocationCode == string.Empty)
                {
                    await ShowDialog($"Invalid QR code", "The scanned QR code is invalid or unreadable", false,
                        Strings.Ok, null);
                    return;
                }

                // Login to the tenant
                var loginResponseWrapper = await TerminalData.DataApi.AuthUser(
                    new AuthenticateUserRequest()
                    {
                        Email = UserName.Value.Trim(),
                        Password = Password.Value.Trim(),
                        TenantId = TerminalData.LocalTerminalConfig.TenantId
                    });

                if (loginResponseWrapper.IsError)
                {
                    TerminalData.LocalTerminalConfig.TerminalId = "";
                    await HandleLoginError(loginResponseWrapper);
                    return;
                }

                // Complete the terminal allocation
                var allocate = await TerminalData.DataApi
                    .TerminalCompleteAllocation(new TerminalCompleteAllocationRequest()
                    {
                        AllocationCode = terminalAllocationCode,
                        TerminalId = TerminalData.LocalTerminalConfig.TerminalId
                    });

                if (allocate.IsError)
                {
                    TerminalData.LocalTerminalConfig.TerminalId = "";
                    TerminalData.DataApi.AuthLogout();

                    await ShowDialog(Strings.LoginFailed, $"Terminal allocation failed: {allocate.Error!.Message}",
                        false, Strings.Ok,
                        null);
                    return;
                }

                // Update the config with allocation data
                TerminalData.CompleteTerminalAllocation(allocate!.Data!).Wait();

                // Promote the login to this terminal.
                var reLogin = await TerminalData.DataApi.AuthRenew(
                    new RenewAuthenticationRequest()
                    {
                        TenantId = TerminalData.LocalTerminalConfig.TenantId,
                        TerminalAllocationKey = TerminalData.LocalTerminalConfig.TerminalAllocationKey,
                        TerminalId = TerminalData.LocalTerminalConfig.TerminalId
                    });

                if (reLogin.IsError)
                {
                    TerminalData.LocalTerminalConfig.TerminalId = "";
                    TerminalData.DataApi.AuthLogout();

                    await ShowDialog(Strings.LoginFailed,
                        $"Failed to promote user to the terminal: {reLogin.Error!.Message}", false,
                        Strings.Ok, null);

                    return;
                }


                await NavigateBasedOnTwoFactor(loginResponseWrapper.Data!);
            });
        }

        /// <summary>
        /// Handles terminal login (without registration step).
        /// </summary>
        public async Task TerminalLogin()
        {
            if (!ValidateFields())
                return;

            await IsBusyFor(async () =>
            {
                // Login 
                var loginResponseWrapper = await TerminalData.DataApi.AuthUser(
                    new AuthenticateUserRequest
                    {
                        Email = UserName.Value.Trim(),
                        Password = Password.Value,
                        TenantId = TerminalData.LocalTerminalConfig.TenantId,
                        TerminalId = TerminalData.LocalTerminalConfig.TerminalId,
                        TerminalAllocationKey = TerminalData.LocalTerminalConfig.TerminalAllocationKey
                    });

                if (loginResponseWrapper.IsError)
                {
                    await HandleLoginError(loginResponseWrapper);
                    return;
                }

                await TerminalData.RefreshTerminalConfig();

                await NavigateBasedOnTwoFactor(loginResponseWrapper.Data!);
            });
         }

        public async Task NavigateBasedOnTwoFactor(AuthenticateUserResponse userResponse)
        {
            if (userResponse.LoginInfo.TwoFactorRequired && !userResponse.LoginInfo.TwoFactorOptions.IsNullOrEmpty())
            {
                await InitializeTwoFactorAsync(userResponse.LoginInfo, CancellationToken.None);

                NavigationManager.NavigateTo(Routes.Auth.Choose2FAMethod);
            }
            else
            {
                await EnsureStoreUserPopulatedAsync();

                if (AuthenticationService != null)
                    await AuthenticationService.StoreTokenAsync(TerminalData.DataApi.BearerToken);

                if (SessionLifecycleService != null)
                    await SessionLifecycleService.StartSessionAsync();

                // Navigate to home page
                NavigateTo(Routes.NavRoutes.Home, replace: true);
            }
        }

        public async Task InitializeTwoFactorAsync(LoginInfo loginInfo, CancellationToken ct)
        {
            if (TwoFactorService == null)
                return;

            try
            {
                //For Testing purpose only
                /*var tempOptions = new HashSet<TwoFactorAuthSources> {
                    TwoFactorAuthSources.Email,
                    TwoFactorAuthSources.Phone,
                    TwoFactorAuthSources.AuthenticatorApp };*/

                await TwoFactorService
                    .RegisterProviders(loginInfo.TwoFactorOptions ?? [])
                    .StartAsync(loginInfo, ct);
            } catch (Exception ex)
            {
                Console.WriteLine("Error initializing two-factor service: " + ex.Message);
            }
        }

        private static async Task EnsureStoreUserPopulatedAsync()
        {
            if (!string.IsNullOrEmpty(TerminalData.DataApi.StoreUser.Email))
                return;

            await TerminalData.DataApi.PopulateStoreUser();
        }

        /// <summary>
        /// Handles login errors and shows appropriate dialog. If terminal is no longer active, prompts for re-registration.
        /// </summary>
        private async Task HandleLoginError(ResponseWrapper<AuthenticateUserResponse> response)
        {
            if (response.StatusCode == HttpStatusCode.Gone || response.StatusCode == HttpStatusCode.NotFound)
            {
                var result = await ShowDialog(Strings.LoginFailed, Strings.TerminalNoLongerActiveMessage, true,
                    $"{Strings.Register} {Strings.Terminal}", Strings.Cancel);
                if (result)
                {
                    await TerminalData.ClearTerminalAllocation();
                    CheckAuthMode();
                    ResetInpuFields();
                    _ = InvokeAsync(StateHasChanged);
                }
            }
            else
            {
                await ShowDialog(Strings.LoginFailed, response.Error!.Message, false, Strings.Ok, null);
            }
        }

        /// <summary>
        /// Resets the input fields for username, password, and QR code data to empty strings.
        /// </summary>
        private void ResetInpuFields()
        {
            UserName.Value = string.Empty;
            Password.Value = string.Empty;
            QrCodeData.Value = string.Empty;
        }

        /// <summary>
        /// Sets authentication mode based on terminal/server state.
        /// </summary>
        private void CheckAuthMode()
        {
            AuthMode = !TerminalData.StoreDataStatus.ServerPresent ||
                       string.IsNullOrEmpty(TerminalData.LocalTerminalConfig.TerminalId)
                ? AuthMode.Register
                : AuthMode.Login;
        }

        /// <summary>
        /// Fetches Single Sign-On (SSO) options for the current tenant to determine 
        /// if SSO login is required and to retrieve available SSO providers.
        /// - This method is used to update the login page UI with SSO options.
        /// - It is called from <see cref="OnInitializedAsync"/> during page 
        /// initialization.
        /// </summary>
        private async Task FetchSsoOptions()
        {
            var request = new SsoGetRequest() { TenantId = TerminalData.LocalTerminalConfig.TenantId };
            ResponseWrapper<SsoGetResponse> response = await TerminalData.DataApi.SsoGet(request);
            if (response != null && response.IsSuccess && response.Data != null)
            {
                IsSsoRequired = response.Data.SsoRequired;
                SsoProviders = response.Data.SsoProviders ?? [];
                await InvokeAsync(StateHasChanged);
            }
            else
            {
                await ShowDialog(title: Strings.LoginFailed,
                    contentText: response?.Error?.Errors.FirstOrDefault()?.Message ?? Strings.SomethingWentWrong,
                    showNegativeButton: false,
                    positiveBtnText: Strings.Ok,
                    negativeBtnText: null);
            }
        }

        /// <summary>
        /// Handles the click event for the SSO login button.
        /// - This method is used to initiate navigation to the SSO 
        /// provider's login URL when the user selects an SSO option.
        /// - It is called from the login page UI when an SSO provider
        /// button is clicked.
        /// This method does not return a value (void).
        /// </summary>
        /// 
        /// <param name="url">
        /// The SSO provider login URL to navigate to.
        /// </param>
        private async Task OnClickOfSsoLoginButton(string url)
        {
            var Url = WebUtility.UrlDecode(url);
            Console.WriteLine("URL is : => \n\n"+ Url);
            NavigationManager.NavigateTo(Url, false, true);
            await InvokeAsync(StateHasChanged);
        }

        /// <summary>
        /// Returns the page title based on authentication mode.
        /// </summary>
        private string GetTitle()
        {
            return AuthMode == AuthMode.Register
                ? $"<span style=\"color: {AppColors.SecondaryGreen};\">{Strings.Register}</span> {Strings.YourTerminal}"
                : (
                    IsSsoRequired 
                        ? $"<span style=\"color: {AppColors.SecondaryGreen};\">{Strings.Login}</span> {Strings.WithSSO}" 
                        : $"<span style=\"color: {AppColors.SecondaryGreen};\">{Strings.Login}</span> {Strings.ToYourAccount}"
                );
        }

        /// <summary>
        /// Gets the input type for the password field (text or password).
        /// </summary>
        private InputType GetInputTypeForPassword()
        {
            return IsPasswordVisible ? InputType.Text : InputType.Password;
        }

        /// <summary>
        /// Gets the icon for the password field adornment.
        /// </summary>
        private string GetAdornmentIconForPassword()
        {
            return IsPasswordVisible ? Icons.Material.Outlined.Visibility : Icons.Material.Outlined.VisibilityOff;
        }

        /// <summary>
        /// Toggles password visibility and updates the UI.
        /// </summary>
        private async Task OnClickOfPasswordVisibility()
        {
            IsPasswordVisible = !IsPasswordVisible;
            await InvokeAsync(StateHasChanged);
        }

        /// <summary>
        /// Opens the barcode scanner popup for QR code scanning.
        /// </summary>
        private void OnScanQRCode()
        {
            if (BarcodeHelper != null)
            {
                var policy = BarcodeScanPolicies.DecodeAll();

                BarcodeHelper.OpenBarCodeScanner(
                    showFilePicker: false,
                    onScanOfBarcode: EventCallback.Factory.Create<string>(this, OnScanOfBarcode),
                    policy: policy);
            }
        }

        /// <summary>
        /// Handles barcode scan result and updates QR code data.
        /// </summary>
        private void OnScanOfBarcode(string barcode)
        {
            QrCodeData.Value = barcode;
            StateHasChanged();
        }

        /// <summary>
        /// Adds validation rules to input fields for QR code, email, and password.
        /// </summary>
        private void AddValidations()
        {
            QrCodeData.Validations.Add(new IsNotNullOrEmptyRule
            {
                ValidationMessage = Strings.PleaseEnterQRCode
            });

            UserName.Validations.Add(new IsNotNullOrEmptyRule
            {
                ValidationMessage = Strings.PleaseEnterEmailId
            });
            Password.Validations.Add(new IsNotNullOrEmptyRule
            {
                ValidationMessage = Strings.PleaseEnterPassword
            });
        }

        /// <summary>
        /// Validates all input fields and returns true if all are valid.
        /// </summary>
        private bool ValidateFields()
        {
            var emailValid = UserName.ValidateAll();
            var passwordValid = Password.ValidateAll();
            var qrValid = AuthMode != AuthMode.Register || QrCodeData.ValidateAll();

            return emailValid && passwordValid && qrValid;
        }

        /// <summary>
        /// Handles barcode scan result event from BarcodeHelper and updates the UI or shows error dialog.
        /// </summary>
        private async void BarcodeHelper_BarcodeResultHandler(object? sender, BarcodeResult e)
        {
            if (e is null)
                return;

            if (e.IsSuccess)
            {
                QrCodeData.Value = e.Data;
                await InvokeAsync(StateHasChanged);
            }
            else
            {
                await ShowDialog(title: Strings.InvalidBarcode,
                    contentText: e.Message ?? Strings.UnknownError,
                    showNegativeButton: false,
                    positiveBtnText: Strings.Ok,
                    negativeBtnText: null);
            }
        }

        /// <summary>
        /// Navigates to the forgot password page.
        /// </summary>
        private void ForgotPassword()
        {
            NavigationManager.NavigateTo(Routes.Auth.ForgotPassword);
        }

        /// <summary>
        /// Unregisters barcode handler on dispose to prevent memory leaks.
        /// </summary>
        protected override void UnregisterEvents()
        {
            base.UnregisterEvents();
            if (BarcodeHelper != null)
            {
                BarcodeHelper.BarcodeResultHandler -= BarcodeHelper_BarcodeResultHandler;
            }
        }

        /// <summary>
        /// Displays an informational dialog about Single Sign-On (SSO) to the user.
        /// - This method is used to show details about SSO when the user clicks the SSO info icon on the login page.
        /// - It is called from the login page UI when the SSO info icon is clicked.
        /// - No parameters are accepted.
        /// - The method does not return any value (void).
        /// </summary>
        private async Task OnClickOfSsoInfoIcon()
        {
            await ShowDialog(Strings.SsoWithFullName, Strings.SsoInfoText, false, Strings.Ok, null);
        }
    }
}