namespace StoreUI.Pages.Interfaces;

/// <summary>
/// Provides an abstraction for launching URLs on the current platform.
/// </summary>
public interface IUrlService
{
    /// <summary>
    /// Attempts to launch the specified URL using the platform's default handler.
    /// </summary>
    /// <param name="url">The URL to launch.</param>
    /// <returns>
    /// A task that represents the asynchronous operation. The task result contains
    /// <c>true</c> if the URL was successfully launched; otherwise, <c>false</c>.
    /// </returns>
    Task<bool> LaunchUrlAsync(string url);
}
