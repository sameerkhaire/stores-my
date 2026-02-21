using StoreUI.Pages.Interfaces;

namespace StoreUI.Pages.Pages.Authentication;

/// <summary>
/// Implements <see cref="IResetPasswordState"/> to manage authentication state for password reset flows.
/// </summary>
public class ResetPasswordState : IResetPasswordState
{
    /// <summary>
    /// Gets or sets a value indicating whether the forgot password process has been initialized.
    /// </summary>
    public bool ForgotPasswordInitialized { get; set; }
    
    /// <summary>
    /// Gets or sets the email address associated with the authentication state.
    /// </summary>
    public string Email { get; set; } = string.Empty;
    
    /// <summary>
    /// Gets or sets a value indicating whether the password reset has been confirmed.
    /// </summary>
    public bool PasswordResetConfirmed { get; set; }
    
    /// <summary>
    /// Resets the authentication state to its default values.
    /// </summary>
    public void Reset()
    {
        ForgotPasswordInitialized = false;
        Email = string.Empty;
        PasswordResetConfirmed = false;
    }
}