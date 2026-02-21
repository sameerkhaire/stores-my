using EmbeddedApiInterface.Responses;
using EmbeddedApiInterface.Service;
using StoreApi;
using StoreInterface.Enums;
using StoreInterface.Models.Auth;
using StoreInterface.Models.User;
using StoresUI.Shared.Resources;
using StoreUI.Pages.Interfaces;

namespace StoreUI.Pages.Pages.Authentication.TwoFactor.Provider;

public class AuthenticatorAppTwoFactorProvider : ITwoFactorProvider
{
    public TwoFactorAuthSources TwoFactorAuthSources => TwoFactorAuthSources.AuthenticatorApp;

    public string DisplayName => Strings.AuthenticatorApp;

    public string Description => Strings.TwoFactorAuthenticatorDescription;

    public string? SecondaryDescription => string.Empty;

    public string CodeSendToMessageDescription => Strings.EnterCodeFromAuthenticatorApp;

    public string Icon => AppIcons.Outlined.Shield;

    public bool CanResend => false;

    public bool IsSetupRequired => true;

    public Task<bool> ActivateAsync(LoginInfo loginInfo, CancellationToken ct) => Task.FromResult(true);

    public  Task<bool> IsSetupCompletedAsync(LoginInfo loginInfo, CancellationToken ct) => Task.FromResult(true);

    public Task<ResponseWrapper<MessageResponse>> ResendAsync(LoginInfo loginInfo, CancellationToken ct)
    {
        return IssueChallengeAsync(loginInfo, ct);
    }

    public Task<ResponseWrapper<AuthenticateUserResponse>> ConfirmAsync(LoginInfo loginInfo, string userInput, CancellationToken ct)
    {
        var request = new AuthTwoFactorConfirmRequest
        {
            ValidationCode = userInput
        };

        return TerminalData.DataApi.AuthTwoFactorConfirm(request);
    }

    public Task<ResponseWrapper<MessageResponse>> IssueChallengeAsync(LoginInfo loginInfo, CancellationToken ct)
    {
        return Task.FromResult(new ResponseWrapper<MessageResponse>()
        {
            StatusCode = System.Net.HttpStatusCode.OK
        });
    }
}
