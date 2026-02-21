using Microsoft.AspNetCore.Components;
using MudBlazor;
using MudBlazor.Utilities;
using StoreApi;
using StoreInterface.Enums;
using StoresUI.Shared.Resources;
using StoreUI.Pages.Interfaces;
using StoreUI.Pages.Navigation;
using StoreUI.Pages.Pages.Base;

namespace StoreUI.Pages.Pages.Authentication.TwoFactor;

public partial class TwoFactorVerification : NonAuthPageBase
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
        "<span style=\"color: #287F74;\">Enter</span> Verification Code";

    /// <summary>
    /// The countdown time in seconds before the user can resend the verification code.
    /// </summary>
    private const int ResendCodeTimerSeconds = 60;

    /// <summary>
    /// Maximum number of verification attempts allowed before locking verification.
    /// </summary>
    private int MaxVerificationAttempts => TwoFactorService?.CurrentState?.MaxAttempts ?? 3;

    /// <summary>
    /// Tracks how many verification attempts (failed / invalid) have been made.
    /// </summary>
    private int VerificationAttempts => TwoFactorService?.CurrentState?.FailedAttempts ?? 0;

    /// <summary>
    /// Tracks how many verification attempts is remaining.
    /// </summary>
    private int RemainingVerificationAttempts => MaxVerificationAttempts - VerificationAttempts;

    /// <summary>
    /// Whether verification is locked due to too many failed attempts.
    /// </summary>
    private bool IsVerificationLocked => TwoFactorService?.CurrentState?.IsLockedOut ?? false;

    /// <summary>
    /// Whether the user can request another resend.
    /// </summary>
    private bool CanResend =>
        TwoFactorService?.CurrentState?.SelectedTwoFactorAuthSource != TwoFactorAuthSources.AuthenticatorApp;

    /// <summary>
    /// The currently selected two-factor authentication provider.
    /// </summary>
    private ITwoFactorProvider? SelectedTwoFactorProvider =>
        TwoFactorService?.CurrentState?.Providers
            .FirstOrDefault(p => p.TwoFactorAuthSources == TwoFactorService.CurrentState.SelectedTwoFactorAuthSource);

    /// <summary>
    /// The verification code input by the user.
    /// </summary>
    private string VerificationCode { get; set; } = string.Empty;

    /// <summary>
    /// Whether the user can proceed to verify the code.
    /// </summary>
    private bool CanVerify => !string.IsNullOrWhiteSpace(VerificationCode);

    /// <summary>
    /// Indicates if the entered verification code is invalid.
    /// </summary>
    private bool IsInvalidCode { get; set; }

    /// <summary>
    /// The message describing where the verification code was sent.
    /// </summary>
    private string CodeSendToMessageDescription =>
        TwoFactorService?.CurrentState?.SelectedProvider?.CodeSendToMessageDescription ?? string.Empty;

    private string VerifyButtonClass =>
        new CssBuilder("my-4")
        .AddClass("positive-green-enabled-button", CanVerify)
        .AddClass("positive-green-disabled-button", !CanVerify)
        .ToString();

    #endregion

    protected override async Task OnStoreInitializedAsync()
    {
        if (TwoFactorService is { CurrentState: null })
        {
            NavigationManager?.NavigateTo(Routes.Auth.Login, true);
            return;
        }
    }

    private async Task OnBack()
    {
        NavigateTo(Routes.Auth.Choose2FAMethod, replace: true);
    }

    /// <summary>
    /// Resends the two-factor authentication code using the currently selected authentication method.
    /// </summary>
    private async Task OnResendCode()
    {
        if (TwoFactorService is null || TwoFactorService.CurrentState is null)
            return;

        await IsBusyFor(async () =>
        {
            await ResetState();

            var response = await TwoFactorService.ResendAsync(TwoFactorService.CurrentState.SelectedTwoFactorAuthSource, CancellationToken.None);

            // error
            if (response.IsError)
            {
                await ShowDialog(title: "Resend Verification Code Error",
                    contentText: response.Error?.Message ?? string.Empty,
                    showNegativeButton: false,
                    positiveBtnText: Strings.Ok,
                    negativeBtnText: null);
                return;
            }

            // Success
            if (Snackbar != null)
            {
                Snackbar.Configuration.PositionClass = Defaults.Classes.Position.BottomLeft;
                Snackbar?.Add(message: response.Data?.Message ?? "Verification code sent",
                    severity: Severity.Success);
            }
        });
    }

    /// <summary>
    /// Confirms the two-factor authentication verification code entered by the user and initiates a new session upon
    /// successful verification.
    /// </summary>
    private async Task ConfirmVerificationCode()
    {
        if (!CanVerify || TwoFactorService is null || TwoFactorService.CurrentState is null)
            return;

        try
        {
            await IsBusyFor(async () =>
            {
                var response = await TwoFactorService.ConfirmAsync(TwoFactorService.CurrentState.SelectedTwoFactorAuthSource, VerificationCode, CancellationToken.None);

                // error
                if (response.IsError)
                {
                    // Invalid code
                    if (response.StatusCode == System.Net.HttpStatusCode.NotAcceptable)
                    {
                        IsInvalidCode = true;
                        await EnsureVerificationNotLocked();
                        return;
                    }

                    await ShowDialog(title: "Verification Code Error",
                        contentText: response.Error?.Message ?? string.Empty,
                        showNegativeButton: false,
                        positiveBtnText: Strings.Ok,
                        negativeBtnText: null);
                    return;
                }

                // Success
                IsInvalidCode = false;

                // Ensure Store User populated
                await EnsureStoreUserPopulatedAsync();

                if (AuthenticationService != null)
                    await AuthenticationService.StoreTokenAsync(TerminalData.DataApi.BearerToken);

                if (SessionLifecycleService != null)
                    await SessionLifecycleService.StartSessionAsync();

                TwoFactorService?.Reset();

                NavigateTo(Routes.NavRoutes.Home, replace: true);
            });
        }
        catch (Exception ex)
        {
            Console.WriteLine($"Error during verification: {ex.Message}");
        }
    }

    private static async Task EnsureStoreUserPopulatedAsync()
    {
        if (!string.IsNullOrEmpty(TerminalData.DataApi.StoreUser.Email))
            return;

        await TerminalData.DataApi.PopulateStoreUser();
    }

    /// <summary>
    /// Ensures that the verification process is not locked due to too many failed attempts.
    /// </summary>
    /// <remarks>
    /// If verification is locked, a dialog is shown to inform the user, and they are navigated back to the login page.
    /// </remarks>
    private async Task EnsureVerificationNotLocked()
    {
        if (IsVerificationLocked)
        {
            // Show lock dialog once when threshold reached
            await ShowDialog(
                title: "Too Many Attempts!",
                contentText: $"You have reached the maximum number of verification attempts ({MaxVerificationAttempts}). Please try log in again.",
                showNegativeButton: false,
                positiveBtnText: Strings.Ok,
                negativeBtnText: null);

            // Navigate back to login
            NavigateTo(Routes.Auth.Login, replace: true);
        }
    }

    /// <summary>
    /// Resets the verification state to its initial values.
    /// </summary>
    private async Task ResetState()
    {
        VerificationCode = string.Empty;
        IsInvalidCode = false;
        await InvokeAsync(StateHasChanged);
    }
}
