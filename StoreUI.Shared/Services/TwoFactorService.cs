using EmbeddedApiInterface.Responses;
using EmbeddedApiInterface.Service;
using Nextended.Core.Extensions;
using StoreInterface.Enums;
using StoreInterface.Models.Auth;
using StoreUI.Pages.Interfaces;
using StoreUI.Pages.Pages.Authentication.TwoFactor;
using StoreUI.Pages.Pages.Authentication.TwoFactor.Provider;

namespace StoreUI.Pages.Services;

/// <summary>
/// Service orchestrating two-factor authentication providers and flow state.
/// Responsible for provider registration, initialization, challenge issuance,
/// confirmation, resend operations, and attempt tracking.
/// </summary>
public class TwoFactorService : ITwoFactorService
{
    #region Fields

    private IReadOnlySet<ITwoFactorProvider> _registeredProviders = new HashSet<ITwoFactorProvider>();
    private IReadOnlySet<ITwoFactorProvider> _activeProviders = new HashSet<ITwoFactorProvider>();
    private TwoFactorFlowState? _state;

    #endregion

    /// <summary>
    /// Gets the current flow state (null if not started).
    /// </summary>
    public TwoFactorFlowState? CurrentState => _state;

    /// <summary>
    /// Registers the providers for this flow based on enum sources. Must be called before <see cref="StartAsync"/>.
    /// </summary>
    /// <param name="twoFactorAuthSources">Sources to include (order preserved).</param>
    /// <returns>Fluent reference to this service.</returns>
    public TwoFactorService RegisterProviders(IReadOnlySet<TwoFactorAuthSources> twoFactorAuthSources)
    {
        Reset();

        _registeredProviders = twoFactorAuthSources
            .Select(CreateProvider)
            .ToHashSet();

        return this;
    }

    /// <summary>
    /// Factory creating provider instances for the given source.
    /// </summary>
    private static ITwoFactorProvider CreateProvider(TwoFactorAuthSources source) => source switch
    {
        TwoFactorAuthSources.Email => new EmailTwoFactorProvider(),
        TwoFactorAuthSources.Phone => new PhoneTwoFactorProvider(),
        TwoFactorAuthSources.AuthenticatorApp => new AuthenticatorAppTwoFactorProvider(),
        _ => throw new NotSupportedException($"The two-factor authentication source '{source}' is not supported.")
    };

    /// <summary>
    /// Starts the two-factor flow by activating providers (where required) and building the state object.
    /// </summary>
    /// <param name="loginInfo">Login context of the user.</param>
    /// <param name="ct">Cancellation token.</param>
    /// <returns>The initialized flow state.</returns>
    /// <exception cref="InvalidOperationException">Thrown if no providers registered.</exception>
    public async Task<TwoFactorFlowState> StartAsync(LoginInfo loginInfo, CancellationToken ct)
    {
        if (_registeredProviders.IsNullOrEmpty())
            throw new InvalidOperationException("No two-factor providers have been registered.");

        //activate providers
        var active = await ActivateProviders(loginInfo, ct);
        _activeProviders = active;

        //requires setup
        var requireSetupFor = await SetupRequiredForProviders(loginInfo, ct);

        _state = new TwoFactorFlowState
        {
            LoginInfo = loginInfo,
            Providers = new HashSet<ITwoFactorProvider>(_activeProviders),
            RequiresSetupFor = new HashSet<ITwoFactorProvider>(requireSetupFor),
        };

        return _state;
    }

    /// <summary>
    /// Issues a challenge for the specified provider source (e.g. send code).
    /// </summary>
    public async Task<ResponseWrapper<MessageResponse>> IssueChallengeAsync(TwoFactorAuthSources source, CancellationToken ct)
    {
        EnsureStateInitialized();

        var provider = _activeProviders.FirstOrDefault(p => p.TwoFactorAuthSources == source);

        if (provider == null)
            throw new NotSupportedException($"The two-factor authentication source '{source}' is not supported.");

        _state!.SelectedTwoFactorAuthSource = source;
        return await provider.IssueChallengeAsync(_state.LoginInfo!, ct);
    }

    /// <summary>
    /// Confirms the user-supplied verification input for the selected provider.
    /// </summary>
    public async Task<ResponseWrapper<AuthenticateUserResponse>> ConfirmAsync(TwoFactorAuthSources source, string userInput, CancellationToken ct)
    {
        EnsureStateInitialized();

        var provider = _activeProviders.FirstOrDefault(p => p.TwoFactorAuthSources == source);

        if (provider == null)
            throw new NotSupportedException($"The two-factor authentication source '{source}' is not supported.");

        var response = await provider.ConfirmAsync(_state!.LoginInfo!, userInput, ct);

        if (response.IsError)
            _state.FailedAttempts++;

        return response;
    }

