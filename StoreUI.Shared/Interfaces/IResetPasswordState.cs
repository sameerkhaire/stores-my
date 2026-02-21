namespace StoreUI.Pages.Interfaces;

/// <summary>
/// Defines the contract for managing authentication state during password reset flows.
/// </summary>
public interface IResetPasswordState
{
    /// <summary>
    /// Gets or sets a value indicating whether the forgot password process has been initialized.
    /// </summary>
    bool ForgotPasswordInitialized { get; set; }

    /// <summary>
    /// Gets or sets the email address associated with the authentication state.
    /// </summary>
    string Email { get; set; }

    /// <summary>
    /// Gets or sets a value indicating whether the password reset has been confirmed.
    /// </summary>
    bool PasswordResetConfirmed { get; set; }

    /// <summary>
    /// Resets the authentication state to its default values.
    /// </summary>
    void Reset();
}