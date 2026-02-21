using Microsoft.AspNetCore.Components;
using MudBlazor;
using NPOI.SS.Formula.Functions;
using StoreInterface.Enums;
using StoresUI.Shared.Resources;
using StoreUI.Pages.Interfaces;
using StoreUI.Pages.Navigation;
using StoreUI.Pages.Pages.Authentication.AuthenticatorApp;
using StoreUI.Pages.Pages.Base;

namespace StoreUI.Pages.Pages.Authentication.TwoFactor;

public partial class ChooseTwoFactorAuthSource : NonAuthPageBase
{

    #region Injected

    [Inject]
    private ITwoFactorService? TwoFactorService { get; set; }

    #endregion

    #region Properties

    /// <summary>
    /// The HTML-formatted title for the Authentication Method page.
    /// </summary>
    private static string Title =>
        "<span style=\"color: #287F74;\">Choose</span> Authentication Method";

    /// <summary>
    /// The login username from the TwoFactorState.
    /// </summary>
    private string LoginUser => TwoFactorService?.CurrentState?.LoginInfo?.Name ?? string.Empty;

    private IReadOnlySet<ITwoFactorProvider> TwoFactorProviders => TwoFactorService?.CurrentState?.Providers ?? new HashSet<ITwoFactorProvider>();

    #endregion

    private void OnBack()
    {
        NavigateTo(Routes.Auth.Login, replace: true);
    }

    protected override async Task OnStoreInitializedAsync()
    {
        if (TwoFactorService is { CurrentState: null })
        {
            NavigationManager?.NavigateTo(Routes.Auth.Login, replace: true);
            return;
        }
    }

    /// <summary>
    /// Send a verification code using the specified two-factor authentication source.
    /// </summary>
    /// <param name="authSources">The two-factor authentication source.</param>
    private async Task SendVerificationCode(TwoFactorAuthSources authSources)
    {
        await IsBusyFor(async () =>
        {
            try
            {
                if (TwoFactorService is null)
                    return;

                if (await IsRequiresSetupFor(authSources))
                {
                    await OpenSetupFor(authSources);
                    return;
                }

                var response = await TwoFactorService.IssueChallengeAsync(authSources, CancellationToken.None);

                //check error
                if (response.IsError)
                {
                    await ShowDialog(title: "Send Verification Code Error",
                        contentText: response.Error?.Message ?? string.Empty,
                        showNegativeButton: false,
                        positiveBtnText: Strings.Ok,
                        negativeBtnText: null);
                    return;
                }

                // Success
                if (Snackbar != null && authSources != TwoFactorAuthSources.AuthenticatorApp)
                {
                    Snackbar.Configuration.PositionClass = Defaults.Classes.Position.BottomLeft;
                    Snackbar?.Add(message: response.Data?.Message ?? "Verification code sent",
                        severity: Severity.Success);
                }

                NavigationManager?.NavigateTo(Routes.Auth.TwoFactorVerificationCode);

            }
            catch (Exception ex)
            {
                Console.WriteLine($"Error sending verification code. :: {ex.Message}");
            }
        });
    }

    /// <summary>
    /// Check if the specified two-factor authentication source requires setup.
    /// </summary>
    /// <param name="twoFactorAuthSources">The two-factor authentication source.</param>
    /// <returns>True if setup is required, otherwise false.</returns>
    private async Task<bool> IsRequiresSetupFor(TwoFactorAuthSources twoFactorAuthSources)
    {
        if (TwoFactorService is null)
            return false;

        var setupRequiredProviders = TwoFactorService.CurrentState?.RequiresSetupFor ?? new HashSet<ITwoFactorProvider>();

        if (setupRequiredProviders.Count == 0)
            return false;

        // Check if the provider is in the setup required list
        return setupRequiredProviders.Any(p => p.TwoFactorAuthSources == twoFactorAuthSources);
    }

    /// <summary>
    /// Open the setup dialog for the specified two-factor authentication source.
    /// </summary>
    /// <param name="twoFactorAuthSources">The two-factor authentication source.</param>
    private async Task OpenSetupFor(TwoFactorAuthSources twoFactorAuthSources)
    {
        if (twoFactorAuthSources == TwoFactorAuthSources.AuthenticatorApp)
        {
            await OpenAuthenticatorAppSetupDialog();
        }

        // Add other providers setup here as needed
    }

    /// <summary>
    /// Open the Authenticator App setup dialog.
    /// </summary>
    private async Task OpenAuthenticatorAppSetupDialog()
    {
        if (DialogService == null)
            return;

        var dialog = await DialogService.ShowAsync<AuthenticatorAppSetupDialog>(null, AuthenticatorAppSetupDialog.DefaultDialogOptions());

        var result = await dialog.Result;

        // If setup was completed, refresh the require setup state
        if (result is { Canceled: false } && TwoFactorService != null)
            await TwoFactorService.RefreshRequireSetupForAsync(TwoFactorAuthSources.AuthenticatorApp, CancellationToken.None);
    }
}
