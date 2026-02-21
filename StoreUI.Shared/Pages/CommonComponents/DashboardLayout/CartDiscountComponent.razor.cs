using Microsoft.AspNetCore.Components;
using Microsoft.AspNetCore.Components.Web;
using MudBlazor;
using StoreApi;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace StoreUI.Pages.Pages.CommonComponents.DashboardLayout
{
    public partial class CartDiscountComponent
    {
        [Parameter] public bool IsDiscountCouponApplied { get; set; }
        [Parameter] public EventCallback<string> OnCouponApplied { get; set; }
        [Parameter] public EventCallback<bool> LoaderCallback { get; set; }
        [Parameter] public EventCallback<string> OnRemoveCallback { get; set; }
        [Inject] public ISnackbar Snackbar { get; set; }
        public bool ShowCouponEntryView { get; set; }
        public bool IsDiscountCodeError { get; set; } = false;
        [Parameter]  public string? CouponCode { get; set; }
        public string? PromoCode { get; set; }
        public string? DiscountCodeErrorMessage { get; set; } = string.Empty;
        [Parameter] public string? DiscountSummary { get; set; } = string.Empty;

        protected override void OnInitialized()
        {
            SetupInitialState();
        }
        
        private void SetupInitialState()
        {
            ShowCouponEntryView = false;
            IsDiscountCodeError = false;
            DiscountCodeErrorMessage = string.Empty;
        }
        private async void ToggleCouponEntryView(bool toogleView)
        {
            IsDiscountCodeError = false;
            DiscountCodeErrorMessage = string.Empty;
            PromoCode = string.Empty;
            ShowCouponEntryView = toogleView;
            await InvokeAsync(StateHasChanged);
        }

        private async Task ApplyClicked()
        {
            try
            {
                if (!string.IsNullOrWhiteSpace(PromoCode) && !string.IsNullOrEmpty(PromoCode))
                {
                    await LoaderCallback.InvokeAsync(true);
                    var result = await TerminalData.DataApi.CartItemUpdate(new StoreInterface.Models.Trans.CartItemsUpdatesRequest()
                    {
                        DiscountCode = PromoCode
                    });
                    
                    if (result.IsSuccess)
                    {
                        DiscountSummary = result.Data.DiscountSummary;
                        SetupInitialState();
                        await OnCouponApplied.InvokeAsync(PromoCode);
                    }
                    else
                    {
                        IsDiscountCodeError = true;
                        DiscountCodeErrorMessage = result.Error.Message;
                    }

                }
            }
            catch(Exception ex)
            {
                Console.WriteLine($"Exception while applying promocode {ex.Message}");
            }
            finally
            {
                await LoaderCallback.InvokeAsync(false);
                await InvokeAsync(StateHasChanged);
            }
            
        }
        private void RemovedClicked()
        {
           OnRemoveCallback.InvokeAsync();
        }

        /// <summary>
        /// Triggers apply discount api call when enter key is pressed
        /// </summary>
        /// <param name="args"></param>
        private void OnKeyPress(KeyboardEventArgs args)
        {
            if (args.Key.ToLower() == "enter")
            {
                _ = ApplyClicked();
            }
        }
    }
}
