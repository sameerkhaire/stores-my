using Microsoft.AspNetCore.Components;
using MudBlazor;
using MudBlazor.Utilities;
using StoreApi;
using StoreInterface.Models.Auth;
using StoresUI.Shared.Validations;
using StoreUI.Pages.Components;
using StoreUI.Pages.Navigation;
using StoreUI.Pages.Pages.Base;
using Strings = StoresUI.Shared.Resources.Strings;

namespace StoreUI.Pages.Pages.Authentication;

public partial class ResetPassword : NonAuthPageBase
{
    #region Fields

    /// <summary>
    /// Reference to the verification code input field component.
    /// </summary>
    private VerificationCodeField? _verificationCodeField;

    /// <summary>
    /// The countdown time in seconds before the user can resend the verification code.
    /// </summary>
    private const int ResendCodeTimerSeconds = 60;

    [Inject] private ISnackbar? Snackbar { get; set; }

    #endregion

    #region Properties

    /// <summary>
    /// The email address associated with the password reset, supplied from the query string.
    /// </summary>
    [Parameter, SupplyParameterFromQuery(Name = "email")]
    public string Email { get; set; } = string.Empty;

    /// <summary>
    /// The type for password reset mode - 1 for Email, 2 for mobile
    /// </summary>
    [Parameter, SupplyParameterFromQuery(Name = "type")]
    public int ResetPasswordType { get; set; }

    [Parameter, SupplyParameterFromQuery(Name = "phone")]
    public string Phone { get; set; } = string.Empty;

    /// <summary>
    /// The HTML-formatted title for the reset password page.
    /// </summary>
    private static string Title =>
        "<span style=\"color: #287F74;\">Change</span> Password";

    private string ChangeMethodText =>
         ResetPasswordType switch
         {
             1 => Strings.ChangeEmailAddress,
             2 => Strings.UseEmailAddress,
             _ => ""
         };

    /// <summary>
    /// The verification code entered by the user.
    /// </summary>
    private ValidatableObject<string> VerificationCode { get; set; } = new()
    {
        Value = string.Empty
    };

    /// <summary>
    /// The new password entered by the user.
    /// </summary>
    private ValidatableObject<string> NewPassword { get; set; } = new()
    {
        Value = string.Empty
    };

    /// <summary>
    /// The confirmation of the new password entered by the user.
    /// </summary>
    private ValidatableObject<string> ConfirmNewPassword { get; set; } = new()
    {
        Value = string.Empty
    };

    /// <summary>
    /// Indicates whether <see cref="NewPassword"/> is visible in the input field.
    /// </summary>
    private bool IsNewPasswordVisible { get; set; }

    /// <summary>
    /// Gets the input type for <see cref="NewPassword"/> field based on visibility.
    /// </summary>
    private InputType NewPasswordInputType => IsNewPasswordVisible ? InputType.Text : InputType.Password;

    /// <summary>
    /// Gets the icon for toggling <see cref="NewPassword"/> visibility.
    /// </summary>
    private string NewPasswordAdornmentIcon =>
        IsNewPasswordVisible ? Icons.Material.Outlined.Visibility : Icons.Material.Outlined.VisibilityOff;

    /// <summary>
    /// Indicates whether <see cref="ConfirmNewPassword"/> is visible in the input field.
    /// </summary>
    private bool IsConfirmPasswordVisible { get; set; }

    /// <summary>
    /// Gets the input type for <see cref="ConfirmNewPassword"/> field based on visibility.
    /// </summary>
    private InputType ConfirmPasswordInputType => IsConfirmPasswordVisible ? InputType.Text : InputType.Password;

    /// <summary>
    /// Gets the icon for toggling <see cref="ConfirmNewPassword"/> visibility.
    /// </summary>
    private string ConfirmPasswordAdornmentIcon =>
        IsConfirmPasswordVisible ? Icons.Material.Outlined.Visibility : Icons.Material.Outlined.VisibilityOff;

    /// <summary>
    /// The current responsive breakpoint for the layout.
    /// </summary>
    private Breakpoint CurrentBreakpoint { get; set; } = Breakpoint.Always;

    #endregion

    #region Styles

    /// <summary>
    /// Gets the CSS class for the title label based on the current breakpoint.
    /// </summary>
    private string TitleClass =>
        new CssBuilder("title-label")
            .AddClass("sm", CurrentBreakpoint == Breakpoint.Sm)
            .AddClass("xs", CurrentBreakpoint == Breakpoint.Xs)
            .ToString();

    /// <summary>
    /// Gets the CSS class for the tenant info title based on the current breakpoint.
    /// </summary>
    private string TenantTitleClass =>
        new CssBuilder("tenant-info-title-style")
            .AddClass("xs", CurrentBreakpoint is Breakpoint.Xs or Breakpoint.Sm)
            .ToString();

