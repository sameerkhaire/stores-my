using Microsoft.AspNetCore.Components;
using Microsoft.JSInterop;
using MudBlazor;
using StoreUI.Pages.Navigation;
using StoreUI.Pages.Pages.Base;

namespace StoreUI.Pages.Pages.Authentication;

public partial class ChangePasswordConfirm : NonAuthPageBase
{
    [CascadingParameter] MudDialogInstance? MudDialog { get; set; }


    [Inject] protected IJSRuntime? JSRuntime { get; set; }

    /// <summary>
    /// The current responsive breakpoint for the layout.
    /// </summary>
    private Breakpoint CurrentBreakpoint { get; set; } = Breakpoint.Always;
    /// <summary>
    /// Initializes the component and redirects to the login page if the password reset is not confirmed.
    /// </summary>

    protected override void OnInitialized()
    {
        if (AuthState?.PasswordResetConfirmed == false)
        {
            NavigationManager?.NavigateTo(Routes.Auth.Login, replace: true);
            return;
        }

        base.OnInitialized();
    }

    #region Commands

    private void OnBreakpointChanged(Breakpoint breakpoint)
    {
        CurrentBreakpoint = breakpoint;
    }

    /// <summary>
    /// Resets the authentication state and navigates back to the Home page.
    /// </summary>
    private void BackToLogin()
    {
        //Resetting Auth flow
        if (AuthState != null)
        {
            AuthState!.Reset();
        }

        if (CurrentBreakpoint != Breakpoint.Xs)
        {
            MudDialog?.Cancel();
        }
        else
        {
            //show change password success screen.
            _ = (JSRuntime?.InvokeVoidAsync("history.back"));
        }


    }

    #endregion
}