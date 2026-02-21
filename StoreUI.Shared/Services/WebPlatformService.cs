using StoresUI.Shared.Resources;
using StoreUI.Pages.Interfaces;

namespace StoreUI.Pages.Services;

/// <summary>
/// Provides platform-specific services for web-based applications.
/// Implements <see cref="IPlatformService"/> to expose application metadata.
/// </summary>
public class WebPlatformService : IPlatformService
{
    private string _appVersion = string.Empty;

    /// <summary>
    /// Gets the current application version.
    /// The version is lazily loaded from the assembly metadata on first access and cached for subsequent calls.
    /// </summary>
    /// <value>
    /// A string representing the application version, or "Unknown" if the version cannot be determined.
    /// </value>
    public string AppVersion
    {
        get
        {
            if (string.IsNullOrEmpty(_appVersion))
            {
                _appVersion = typeof(WebPlatformService).Assembly.GetName().Version?.ToString() ?? Strings.Unknown;
            }
            return _appVersion;
        }
    }
}
