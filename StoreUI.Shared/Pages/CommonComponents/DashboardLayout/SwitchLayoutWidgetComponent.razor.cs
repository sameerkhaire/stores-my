using Common.Utility.Models.ScreenLayoutModels;
using Microsoft.AspNetCore.Components;
using StoreInterface.Models.Color;
using StoresUI.Shared;
using StoresUI.Shared.Utils;
using StoreUI.Pages.Interfaces;
using System.ComponentModel.DataAnnotations;


namespace StoreUI.Pages.Pages.CommonComponents.DashboardLayout;

public partial class SwitchLayoutWidgetComponent: BaseWidgetComponent
{
    [Inject] private IAppState? AppState { get; set; }
        
    [Inject] private ISwitchLayoutService? SwitchLayoutService { get; set; }

    [Parameter] public bool IsHeaderButton { get; set; }

    [Inject] public IAppStorageService? AppStorageService { get; set; }
        
    [Parameter, Required]
    public string DashboardLayoutIdWithDeviceType { get; set; } = string.Empty;

    /// <summary>
    /// Setting width and height of switch button.
    /// </summary>
    /// <returns></returns>
    private string GetButtonWidthHeight()
    {
        return Utilities.GetButtonWidthHeight(ScreenLayoutData);
    }

    private string GetSettingIconColor()
    {
        return Utilities.GetSettingIconColor(ScreenLayoutData);
    }
        
    /// <summary>
    /// When user click on button then this method invoke.
    /// </summary>
    /// <returns></returns>
    private void OnClickOfConfiguration()
    {
        SwitchLayoutService?.ToggleOpen();
    }
        
    protected override async Task OnInitializedAsync()
    {
        ScreenLayoutData.LayoutSwitchModel ??= new LayoutSwitchModel
        {
            BackgroundSelectedColor = new ColorModel { Name = "Deep Teal", Value = AppColors.SecondaryGreen },
            FontSelectedColor = new ColorModel { Name = "White", Value = AppColors.White },
            FontSize = Utilities.GetFontSize().First()
        };
            
        var cacheKey = $"{DashboardLayoutIdWithDeviceType}-{ScreenLayoutData.Identifier}";

        var layoutSwitchModel = await AppStorageService!.GetItemAsync<LayoutSwitchModel>(cacheKey);

        if (layoutSwitchModel != null)
        {
            ScreenLayoutData.LayoutSwitchModel = layoutSwitchModel;
        }
    }

    private string GetButtonCombinedStyle()
    {
        var baseStyle = GetButtonWidthHeight();
        return $"{baseStyle}; position:relative;";
    }
}