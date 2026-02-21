using StoresUI.Shared.Resources;
using StoreUI.Pages.Interfaces;

namespace Store.MAUI.Services;

/// <summary>
/// MAUI-specific implementation of <see cref="IPlatformService"/> that provides platform information.
/// </summary>
public class MauiPlatformService : IPlatformService
{
    private string _appVersion = string.Empty;

    /// <summary>
    /// Gets the current application version.
    /// </summary>
    /// <remarks>
    /// The version is retrieved from <see cref="AppInfo.VersionString"/> and cached on first access.
    /// Returns "Unknown" if the version cannot be determined.
    /// </remarks>
    public string AppVersion
    {
        get
        {
            if (string.IsNullOrEmpty(_appVersion))
            {
                _appVersion = AppInfo.VersionString ?? Strings.Unknown;
            }
            return _appVersion;
        }
    }
}
