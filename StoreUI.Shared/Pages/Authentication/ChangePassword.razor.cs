using Microsoft.AspNetCore.Components;
using Microsoft.JSInterop;
using MudBlazor;
using MudBlazor.Utilities;
using StoreApi;
using StoreInterface.Models.User;
using StoresUI.Shared.Resources;
using StoresUI.Shared.Validations;
using StoreUI.Pages.Components;
using StoreUI.Pages.Navigation;
using StoreUI.Pages.Pages.Base;

namespace StoreUI.Pages.Pages.Authentication;

public partial class ChangePassword : NonAuthPageBase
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

    [CascadingParameter] MudDialogInstance? MudDialog { get; set; }


    [Inject] protected IJSRuntime? JSRuntime { get; set; }

    #endregion

    #region Properties

    /// <summary>
    /// The HTML-formatted title for the reset password page.
    /// </summary>
    private static string Title =>
        "<span style=\"color: #287F74;\">Change</span> Password";

    /// <summary>
    /// The new password entered by the user.
    /// </summary>
    private ValidatableObject<string> NewPassword { get; set; } = new()
    {
        Value = string.Empty
    };

    /// <summary>
    /// The new password entered by the user.
    /// </summary>
    private ValidatableObject<string> CurrentPassword { get; set; } = new()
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
    /// Indicates whether <see cref="CurrentPassword"/> is visible in the input field.
    /// </summary>
    private bool IsCurrentPasswordVisible { get; set; }

    /// <summary>
    /// Gets the input type for <see cref="CurrentPassword"/> field based on visibility.
    /// </summary>
    private InputType CurrentPasswordInputType => IsCurrentPasswordVisible ? InputType.Text : InputType.Password;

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
    /// Gets the icon for toggling <see cref="NewPassword"/> visibility.
    /// </summary>
    private string CurrentPasswordAdornmentIcon =>
        IsCurrentPasswordVisible ? Icons.Material.Outlined.Visibility : Icons.Material.Outlined.VisibilityOff;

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
            .AddClass("font-20-weight-700")
            .AddClass("mb-2")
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


        base.OnInitialized();
        AddValidations();
    }

    #region Commands

    /// <summary>
    /// Navigates back to the Home page.
    /// </summary>
    private void OnBack()
    {
        _ = (JSRuntime?.InvokeVoidAsync("history.back"));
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
    /// Toggles the visibility of <see cref="NewPassword"/> input field.
    /// </summary>
    private async Task OnCurrentPasswordVisibility()
    {
        IsCurrentPasswordVisible = !IsCurrentPasswordVisible;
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
    /// Change the user's password using the current password and new password.
    /// </summary>
    private async Task ChangePasswordAsync()
    {

        if (!ValidateFields())
            return;

        SetLoading();

        var changePasswordRequest = new UserPasswordUpdateRequest
        {
            OldPassword = CurrentPassword.Value,
            NewPassword = NewPassword.Value
        };


        var response = await TerminalData.DataApi.UserUpdatePassword(req: changePasswordRequest);

        if (response.IsError)
        {
            SetLoading(false);

            if (Snackbar != null)
            {
                Snackbar.Configuration.PositionClass = Defaults.Classes.Position.BottomCenter;
                Snackbar?.Add(message: response.Error?.Message ?? string.Empty, Severity.Error);
            }

            return;
        }

        //success
        if (AuthState != null)
        {
            AuthState!.PasswordResetConfirmed = true;
        }

        SetLoading(false);

        if (CurrentBreakpoint != Breakpoint.Xs)
        {
            MudDialog?.Close(DialogResult.Ok(true));
        }
        else
        {
            //show change password success screen.
            NavigationManager?.NavigateTo(Routes.Auth.ChangePasswordConfirmation, replace: true);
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
        CurrentPassword.Validations.Add(new IsNotNullOrEmptyRule
        {
            ValidationMessage = Strings.EnterVaildCurrentPassword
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
        var isCurrentPasswordValid = CurrentPassword.ValidateAll();

        var isNewPasswordValid = NewPassword.ValidateAll();

        var isConfirmNewPasswordValid = ConfirmNewPassword.ValidateAll();

        return isConfirmNewPasswordValid && isNewPasswordValid;
    }

    protected virtual void Cancel()
    {
        MudDialog?.Cancel();
    }
}