    /// <summary>
    /// Gets the CSS class for the tenant info label based on the current breakpoint.
    /// </summary>
    private string TenantLabelClass =>
        new CssBuilder("tenant-info-label-style")
            .AddClass("xs", CurrentBreakpoint is Breakpoint.Xs or Breakpoint.Sm)
            .ToString();

    #endregion

    protected override void OnInitialized()
    {
        if (string.IsNullOrWhiteSpace(Email) || AuthState?.ForgotPasswordInitialized == false)
        {
            NavigationManager?.NavigateTo(Routes.Auth.Login, replace: true);
            return;
        }

        base.OnInitialized();
        AddValidations();
    }

    #region Commands

    /// <summary>
    /// Navigates back to the Forgot Password page.
    /// </summary>
    private void OnBack()
    {
        NavigationManager?.NavigateTo(Routes.Auth.ForgotPassword, replace: true);
    }

    /// <summary>
    /// Toggles the visibility of <see cref="NewPassword"/> input field.
    /// </summary>
    private async Task OnNewPasswordVisibility()
    {
        IsNewPasswordVisible = !IsNewPasswordVisible;
        await InvokeAsync(StateHasChanged);
    }

    /// <summary>
    /// Toggles the visibility of <see cref="ConfirmNewPassword"/> input field.
    /// </summary>
    private async Task OnConfirmPasswordVisibility()
    {
        IsConfirmPasswordVisible = !IsConfirmPasswordVisible;
        await InvokeAsync(StateHasChanged);
    }

    /// <summary>
    /// Change the user's password using the provided verification code and new password.
    /// </summary>
    private async Task ChangePasswordAsync()
    {
        if (!ValidateFields())
            return;

        SetLoading();

        var changePasswordRequest = new RecoverPasswordCompleteRequest
        {
            Password = NewPassword.Value,
            Email = Email.Trim(),
            RecoveryCode = VerificationCode.Value.Trim()
        };

        var response = await TerminalData.DataApi.AuthRecoverPasswordComplete(req: changePasswordRequest);

        if (response.IsError)
        {
            SetLoading(false);

            //show dialog
            await ShowDialog(title: Strings.ResetPasswordError,
                contentText: response.Error?.Message ?? string.Empty,
                showNegativeButton: false,
                positiveBtnText: Strings.Ok,
                negativeBtnText: null);

            return;
        }

        //success
        if (AuthState != null)
        {
            AuthState!.PasswordResetConfirmed = true;
        }

        SetLoading(false);

        //show change password success screen.
        NavigationManager?.NavigateTo(Routes.Auth.ResetPasswordConfirmation, replace: true);
    }

    /// <summary>
    /// Resends the verification code to the user's email address.
    /// </summary>
    private async Task OnResendCode()
    {
        if (string.IsNullOrEmpty(Email))
            return;

        SetLoading();

        var recoverPasswordRequest = new RecoverPasswordRequest
        {
            Email = Email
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

        SetLoading(false);

        // Restart the timer for the verification code field
        _verificationCodeField?.RestartTimer();

        //Display snackbar notification
        if (Snackbar != null)
        {
            Snackbar.Configuration.PositionClass = Defaults.Classes.Position.BottomLeft;
            Snackbar?.Add(message: Strings.VerificationCodeResent, Severity.Success);
        }
    }


    private void OnBreakpointChanged(Breakpoint breakpoint)
    {
        CurrentBreakpoint = breakpoint;
    }

    #endregion

    /// <summary>
    /// Adds validation rules to the <see cref="VerificationCode"/>, <see cref="NewPassword"/>, and <see cref="ConfirmNewPassword"/> fields.
    /// </summary>
    private void AddValidations()
    {
        VerificationCode.Validations.Add(new IsNotNullOrEmptyRule
        {
            ValidationMessage = Strings.EnterValidVerificationCode
        });

        NewPassword.Validations.Add(new IsValidPasswordRule
        {
            ValidationMessage = Strings.PasswordValidationMsg
        });

        ConfirmNewPassword.Validations.Add(new IsPasswordMatchRule(() => NewPassword.Value));
    }

    /// <summary>
    /// Validates all input fields and returns true if all are valid.
    /// </summary>
    /// <returns>True if all fields are valid; otherwise, false.</returns>
    private bool ValidateFields()
    {
        var isVerificationCodeValid = VerificationCode.ValidateAll();

        var isNewPasswordValid = NewPassword.ValidateAll();

        var isConfirmNewPasswordValid = ConfirmNewPassword.ValidateAll();

        return isConfirmNewPasswordValid && isNewPasswordValid && isVerificationCodeValid;
    }

    private string GetDesciptionBasedOnResetPasswordType()
    {
        return (ResetPasswordType switch
        {
            1 => string.Format(Strings.VerificationCodeSentToMailDesc, Email),
            2 => string.Format(Strings.VerificationCodeSentToMobileDesc, Phone),
            3 => "",
            _ => ""
        });
    }
}