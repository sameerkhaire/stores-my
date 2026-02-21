using StoreInterface.Models.Color;

namespace Common.Utility.Models.ScreenLayoutModels
{
    public class AddWidgetModel
    {
        public int Id { get; set; } = 0;
        public string WidgetTitle { get; set; } = string.Empty;
        public string WidgetDescription { get; set; } = string.Empty;
        public string WidgetIcon { get; set; } = string.Empty;
        public bool IsItemSelected { get; set; } = false; //this param will not be going in API.
        public CartData? CartData { get; set; }
        public ItemListData? ItemListData { get; set; }
        public PageNavigationData? PageNavigationData { get; set; }
        public LayoutSwitchConfig? LayoutSwitchConfig { get; set; }
    }

    public class LayoutSwitchConfig {
        public List<ColorModel>? Colors { get; set; } = new List<ColorModel>();

        public List<string>? FontSizes { get; set; } = new List<string>();

    }

    public class ButtonLayoutListForDropDown
    {
        public string Id { get; set; }
        public string ScreenId { get; set; }
        public string NavigationPath { get; set; } 
    }

    public class CartData
    {
        public List<string> FontSizeList { get; set; }
    }

    public class ItemListData
    {
        public List<ButtonLayoutListForDropDown> ButtonLayoutListForDropDown { get; set; }
        public int ViewButtonLayoutAs { get; set; }
        public List<string> CustomButtonSizeList { get; set; }
        public List<string> CustomTextSizeList { get; set; }
    }

    public class PageNavigationData
    {
        public IReadOnlyCollection<NavigatorInfo> TargetPages { get; set; } = new List<NavigatorInfo>();
    }

    public class NavigatorInfo
    {
        public bool IsDefault { get; set; }

        public string PageName { get; set; } = string.Empty;

        public string NavigationPath { get; set; } = string.Empty;
    }
}
