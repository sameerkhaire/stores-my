using StoreUI.Pages.Interfaces;

namespace Store.MAUI.Services;

/// <summary>
/// Provides a .NET MAUI implementation of <see cref="IUrlService"/> for launching URLs on the current platform.
/// </summary>
public class MauiUrlService : IUrlService
{
    /// <summary>
    /// Attempts to launch the specified URL using the platform's default handler.
    /// </summary>
    /// <param name="url">The URL to launch.</param>
    /// <returns>
    /// A task that represents the asynchronous operation. The task result contains
    /// <c>true</c> if the URL was successfully launched; otherwise, <c>false</c>.
    /// </returns>
    public async Task<bool> LaunchUrlAsync(string url)
    {
        try
        {
            var uri = new Uri(url);
            return await Launcher.Default.OpenAsync(uri);
        }
        catch
        {
            return false;
        }
    }
}
