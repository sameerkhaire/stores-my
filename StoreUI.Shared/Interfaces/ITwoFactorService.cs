using EmbeddedApiInterface.Responses;
using EmbeddedApiInterface.Service;
using StoreInterface.Enums;
using StoreInterface.Models.Auth;
using StoreUI.Pages.Pages.Authentication.TwoFactor;
using StoreUI.Pages.Services;

namespace StoreUI.Pages.Interfaces;

/// <summary>
/// Abstraction for orchestrating the two-factor authentication flow lifecycle.
/// </summary>
public interface ITwoFactorService
{
    /// <summary>
    /// Current two-factor flow state (null until <see cref="StartAsync"/> is invoked).
    /// </summary>
    TwoFactorFlowState? CurrentState { get; }

    /// <summary>
    /// Registers provider types (order preserved) that will participate in the flow.
    /// Must be called before <see cref="StartAsync"/>.
    /// </summary>
    /// <param name="twoFactorAuthSources">Enumeration of provider sources to include.</param>
    /// <returns>Fluent reference to the underlying concrete service for chaining.</returns>
    TwoFactorService RegisterProviders(IReadOnlySet<TwoFactorAuthSources> twoFactorAuthSources);

    /// <summary>
    /// Initializes the flow with the supplied login context and performs any required provider pre-initialization.
    /// </summary>
    /// <param name="loginInfo">Authenticated user's login information.</param>
    /// <param name="ct">Cancellation token.</param>
    /// <returns>The created <see cref="TwoFactorFlowState"/> instance.</returns>
    /// <exception cref="InvalidOperationException">Thrown if no providers registered.</exception>
    Task<TwoFactorFlowState> StartAsync(LoginInfo loginInfo, CancellationToken ct);

    /// <summary>
    /// Issues a two-factor challenge for the specified provider (e.g., send code via email/SMS).
    /// </summary>
    /// <param name="source">Provider source enum.</param>
    /// <param name="ct">Cancellation token.</param>
    /// <returns>Response wrapper with status and optional message.</returns>
    /// <exception cref="NotSupportedException">Thrown if the provider is not supported.</exception>
    Task<ResponseWrapper<MessageResponse>> IssueChallengeAsync(TwoFactorAuthSources source, CancellationToken ct);

    /// <summary>
    /// Confirms a user-provided verification input for the specified provider.
    /// Increments failed attempt count if backend returns an error.
    /// </summary>
    /// <param name="source">Provider source enum.</param>
    /// <param name="userInput">Verification code / credential provided by the user.</param>
    /// <param name="ct">Cancellation token.</param>
    /// <returns>Authentication response wrapper (success or error details).</returns>
    /// <exception cref="NotSupportedException">Thrown if the provider is not supported.</exception>
    Task<ResponseWrapper<AuthenticateUserResponse>> ConfirmAsync(TwoFactorAuthSources source, string userInput, CancellationToken ct);

    /// <summary>
    /// Resends a two-factor challenge for the specified provider if supported.
    /// </summary>
    /// <param name="source">Provider source enum.</param>
    /// <param name="ct">Cancellation token.</param>
    /// <returns>Response wrapper indicating resend outcome.</returns>
    /// <exception cref="NotSupportedException">Thrown if the provider is not supported.</exception>
    Task<ResponseWrapper<MessageResponse>> ResendAsync(TwoFactorAuthSources source, CancellationToken ct);

    /// <summary>
    /// Refreshes the setup required status for the specified provider source.
    /// </summary>
    /// <param name="source">The two-factor authentication source to refresh.</param>
    /// <param name="ct">The cancellation token.</param>
    /// <returns>True if the setup is completed, false otherwise.</returns>
    /// <exception cref="NotSupportedException">Thrown if the provider is not supported.</exception>
    Task<bool> RefreshRequireSetupForAsync(TwoFactorAuthSources source, CancellationToken ct);

    /// <summary>
    /// Refreshes the setup required status for all active providers.
    /// </summary>
    /// <param name="ct">The cancellation token.</param>
    /// <returns>True if any provider requires setup, false otherwise.</returns>
    /// <exception cref="NotSupportedException">Thrown if the provider is not supported.</exception>
    Task<bool> RefreshRequireSetupForAsync(CancellationToken ct);

    /// <summary>
    /// Clears the current flow state, allowing a fresh start.
    /// </summary>
    void Reset();
}
