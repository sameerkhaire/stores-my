using Common.Utility.Models;
using StoreApi;
using StoreUI.Pages.Pages.HeaderManagement;

namespace StoreUI.Pages.Services;

public class SharedHeaderStateService
{
    public bool IsInitialized { get; private set; }

    public event Action<HeaderConfigurationModel>? OnHeaderUpdate;

    public HeaderConfigurationModel HeaderConfigurationData { get; private set; } = new();

    public void UpdateHeader(HeaderConfigurationModel headerConfigurationData)
    {
        if (HeaderConfigurationData.Equals(headerConfigurationData))
            return;

        HeaderConfigurationData = headerConfigurationData;
        OnHeaderUpdate?.Invoke(headerConfigurationData);
    }

    /// <summary>
    /// Determines if the header is displayed in the UI.
    /// </summary>
    /// <remarks>
    /// The header is visible only when both the rendering conditions
    /// (<see cref="CanRenderHeader"/>) and the user's preference
    /// (<see cref="ShowHeader"/>) are satisfied.
    /// </remarks>
    public bool IsHeaderVisible => CanRenderHeader && ShowHeader;

    /// <summary>
    /// Indicates whether the header is eligible to be shown.
    /// </summary>
    /// <remarks>
    /// Returns <c>false</c> if none of the header elements are enabled in the configuration.
    /// </remarks>
    private bool CanRenderHeader =>
        HeaderConfigurationData.IsOnlineOfflineStatusVisible ||
        HeaderConfigurationData.IsSyncButtonVisible ||
        HeaderConfigurationData.IsSwitchLayoutButtonVisible ||
        HeaderConfigurationData.IsDateTimeVisible ||
        // HeaderConfigurationData.IsTenantAndTerminalInfoVisible ||
        HeaderConfigurationData.IsSalePeriodVisible ||
        HeaderConfigurationData.IsScannerIconVisible ||
        (HeaderConfigurationData.IsPrinterSettingsVisible && !OperatingSystem.IsBrowser()) ||
        (HeaderConfigurationData.IsPhysicalDrawerIconVisible && !OperatingSystem.IsBrowser());

    /// <summary>
    /// A flag that determines whether the header should be shown.
    /// </summary>
    /// <remarks>
    /// Setting this to <c>true</c> does not guarantee that the header will be displayed.
    /// The header will only be shown if <see cref="CanRenderHeader"/> is also <c>true</c>.
    /// </remarks>
    public bool ShowHeader { get; set; } = true;

    public async Task InitializeHeaderAsync()
    {
        if (IsInitialized)
            return;

        var result = await TerminalData.DataApi.TerminalConfigGet<HeaderConfig>("HeaderConfig");

        if (result is { IsSuccess: true, Data.HeaderConfiguraitonData: not null } &&
            result.Data.HeaderConfiguraitonData.TryGetValue("IsHeaderConfigSaved", out var isHeaderConfigSaved) &&
            isHeaderConfigSaved)
        {
            result.Data.HeaderConfiguraitonData.TryGetValue("IsDateTimeChecked", out var isDateTimeVisible);
            result.Data.HeaderConfiguraitonData.TryGetValue("IsOnlineOfflineStatusVisible",
                out var isOnlineOfflineStatusVisible);
            result.Data.HeaderConfiguraitonData.TryGetValue("IsSalePeriodVisible", out var isSalePeriodVisible);
            result.Data.HeaderConfiguraitonData.TryGetValue("IsSwitchLayoutButtonVisible",
                out var isSwitchLayoutButtonVisible);
            result.Data.HeaderConfiguraitonData.TryGetValue("IsSyncButtonVisible", out var isSyncButtonVisible);
            result.Data.HeaderConfiguraitonData.TryGetValue("IsTenantAndTerminalInfoVisible",
                out var isTenantAndTerminalInfoVisible);
            result.Data.HeaderConfiguraitonData.TryGetValue("IsPrinterSettingsVisible", out var isPrinterSettingsVisible);
            result.Data.HeaderConfiguraitonData.TryGetValue("IsScannerIconVisible", out var isScannerIconVisible);
            result.Data.HeaderConfiguraitonData.TryGetValue("IsPhysicalDrawerIconVisible", out var isPhysicalDrawerIconVisible);

            var configurationModel = new HeaderConfigurationModel
            {
                IsDateTimeVisible = isDateTimeVisible,
                IsSalePeriodVisible = isSalePeriodVisible,
                IsSyncButtonVisible = isSyncButtonVisible,
                IsPrinterSettingsVisible = isPrinterSettingsVisible,
                IsSwitchLayoutButtonVisible = isSwitchLayoutButtonVisible,
                IsOnlineOfflineStatusVisible = isOnlineOfflineStatusVisible,
                IsScannerIconVisible = isScannerIconVisible,
                IsPhysicalDrawerIconVisible = isPhysicalDrawerIconVisible,
                //IsTenantAndTerminalInfoVisible = isTenantAndTerminalInfoVisible
            };

            Console.WriteLine("Drawer :: update header :: SharedHeaderStateService initialize header async");
            UpdateHeader(configurationModel);
        }
        else
        {
            SetupDefaultHeader();
        }

        IsInitialized = true;
    }

    private void SetupDefaultHeader()
    {
        var headerConfigurationData = new HeaderConfigurationModel
        {
            IsDateTimeVisible = true,
            IsOnlineOfflineStatusVisible = true,
            IsSalePeriodVisible = true,
            IsSwitchLayoutButtonVisible = true,
            IsSyncButtonVisible = true,
            IsPrinterSettingsVisible = true,
            IsScannerIconVisible = true,
            IsPhysicalDrawerIconVisible = true,
          //  IsTenantAndTerminalInfoVisible = true
        };

        Console.WriteLine("Drawer :: update header :: SetupDefaultHeader");
        UpdateHeader(headerConfigurationData);
    }

    public void Clear()
    {
        IsInitialized = false;
        HeaderConfigurationData = new();
    }
}