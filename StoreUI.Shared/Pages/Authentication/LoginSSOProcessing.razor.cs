using Microsoft.AspNetCore.Components;
using Nextended.Core.Extensions;
using StoreApi;
using StoreInterface.Models.Auth;
using StoresUI.Shared.Resources;
using StoreUI.Pages.Interfaces.Session;
using StoreUI.Pages.Interfaces;
using StoreUI.Pages.Navigation;
using StoreUI.Pages.Pages.Base;

namespace StoreUI.Pages.Pages.Authentication
{
    public partial class LoginSSOProcessing : NonAuthPageBase
    {
        /// <summary>
        /// Service for tracking the session lifecycle (login/logout/expiration).
        /// </summary>
        [Inject]
        protected ISessionLifecycleService? SessionLifecycleService { get; set; }

        [Inject] private ITwoFactorService? TwoFactorService { get; set; }

        /// <summary>
        /// Called by the Blazor framework during component initialization to process an
        /// incoming SSO (Single Sign-On) response.
        /// 
        /// Use:
        /// - Extracts the SSO code or error from the current URL query string.
        /// - If a valid SSO code is found, builds an <c>AuthSsoCodeRequest</c> and calls
        /// the backend via <c>TerminalData.DataApi.AuthSso</c>.
        /// - On successful response, refreshes terminal configuration, starts the user 
        /// session and navigates to the home page.
        /// - On failure (or missing code), shows an error dialog and navigates the user 
        /// back to the login page.
        /// 
        /// Called from:
        /// - The Blazor component lifecycle; this method overrides <c>OnInitializedAsync</c>
        /// and is invoked by the framework when the component is initialized.
        /// 
        /// Return value:
        /// - Returns a <c>Task</c> that completes when all initialization and SSO processing
        /// work (including API calls, dialogs, and navigation) has finished.
        /// </summary>
        protected override async Task OnStoreInitializedAsync()
        {
            await base.OnStoreInitializedAsync();
            var ssoCode = GetSsoCodeFromQuery();
            if (ssoCode != null && !string.IsNullOrEmpty(ssoCode.Item1))
            {
                AuthSsoCodeRequest request = new AuthSsoCodeRequest()
                {
                    Code = ssoCode.Item1,
                    TenantId = TerminalData.LocalTerminalConfig.TenantId,
                    TerminalId = TerminalData.LocalTerminalConfig.TerminalId,
                    TerminalAllocationKey = TerminalData.LocalTerminalConfig.TerminalAllocationKey,
                    TrialLogin = false
                };
                var response = await TerminalData.DataApi.AuthSso(request);
                if (response != null && response.IsSuccess && response.Data != null)
                {
                    await TerminalData.RefreshTerminalConfig();
                    await NavigateBasedOnTwoFactor(response.Data!);
                }
                else
                {
                    var value = await ShowDialog(Strings.LoginFailed, response?.Error?.Message ?? Strings.SomethingWentWrong, false, Strings.Ok, null);
                    NavigateUserToLogin();
                }
            }
            else
            {
                var value = await ShowDialog(Strings.LoginFailed, Strings.UnableToVerifyCreds, false, Strings.Ok, null);
                NavigateUserToLogin();
            }
        }

        /// <summary>
        /// Navigate the user to the login page.
        ///
        /// Use:
        /// - Redirects the browser to the application's login route and replaces the 
        /// current history entry.
        /// 
        /// From where it is being called:
        /// - Called within this component when SSO processing fails or the user needs
        /// to be returned to the login screen.
        /// </summary>
        private void NavigateUserToLogin()
        {
            NavigateTo(Routes.Auth.Login, true);
        }

        /// <summary>
        /// Extract the SSO code or error from the current navigation URI query string.
        ///
        /// Use:
        /// - Parses the current NavigationManager.Uri, reads "code" and "error" query
        /// parameters.
        /// - Returns a tuple where Item1 contains the SSO code (when present) and Item2
        /// contains an error (when present).
        /// 
        /// From where it is being called:
        /// - Called during component initialization (OnInitializedAsync) to obtain SSO
        /// response details after an external SSO redirect.
        /// 
        /// Return type:
        /// - Returns a Tuple&lt;string, string&gt;? where Item1=code and Item2=error;
        /// returns null if neither query parameter is present.
        /// </summary>
        /// 
        /// <returns>
        /// Tuple where Item1 is the SSO code (or empty), Item2 is the error (or empty);
        /// null if neither exists.
        /// </returns>
        private Tuple<string, string>? GetSsoCodeFromQuery()
        {
            try
            {
                var uri = new Uri(NavigationManager?.Uri ?? string.Empty);
                var queryParams = System.Web.HttpUtility.ParseQueryString(uri.Query);
                if (!queryParams["code"].IsNullOrEmpty())
                {
                    return Tuple.Create<string, string>(queryParams["code"] ?? string.Empty, string.Empty);
                }
                if (!queryParams["error"].IsNullOrEmpty())
                {
                    return Tuple.Create<string, string>(string.Empty, queryParams["error"] ?? string.Empty);
                }
                return null;
            }
            catch (Exception e)
            {
                Console.WriteLine("Exception : " + e.StackTrace);
                return null;
            }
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

        private static async Task EnsureStoreUserPopulatedAsync()
        {
            if (!string.IsNullOrEmpty(TerminalData.DataApi.StoreUser.Email))
                return;

            await TerminalData.DataApi.PopulateStoreUser();
        }

        public async Task InitializeTwoFactorAsync(LoginInfo loginInfo, CancellationToken ct)
        {
            if (TwoFactorService == null)
                return;

            try
            {
                await TwoFactorService
                    .RegisterProviders(loginInfo.TwoFactorOptions ?? [])
                    .StartAsync(loginInfo, ct);
            }
            catch (Exception ex)
            {
                Console.WriteLine("Error initializing two-factor service: " + ex.Message);
            }
        }
    }
}
