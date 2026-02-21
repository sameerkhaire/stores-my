namespace StoreUI.Pages.Interfaces;

/// <summary>
/// Provides version information for the application and API.
/// </summary>
public interface IVersionService
{
    /// <summary>
    /// Gets the current application version.
    /// </summary>
    string AppVersion { get; }

    /// <summary>
    /// Gets the current API version.
    /// </summary>
    string ApiVersion { get; }

    /// <summary>
    /// Retrieves the API version from the server asynchronously.
    /// </summary>
    /// <param name="cancellationToken">A token to cancel the operation.</param>
    /// <returns>A task representing the asynchronous operation.</returns>
    Task GetApiVersion(CancellationToken cancellationToken = default);
}
