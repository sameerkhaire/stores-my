using Common.Utility.Models.ScreenLayoutModels;
using StoreInterface.Models.Color;
using StoresUI.Shared.Resources;
using StoresUI.Shared.Utils;
using StoreUI.Pages.Navigation;

namespace StoreUI.Pages.MockServices;

public static class MockWidgetDataProvider
{
    /// <summary>
    /// This method sets the dummy data to be feeded in the side sheet
    /// for the add widget section.
    /// 
    /// This data will actually come from the API.
    /// 
    /// This data contains different values such as cart, item list,
    /// header etc.
    /// </summary>
    public static List<AddWidgetModel> GetDummyDataForAddWidgetSideSheet(List<ColorModel>? colorModels,List<string>? fontSizes)
    {
        var fontSizeList = Utilities.GetFontSize();

        return
        [
            new AddWidgetModel
            {
                Id = 1,
                WidgetTitle = "Cart",
                WidgetDescription = "Displays selected items with prices and quantities.",
                WidgetIcon = "_content/StoreUI.Pages/Images/shoppingcart.png",
                CartData = new CartData
                {
                    FontSizeList = fontSizeList,
                }
            },

            new AddWidgetModel
            {
                Id = 2,
                WidgetTitle = "Drawer",
                WidgetDescription = "To display amount at the start and end of a drawer.",
                WidgetIcon = "_content/StoreUI.Pages/Images/drawers.png",
            },

            //new AddWidgetModel
            //{
            //    Id = 3,
            //    WidgetTitle = "Header",
            //    WidgetDescription = "To show different attributes on the top header.",
            //    WidgetIcon = "_content/StoreUI.Pages/Images/header.png",
            //},

            new AddWidgetModel
            {
                Id = 4,
                WidgetTitle = "Item List",
                WidgetDescription = "A list of products or services available for selection.",
                WidgetIcon = "_content/StoreUI.Pages/Images/itemlist.png",
                ItemListData = new ItemListData
                {
                    ButtonLayoutListForDropDown = MockButtonDataProvider.GetButtonLayoutListForDropDown(),
                    CustomButtonSizeList =
                    [
                        "Small",
                        "Medium",
                        "Large",
                    ],
                    CustomTextSizeList = fontSizeList,
                    ViewButtonLayoutAs = 0
                }
            },

            new AddWidgetModel
            {
                Id = 5,
                WidgetTitle = "Last Transactions",
                WidgetDescription = "To show recent transactional activities.",
                WidgetIcon = "_content/StoreUI.Pages/Images/lasttransaction.png",
            },

            new AddWidgetModel
            {
                Id = 6,
                WidgetTitle = "Layout Switch",
                WidgetDescription = "To switch between configured screen layouts.",
                WidgetIcon = "_content/StoreUI.Pages/Images/switch.png",
                LayoutSwitchConfig = new LayoutSwitchConfig
                {
                    Colors = colorModels,
                    FontSizes = fontSizes
                }
            },

            new AddWidgetModel
            {
                Id = 7,
                WidgetTitle = "Media Upload",
                WidgetDescription = "To display images on the dashboard.",
                WidgetIcon = AppStrings.MediaUploadIconPath,
            },


            new AddWidgetModel
            {
                Id = 8,
                WidgetTitle = "Navigator",
                WidgetDescription = "To navigate between different section or pages.",
                WidgetIcon = "_content/StoreUI.Pages/Images/pagenavigation.png",
                PageNavigationData = new PageNavigationData
                {
                    TargetPages =
                    [
                        new NavigatorInfo { IsDefault = true, PageName = Strings.AddItem, NavigationPath = $"{Routes.Item.Items}/add" },
                        new NavigatorInfo { IsDefault = false, PageName = Strings.Brands, NavigationPath = Routes.NavRoutes.BrandsLayout },
                        new NavigatorInfo { IsDefault = false, PageName = Strings.ButtonLayout, NavigationPath = Routes.ButtonLayouts.LayoutList },
                        new NavigatorInfo { IsDefault = false, PageName = Strings.CartDiscounts, NavigationPath = Routes.NavRoutes.Discount },
                        new NavigatorInfo { IsDefault = false, PageName = Strings.Categories, NavigationPath = Routes.NavRoutes.CategoriesLayout },
                        new NavigatorInfo { IsDefault = false, PageName = Strings.ConfigureHeader, NavigationPath = Routes.NavRoutes.ConfigureHeaderPage },
                        new NavigatorInfo { IsDefault = false, PageName = Strings.DashboardLayouts, NavigationPath = Routes.NavRoutes.ManageDashboardLayouts },
                        new NavigatorInfo { IsDefault = false, PageName = Strings.Events, NavigationPath = Routes.Settings.Events },
                        new NavigatorInfo { IsDefault = false, PageName = Strings.Items, NavigationPath = Routes.Item.Items },
                        new NavigatorInfo { IsDefault = false, PageName = Strings.Locations, NavigationPath = Routes.NavRoutes.LocationLayout },
                        new NavigatorInfo { IsDefault = false, PageName = Strings.Notifications, NavigationPath = Routes.NavRoutes.NotificationManagement },
                        new NavigatorInfo { IsDefault = false, PageName = Strings.Reports, NavigationPath = Routes.NavRoutes.Reports },
                        new NavigatorInfo { IsDefault = false, PageName = Strings.Terminals, NavigationPath = Routes.Terminal.Terminals },
                        new NavigatorInfo { IsDefault = false, PageName = Strings.Transactions, NavigationPath = Routes.Transaction.Transactions },
                        new NavigatorInfo { IsDefault = false, PageName = Strings.Units, NavigationPath = Routes.NavRoutes.UnitsLayout },
                        new NavigatorInfo { IsDefault = false, PageName = Strings.Users, NavigationPath = Routes.NavRoutes.Users },
                    ],
                },
                LayoutSwitchConfig = new LayoutSwitchConfig
                {
                    Colors = colorModels,
                    FontSizes = fontSizes
                }
            },

            new AddWidgetModel
            {
                Id = 9,
                WidgetTitle = "Reports",
                WidgetDescription = "To view transactional and sales reports.",
                WidgetIcon = "_content/StoreUI.Pages/Images/reports.png",
            },

            new AddWidgetModel
            {
                Id = 10,
                WidgetTitle = "Scanner",
                WidgetDescription = "To scan barcode and QR code.",
                WidgetIcon = AppStrings.Scanner,
                LayoutSwitchConfig = new LayoutSwitchConfig
                {
                    Colors = colorModels,
                    FontSizes = fontSizes
                }
            },

            new AddWidgetModel
            {
                Id = 11,
                WidgetTitle = "Text",
                WidgetDescription = "Text can be used to show headlines or more.",
                WidgetIcon = "_content/StoreUI.Pages/Images/textT.png",
            }
        ];
    }
}