using EmbeddedApiInterface.Responses;
using EmbeddedApiInterface.Service;
using StoreApi;
using StoreInterface.Enums;
using StoreInterface.Models.Auth;
using StoresUI.Shared.Resources;
using StoreUI.Pages.Interfaces;

namespace StoreUI.Pages.Pages.Authentication.TwoFactor.Provider;

public class EmailTwoFactorProvider : ITwoFactorProvider
{

    private LoginInfo? _loginInfo;

    public TwoFactorAuthSources TwoFactorAuthSources => TwoFactorAuthSources.Email;

    public string DisplayName => Strings.Email;

    public string Description => Strings.TwoFactorEmailDescription;

    public string? SecondaryDescription => string.Format(Strings.TwoFactorEmailSubDescription, _loginInfo?.Email ?? string.Empty);

    public string CodeSendToMessageDescription => string.Format(Strings.CodeSendTo, _loginInfo?.Email ?? string.Empty);

    public string Icon => AppIcons.Outlined.Mail;

    public bool CanResend => true;

    public bool IsSetupRequired => false;

    public async Task<bool> ActivateAsync(LoginInfo loginInfo, CancellationToken ct)
    {
        _loginInfo = loginInfo;

        return !string.IsNullOrEmpty(_loginInfo.Email);
    }

    public Task<bool> IsSetupCompletedAsync(LoginInfo loginInfo, CancellationToken ct) => Task.FromResult(true);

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
        return TerminalData.DataApi.AuthTwoFactorEmail();
    }
}
