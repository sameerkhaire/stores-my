using Common.Utility.Utils;
using StoreApi;
using StoreInterface.Models.Auth;
using StoresUI.Shared.Utils;
using StoreUI.Pages.Interfaces;

namespace StoreUI.Pages.Services;

/// <summary>
/// Service responsible for Authentication.
/// </summary>
/// <remarks>
/// Handles authentication state, token validation, and token renewal.
/// </remarks>
public class AuthenticationService(
    IAppPersistentStorageService appPersistentStorageService,
    IAppStorageService appStorageService) : IAuthenticationService
{
    /// <summary>
    /// Gets a value indicating whether the user is authenticated.
    /// </summary>
    public bool IsAuthenticated { get; private set; }

    /// <summary>
    /// Occurs when the authentication <see cref="IsAuthenticated"/> state changes.
    /// </summary>
    public event Func<bool, Task>? OnAuthenticationStateChanged;

    /// <summary>
    /// Validates the authentication token and updates authentication state.
    /// </summary>
    /// <returns>
    /// A <see cref="Result{T}"/> indicating success or failure of authentication.
    /// </returns>
    public async Task<Result<bool>> ValidateAuthenticationAsync()
    {
        var token = await appPersistentStorageService.GetItemAsync<string>(AppConstants.SecureStorageKeys.AuthTokenKey);

        if (string.IsNullOrWhiteSpace(token) || Utilities.IsTokenAlreadyExpired(token))
        {
            SetAuthState(false);
            return Result<bool>.Failure("Authentication token is missing or expired.");
        }

        // Renew the token if it is expiring soon
        if (Utilities.IsTokenExpiringSoon(token))
        {
            var result = await TerminalData.DataApi.AuthRenew(new RenewAuthenticationRequest());
            if (!result.IsSuccess)
            {
                SetAuthState(false);
                return Result<bool>.Failure(result.Error?.Message ?? "Token refresh failed.");
            }

            //storing new token
            var newToken = result.Data?.Token;
            await appPersistentStorageService.SetItemAsync(AppConstants.SecureStorageKeys.AuthTokenKey, newToken);
        }

        //Repopulate store user data only if it is not already populated.
        await TerminalData.DataApi.RePopoulateStoreUser(token, doNotReloadIfPopulated: true);

        SetAuthState(true);
        return Result<bool>.Success(true);
    }

    /// <summary>
    /// Logs out the current user by clearing storage, notifying the API, and updating authentication state.
    /// </summary>
    public async Task<bool> LogoutAsync()
    {
        // Clear all stored data
        await appStorageService.ClearAsync();
        await appPersistentStorageService.ClearAsync();
        await appStorageService.RemoveItemAsync(AppConstants.SessionStorageKeys.DashboardLayoutId);
        // Terminal logout API call
        TerminalData.DataApi.AuthLogout();
        SetAuthState(false);

        return true;
    }

    /// <summary>
    /// Sets the authentication state and triggers the <see cref="OnAuthenticationStateChanged"/> event if changed.
    /// </summary>
    /// <param name="isAuthenticated">Indicates whether the user is authenticated.</param>
    private void SetAuthState(bool isAuthenticated)
    {
        if (IsAuthenticated == isAuthenticated)
            return;

        IsAuthenticated = isAuthenticated;
        _ = OnAuthenticationStateChanged?.Invoke(IsAuthenticated);
    }

    public async Task StoreTokenAsync(string bearerToken)
    {
        await appPersistentStorageService.SetItemAsync(AppConstants.SecureStorageKeys.AuthTokenKey, bearerToken);
    }
}