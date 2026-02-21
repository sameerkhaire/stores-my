using EmbeddedApiInterface.Responses;
using EmbeddedApiInterface.Service;
using StoreInterface.Enums;
using StoreInterface.Models.Auth;

namespace StoreUI.Pages.Interfaces;

/// <summary>
/// Defines the contract for a two-factor authentication provider.
/// </summary>
public interface ITwoFactorProvider
{
    /// <summary>
    /// The enum value uniquely identifying this provider type.
    /// </summary>
    TwoFactorAuthSources TwoFactorAuthSources { get; }

    /// <summary>
    /// Display name suitable for UI labels (e.g. "Email", "SMS", "Authenticator App").
    /// </summary>
    string DisplayName { get; }

    /// <summary>
    /// Primary description explaining how the method works.
    /// </summary>
    string Description { get; }

    /// <summary>
    /// Optional secondary description (e.g. masked destination: user@example.com / ***1234).
    /// </summary>
    string? SecondaryDescription { get; }

    /// <summary>
    /// Description used when sending the code (e.g. "We have sent a code to {0}").
    /// </summary>
    string CodeSendToMessageDescription { get; }

    /// <summary>
    /// Icon identifier used by the UI (from an icon set or asset catalog).
    /// </summary>
    string Icon { get; }

    /// <summary>
    /// Indicates whether a challenge can be resent for this provider.
    /// </summary>
    bool CanResend { get; }

    /// <summary>
    /// Indicates whether additional setup is required for this provider before Issue Challenge.
    /// </summary>
    bool IsSetupRequired { get; }

    /// <summary>
    /// Attempts to activate the provider for the current authentication flow.
    /// Only providers that successfully activate will take part in the two-factor process.
    /// If activation fails, the provider is skipped.
    /// </summary>
    /// <param name="loginInfo">Information about the user and their login context, required for activation.</param>
    /// <param name="ct">A cancellation token used to cancel the activation process.</param>
    /// <returns>
    /// A task that returns <c>true</c> if the provider was successfully activated and should participate
    /// in the current flow; otherwise, <c>false</c>.
    /// </returns>
    Task<bool> ActivateAsync(LoginInfo loginInfo, CancellationToken ct);

    /// <summary>
    /// Checks if the provider setup has been completed for the user.
    /// Only relevant if <see cref="IsSetupRequired"/> is true.
    /// </summary>
    /// <param name="loginInfo">>The login credentials and related information required to authenticate.</param>
    /// <param name="ct">A cancellation token that can be used to cancel the activation operation.</param>
    /// <returns>A boolean indicating whether provider setup is completed or not</returns>
    Task<bool> IsSetupCompletedAsync(LoginInfo loginInfo, CancellationToken ct);

    /// <summary>
    /// Issues the 2FA challenge (send code, prepare TOTP, etc.).
    /// </summary>
    /// <param name="loginInfo">Login context.</param>
    /// <param name="ct">Cancellation token.</param>
    /// <returns>Wrapper containing status / message response.</returns>
    Task<ResponseWrapper<MessageResponse>> IssueChallengeAsync(LoginInfo loginInfo, CancellationToken ct);

    /// <summary>
    /// Confirms the user-supplied verification input with the backend service.
    /// </summary>
    /// <param name="loginInfo">Login context.</param>
    /// <param name="userInput">Verification code or credential supplied by user.</param>
    /// <param name="ct">Cancellation token.</param>
    /// <returns>Authentication response wrapper.</returns>
    Task<ResponseWrapper<AuthenticateUserResponse>> ConfirmAsync(LoginInfo loginInfo, string userInput, CancellationToken ct);

    /// <summary>
    /// Resends the challenge if supported (e.g. re-send email or SMS code).
    /// </summary>
    /// <param name="loginInfo">Login context.</param>
    /// <param name="ct">Cancellation token.</param>
    /// <returns>Wrapper containing resend status.</returns>
    Task<ResponseWrapper<MessageResponse>> ResendAsync(LoginInfo loginInfo, CancellationToken ct);
}
