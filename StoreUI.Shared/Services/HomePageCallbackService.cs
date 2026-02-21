using Common.Utility.Models.ScreenLayoutModels;
using StoreInterface.Models.Trans;

namespace StoreUI.Pages.Services
{
    public class HomePageCallbackService
    {
        public event Action<DashboardLayoutDetail>? OnAction;
        public event Action<CartModel>? OnCartItemUpdate;

        public void TriggerAction(DashboardLayoutDetail layout)
        {
            OnAction?.Invoke(layout);
        }
        public void TriggerCartValuesUpdate(CartModel cardData)
        {
            OnCartItemUpdate.Invoke(cardData);
        }

    }
}
