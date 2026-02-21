using EmbeddedApiInterface.Responses;
using EmbeddedApiInterface.Service;
using StoreApi;
using StoreInterface.Enums;
using StoreInterface.Models.Auth;
using StoresUI.Shared.Resources;
using StoreUI.Pages.Interfaces;

namespace StoreUI.Pages.Pages.Authentication.TwoFactor.Provider;

public class PhoneTwoFactorProvider : ITwoFactorProvider
{
    private LoginInfo? _loginInfo;

    private string _phoneNumber = string.Empty;

    public TwoFactorAuthSources TwoFactorAuthSources => TwoFactorAuthSources.Phone;

    public string DisplayName => Strings.TwoFactorSMSTitle;

    public string Description => Strings.TwoFactorSMSDescription;

    public string? SecondaryDescription => string.Format(Strings.TwoFactorSMSSubDescription, _phoneNumber ?? string.Empty);

    public string CodeSendToMessageDescription => string.Format(Strings.CodeSendTo, _phoneNumber ?? string.Empty);

    public string Icon => AppIcons.Outlined.Message;

    public bool CanResend => true;

    public bool IsSetupRequired => false;

    public async Task<bool> ActivateAsync(LoginInfo loginInfo, CancellationToken ct)
    {
        _loginInfo = loginInfo;

        await PrePhoneAsync();
        return !string.IsNullOrEmpty(_phoneNumber);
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
        return TerminalData.DataApi.AuthTwoFactorPhone();
    }

    private async Task PrePhoneAsync()
    {
        //request
        var request = new AuthTwoFactorPrePhoneRequest
        {
            Email = _loginInfo?.Email ?? string.Empty,
            TenantId = _loginInfo?.TenantId ?? string.Empty
        };

        // call api
        var response = await TerminalData.DataApi.AuthTwoFactorPrePhone(request);

        //check error
        if (response.IsError)
            return;

        _phoneNumber = response.Data?.PhoneNumber ?? string.Empty;
    }
}
