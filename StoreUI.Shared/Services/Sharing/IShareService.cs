namespace StoreUI.Pages.Services.Sharing;

/// <summary>
/// Abstraction for platform-specific sharing operations (files, links, etc.).
/// Implementations should provide a mechanism to present the platform share UI or trigger downloads.
/// </summary>
public interface IShareService
{
    /// <summary>
    /// Shares a file with other applications or users via the platform share mechanism.
    /// </summary>
    /// <param name="filePath">The full path to the file to share.</param>
    /// <param name="title">An optional title or message to display in the share UI.</param>
    Task ShareFileAsync(string filePath, string? title = null);
}