    /// <summary>
    /// Resends the challenge for the specified provider, if supported.
    /// </summary>
    public async Task<ResponseWrapper<MessageResponse>> ResendAsync(TwoFactorAuthSources source, CancellationToken ct)
    {
        EnsureStateInitialized();

        var provider = _activeProviders.FirstOrDefault(p => p.TwoFactorAuthSources == source);

        if (provider == null)
            throw new NotSupportedException($"The two-factor authentication source '{source}' is not supported.");

        if (!provider.CanResend)
        {
            return new ResponseWrapper<MessageResponse>
            {
                Data = new MessageResponse("Resend not supported for this provider."),
                Error = new ErrorResponse(),
                StatusCode = System.Net.HttpStatusCode.BadRequest
            };
        }

        return await provider.ResendAsync(_state!.LoginInfo!, ct);
    }

    /// <summary>
    /// Refreshes the setup required status for the specified provider source.
    /// </summary>
    /// <param name="source">The two-factor authentication source to refresh.</param>
    /// <param name="ct">The cancellation token.</param>
    /// <returns>True if the setup is completed, false otherwise.</returns>
    /// <exception cref="NotSupportedException">Thrown if the provider is not supported.</exception>
    public async Task<bool> RefreshRequireSetupForAsync(TwoFactorAuthSources source, CancellationToken ct)
    {
        EnsureStateInitialized();

        var provider = _activeProviders.FirstOrDefault(p => p.TwoFactorAuthSources == source);

        if (provider == null)
            throw new NotSupportedException($"The two-factor authentication source '{source}' is either not activated or not supported.");


        //Refresh setup status
        var isCompleted = await provider.IsSetupCompletedAsync(_state!.LoginInfo!, ct);

        var set = new HashSet<ITwoFactorProvider>(_state.RequiresSetupFor);
        if (isCompleted)
            set.RemoveWhere(p => p.TwoFactorAuthSources == source);
        else
            set.Add(provider);

        _state = new TwoFactorFlowState
        {
            LoginInfo = _state.LoginInfo,
            Providers = _state.Providers,
            RequiresSetupFor = set,
            SelectedTwoFactorAuthSource = _state.SelectedTwoFactorAuthSource,
            FailedAttempts = _state.FailedAttempts,
            MaxAttempts = _state.MaxAttempts
        };

        return isCompleted;
    }

    /// <summary>
    /// Refreshes the setup required status for all active providers.
    /// </summary>
    /// <param name="ct">The cancellation token.</param>
    /// <returns>True if any provider requires setup, false otherwise.</returns>
    /// <exception cref="NotSupportedException">Thrown if the provider is not supported.</exception>
    public async Task<bool> RefreshRequireSetupForAsync(CancellationToken ct)
    {
        EnsureStateInitialized();

        var set = await SetupRequiredForProviders(_state!.LoginInfo!, ct);

        _state = new TwoFactorFlowState
        {
            LoginInfo = _state.LoginInfo,
            Providers = _state.Providers,
            RequiresSetupFor = set,
            SelectedTwoFactorAuthSource = _state.SelectedTwoFactorAuthSource,
            FailedAttempts = _state.FailedAttempts,
            MaxAttempts = _state.MaxAttempts
        };

        return set.IsNullOrEmpty();
    }

    /// <summary>
    /// Clears the current flow state.
    /// </summary>
    public void Reset()
    {
        _state = null;
        _registeredProviders = new HashSet<ITwoFactorProvider>();
        _activeProviders = new HashSet<ITwoFactorProvider>();
    }

    /// <summary>
    /// Ensures the state has been initialized prior to flow operations.
    /// </summary>
    private void EnsureStateInitialized()
    {
        if (_state == null)
            throw new InvalidOperationException("Two-factor authentication flow has not been started.");
    }

    private async Task<HashSet<ITwoFactorProvider>> ActivateProviders(LoginInfo loginInfo, CancellationToken ct)
    {
        //activate providers
        var active = new HashSet<ITwoFactorProvider>();

        foreach (var provider in _registeredProviders)
        {
            bool ok = false;
            try
            {
                ok = await provider.ActivateAsync(loginInfo, ct);
            }
            catch (Exception ex)
            {
                Console.WriteLine($"Two-factor provider '{provider.TwoFactorAuthSources}' activation failed: {ex}");
            }

            if (ok)
                active.Add(provider);
        }

        return active;
    }

    private async Task<HashSet<ITwoFactorProvider>> SetupRequiredForProviders(LoginInfo loginInfo, CancellationToken ct)
    {
        var requireSetupFor = new HashSet<ITwoFactorProvider>();

        foreach (var provider in _activeProviders)
        {
            var isCompleted = await provider.IsSetupCompletedAsync(loginInfo, ct);
            if (!isCompleted)
                requireSetupFor.Add(provider);
        }

        return requireSetupFor;
    }
}
