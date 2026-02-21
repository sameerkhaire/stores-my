using Common.Utility.Models;
using Common.Utility.Models.ScreenLayoutModels;
using Nextended.Core.Extensions;

namespace StoreUI.Pages.MockServices;

public static class MockButtonDataProvider
{
    private static List<ButtonLayoutDetailModel> _savedButtonLayouts = [];

    public static void AddButtonLayoutView(ButtonLayoutDetailModel buttonLayout)
    {
        _savedButtonLayouts.Add(buttonLayout);
    }

    public static ButtonLayoutDetailModel? GetSavedButtonLayout(string layoutId)
    {
        return _savedButtonLayouts.FirstOrDefault(layout => layout.ButtonLayoutId == layoutId);
    }

    public static List<ButtonLayoutListForDropDown> GetButtonLayoutListForDropDown()
    {
        var buttonDropdownList = new List<ButtonLayoutListForDropDown>();
        
        buttonDropdownList.AddRange(GetDefaultButtonDropDownList());

        return buttonDropdownList;
    }

    private static List<ButtonLayoutListForDropDown> GetDefaultButtonDropDownList()
    {
        return
        [
            new ButtonLayoutListForDropDown
            {
                Id = "111",
                ScreenId = "Consession layout"
            },
            new ButtonLayoutListForDropDown
            {
                Id = "222",
                ScreenId = "lunch button layout"
            },
            new ButtonLayoutListForDropDown
            {
                Id = "333",
                ScreenId = "Shopping layout"
            },
            new ButtonLayoutListForDropDown
            {
                Id = "444",
                ScreenId = "Events button layout"
            },
            new ButtonLayoutListForDropDown
            {
                Id = "555",
                ScreenId = "New buttons 1"
            }
        ];
    }

    public static ButtonLayoutScreenConfigModel GetButtonLayoutScreenConfigModel()
    {
        if (_savedButtonLayouts.IsNullOrEmpty())
        {
            return new ButtonLayoutScreenConfigModel();
        }
        return _savedButtonLayouts.FirstOrDefault()?.LayoutData?.ScreenConfigs?.FirstOrDefault() ?? new ButtonLayoutScreenConfigModel();
    }
    
}