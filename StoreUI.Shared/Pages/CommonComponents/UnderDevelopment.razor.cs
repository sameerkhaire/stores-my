using Microsoft.AspNetCore.Components;
using Microsoft.JSInterop;
using StoreUI.Pages.Layouts;
using StoreUI.Pages.Pages.Base;

namespace StoreUI.Pages.Pages.CommonComponents
{
    public partial class UnderDevelopment: AuthPageBase
    {
        [Inject] IJSRuntime JSRuntime { get; set; }

        protected override Task OnAuthenticatedInitializedAsync()
        {
            if (MainLayout != null)
            {
                MainLayout.AppBarTitle = "Under Development";   
            }
            return base.OnAuthenticatedInitializedAsync();
        }

        public async void OnBackClick()
        {
            await JSRuntime.InvokeVoidAsync("history.back");
        }
    }
}
