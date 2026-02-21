using Common.Models;
using Common.resources;
using Microsoft.AspNetCore.Components;
using MudBlazor;
using StoreApp.Components.UiFragments;

namespace StoreApp.Components.Pages
{
    public partial class ButtonListingLayout
    {
        [Inject] IDialogService DialogService { get; set; }

        public ButtonConfigurationListing buttonConfigurationListing = new ButtonConfigurationListing();

        public class ButtonLayoutItem
        {
            public string ButtonLayoutName { get; set; }
            public string Description { get; set; }
            public List<int> Actions { get; set; }
        }
        public async Task OnDeleteOfButtonLayoutItem(ButtonLayoutListing item)
        {
            var parameters = new DialogParameters<StoreGeneralDialog>
            {
                { dialog => dialog.ContentText, AppStrings.DeleteButtonLayoutConfirmationTxt },
                { dialog => dialog.DialogTitle, AppStrings.DeleteButtonLayoutDialogTitle },
                { dialog => dialog.PositiveBtnTxt, AppStrings.Delete},
                { dialog => dialog.NegativeBtnTxt, AppStrings.Cancel},
                { dialog => dialog.IsShowNegativeButton, true},
                { dialog => dialog.VariantData, Variant.Filled }
            };

            var options = new DialogOptions() { CloseButton = true, MaxWidth = MaxWidth.Small, CloseOnEscapeKey = true, FullWidth = true, BackgroundClass= "dialog-blur-back" };

            var confirmationDialog = await DialogService.ShowAsync<StoreGeneralDialog>(null, parameters, options);

            var result = await confirmationDialog.Result;

            if (result != null && !result.Canceled)
            {
                buttonConfigurationListing.ButtonLayoutListing.Remove(item);
            }
        }

        public void EditAddButtonLayoutPage(ButtonLayoutListing item) 
        { 
        
        }

        public void OpenAddButtonLayoutPage()
        {
            navigationManager.NavigateTo("/addbuttonlayoutview");
        }

        protected override void OnInitialized()
        {
            base.OnInitialized();
            InitDummyData();
        }

        private void InitDummyData()
        {
            buttonConfigurationListing = new ButtonConfigurationListing()
            {
                ButtonLayoutListing = [
            new ButtonLayoutListing()
            {
                Id = 123,
                ButtonLayoutName = "Breakfast",
                Description = "Yummy breakfast",
                Actions = [0,1],
                ButtonLayoutScreenOverview = new ButtonLayoutScreenOverview()
                {
                    Rows = 5,
                    Columns = 6
                }
            },
            new ButtonLayoutListing()
            {
                Id = 234,
                ButtonLayoutName = "Lunch",
                Description = "Yummy Lunch",
                Actions = [0,1],
                ButtonLayoutScreenOverview = new ButtonLayoutScreenOverview()
                {
                    Rows = 4,
                    Columns = 4
                }
            },
            new ButtonLayoutListing()
            {
                Id = 345,
                ButtonLayoutName = "Evening snacks",
                Description = "Yummy snacks",
                Actions = [0],
                ButtonLayoutScreenOverview = new ButtonLayoutScreenOverview()
                {
                    Rows = 7,
                    Columns = 7
                }
            },
            new ButtonLayoutListing()
            {
                Id = 456,
                ButtonLayoutName = "Dinner",
                Description = "Yummy dinner",
                Actions = [1],
                ButtonLayoutScreenOverview = new ButtonLayoutScreenOverview()
                {
                    Rows = 3,
                    Columns = 3
                }
            }
        ]
            };
        }
    }
}
