using StoreUI.Pages.Navigation;
using StoreUI.Pages.Pages.Base;

namespace StoreUI.Pages.Pages.Authentication;

public partial class ResetPasswordConfirm : NonAuthPageBase
{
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

    /// <summary>
    /// Resets the authentication state and navigates back to the login page.
    /// </summary>
    private void BackToLogin()
    {
        //Resetting Auth flow
        if (AuthState != null)
        {
            AuthState!.Reset();
        }
        
        NavigationManager?.NavigateTo(Routes.Auth.Login, replace: true);
    }

    #endregion
}