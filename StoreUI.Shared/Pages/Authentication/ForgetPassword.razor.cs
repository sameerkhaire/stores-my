using Couchbase.Protostellar.KV.V1;
using Microsoft.AspNetCore.Components;
using Microsoft.JSInterop;
using MudBlazor;
using StoreApi;
using StoreInterface.Models.Auth;
using StoresUI.Shared.Resources;
using StoresUI.Shared.Validations;
using StoreUI.Pages.Navigation;
using StoreUI.Pages.Pages.Base;

namespace StoreUI.Pages.Pages.Authentication;

public partial class ForgetPassword : NonAuthPageBase
{
    #region Fields

    /// <summary>
    /// Provides JavaScript interop functionality for browser operations.
    /// </summary>
    [Inject] private IJSRuntime? JsRuntime { get; set; }
    private bool IsForgetPasswordOptionsVisible { get; set; }
    private bool IsPhoneNumberAvailable { get; set; }
    private string? PhoneNumber { get; set; }
    #endregion

    #region Properties

    /// <summary>
    /// The HTML-formatted title for the forgot password page.
    /// </summary>
    private static string Title =>
        "<span style=\"color: #287F74;\">Forgot</span> Password ?";

    /// <summary>
    /// The email address entered by the user for password recovery.
    /// </summary>
    private ValidatableObject<string> Email { get; set; } = new()
    {
        Value = string.Empty
    };

    #endregion

    protected override void OnInitialized()
    {
        base.OnInitialized();
        AddValidations();
    }

    #region Commands

    /// <summary>
    /// Navigates back to the previous page and resets authentication state if available.
    /// </summary>
    private void OnBack()
    {
        if (IsForgetPasswordOptionsVisible)
        {
            IsForgetPasswordOptionsVisible = false;
            return;
        }
        //Auth state
        if (AuthState != null)
        {
            AuthState!.Reset();
        }

        NavigationManager?.NavigateTo(Routes.Auth.Login);
    }

    /// <summary>
    /// Sends a verification code to the user's email for password recovery.
    /// </summary>
    private async Task SendVerificationCode()
    {
        if (!Email.ValidateAll())
            return;

        SetLoading();

        var recoverPasswordRequest = new RecoverPasswordRequest
        {
            Email = Email.Value
        };

        var recoverResponse = await TerminalData.DataApi.AuthRecoverPassword(req: recoverPasswordRequest);

        if (recoverResponse.IsError)
        {
            SetLoading(false);

            //show dialog
            await ShowDialog(title: Strings.ResetPasswordError,
                contentText: recoverResponse.Error?.Message ?? string.Empty,
                showNegativeButton: false,
                positiveBtnText: Strings.Ok,
                negativeBtnText: null);

            return;
        }

        //Auth state
        if (AuthState != null)
        {
            AuthState!.ForgotPasswordInitialized = true;
        }

        SetLoading(false);

        if (Snackbar != null)
        {
            Snackbar.Configuration.PositionClass = Defaults.Classes.Position.BottomLeft;
            Snackbar?.Add(message: recoverResponse.Data?.Message ?? "Verification code sent",
                severity: Severity.Success);
        }

        //Navigate to the reset-password page
        NavigationManager?.NavigateTo($"{Routes.Auth.ResetPassword}?email={Email.Value}&type=1");
    }
    /// <summary>
    /// This method retrieves recovery options for a user based on their email address.
    /// </summary>
    /// <returns></returns>

    private async Task GetRecoveryOptions()
    {
        try
        {
            if (!Email.ValidateAll())
                return;

            SetLoading();

            var authPrePhoneRequest = new AuthTwoFactorPrePhoneRequest
            {
                TenantId = TerminalData.LocalTerminalConfig.TenantId,
                Email = Email.Value.ToString()
            };
            var res = await TerminalData.DataApi.AuthTwoFactorPrePhone(authPrePhoneRequest);

            if (res.IsError)
            {
                SetLoading(false);

                //show dialog
                await ShowDialog(title: "Recover Password Error",
                    contentText: res.Error?.Message ?? string.Empty,
                    showNegativeButton: false,
                    positiveBtnText: Strings.Ok,
                    negativeBtnText: null);

                return;
            }

            if (res.IsSuccess && res.Data != null && !string.IsNullOrEmpty(res.Data.PhoneNumber))
            {
                IsPhoneNumberAvailable = true;
                PhoneNumber = res.Data.PhoneNumber;
                IsForgetPasswordOptionsVisible = true;
            }
            else
            {
                await SendVerificationCode();
            }

        }
        catch (Exception ex)
        {
            SetLoading(false);
            //show dialog
            await ShowDialog(title: "Recover Password Error",
                contentText: ex.Message,
                showNegativeButton: false,
                positiveBtnText: Strings.Ok,
                negativeBtnText: null);
        }
        finally
        {
            SetLoading(false);
        }
    }


    /// <summary>
    /// Sends a verification code to the user's phone for password recovery.
    /// </summary>
    private async Task SendVerificationCodeToMobile()
    {
        try
        {
            if (PhoneNumber == null)
                return;
            // Send Verification Code to Phone
            var recoverPasswordRequest = new RecoverPasswordRequest
            {
                Email = Email.Value,
                RecoveryType = StoreInterface.Enums.TwoFactorAuthSources.Phone
            };

            var recoverResponse = await TerminalData.DataApi.AuthRecoverPassword(req: recoverPasswordRequest);

            if (recoverResponse.IsError)
            {
                SetLoading(false);

                //show dialog
                await ShowDialog(title: "Recover Password Error",
                    contentText: recoverResponse.Error?.Message ?? string.Empty,
                    showNegativeButton: false,
                    positiveBtnText: Strings.Ok,
                    negativeBtnText: null);

                return;
            }

            //Auth state
            if (AuthState != null)
            {
                AuthState!.ForgotPasswordInitialized = true;
            }

            SetLoading(false);

            if (Snackbar != null)
            {
                Snackbar.Configuration.PositionClass = Defaults.Classes.Position.BottomLeft;
                Snackbar?.Add(message: recoverResponse.Data?.Message ?? "Verification code sent",
                    severity: Severity.Success);
            }

            //Navigate to the reset-password page
            NavigationManager?.NavigateTo($"{Routes.Auth.ResetPassword}?email={Email.Value}&type=2&phone={PhoneNumber}");
        }
        catch (Exception ex)
        {
            await ShowDialog(title: "Error",
                contentText: ex.Message,
                showNegativeButton: false,
                positiveBtnText: Strings.Ok,
                negativeBtnText: null);
        }
        finally
        {
            SetLoading(false);
        }
    }
    #endregion

    /// <summary>
    /// Adds email validation rules to the email input field.
    /// </summary>
    private void AddValidations()
    {
        Email.Validations.Add(new MatchRegExRule
        {
            Pattern = AppStrings.AllowedEmailPattern,
            ValidationMessage = Strings.EnterValidEmail
        });
    }
}