namespace StoreUI.Pages.Interfaces;

/// <summary>
/// Provides platform-specific information and services.
/// </summary>
public interface IPlatformService
{
    /// <summary>
    /// Gets the current application version.
    /// </summary>
    string AppVersion { get; }
}
