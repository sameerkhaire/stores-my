using Common.Utility.Utils;

namespace StoreUI.Pages.Interfaces;

/// <summary>
/// Defines methods and events for authentication services.
/// </summary>
public interface IAuthenticationService
{
    /// <summary>
    /// Gets a value indicating whether the user is authenticated.
    /// </summary>
    bool IsAuthenticated { get; }
    
    /// <summary>
    /// Occurs when the authentication <see cref="IsAuthenticated"/> state changes.
    /// </summary>
    event Func<bool, Task>? OnAuthenticationStateChanged;

    /// <summary>
    /// Validates the authentication token and updates authentication state.
    /// </summary>
    /// <returns>
    /// A <see cref="Result{T}"/> indicating success or failure of authentication.
    /// </returns>
    Task<Result<bool>> ValidateAuthenticationAsync();
    
    /// <summary>
    /// Logs out the current user, clearing authentication state.
    /// </summary>
    Task<bool> LogoutAsync();

    /// <summary>
    /// Asynchronously stores the specified bearer token for use in authentication operations.
    /// </summary>
    /// <param name="bearerToken">The bearer token to store. Cannot be null or empty.</param>
    Task StoreTokenAsync(string bearerToken);
}