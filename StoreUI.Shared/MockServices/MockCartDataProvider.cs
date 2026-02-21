using StoreInterface.Models.Item;
using StoreInterface.Models.Trans;
using StoreUI.Pages.Pages.CommonComponents.DashboardLayout;

namespace StoreUI.Pages.MockServices;

public static class MockCartDataProvider
{
    public static List<CartItemModel> CartItem { get; set; } = new();

    public static List<CartItemModel> GetCartItems()
    {
        return new();
    }
}