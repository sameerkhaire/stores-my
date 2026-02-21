using Common.models;
using Common.Models;
using Common.resources;
using Microsoft.AspNetCore.Components;
using MudBlazor;
using StoreWeb.Components.UiFragments;

namespace StoreWeb.Components.Pages
{
    public partial class ButtonListingLayout
    {
        [Inject] NavigationManager navigationManager { get; set; }
        [Inject] IDialogService DialogService { get; set; }

        public ButtonConfigurationListing buttonConfigurationListing = new ButtonConfigurationListing();

        [Parameter, SupplyParameterFromQuery(Name = "buttonLayout")]
        public string ButtonLayout { get; set; }
        public bool IsListingVisible = true;

        protected override void OnInitialized()
        {
            InitDummyData();
            if (!string.IsNullOrEmpty(ButtonLayout))
            {
                var buttonLayoutItem = System.Text.Json.JsonSerializer.Deserialize<ButtonLayoutConfigurationModel>(ButtonLayout);
                var layout = new ButtonLayoutListing();
                if (buttonLayoutItem != null) 
                { 
                    layout.Id = buttonLayoutItem.Id;
                    layout.ButtonLayoutName = buttonLayoutItem.ButtonLayoutName;
                    layout.Description = buttonLayoutItem.Description;
                    layout.Actions = buttonLayoutItem.Actions;
                    layout.ShowAdditionalInfoOnButton = buttonLayoutItem.ShowAdditionalInfoOnButton;
                    layout.ShowAddButtonTextOnButton = buttonLayoutItem.ShowAddButtonTextOnButton;
                    layout.ShowItemNameOnButton = buttonLayoutItem.ShowItemNameOnButton;
                    layout.ShowImageOnButton = buttonLayoutItem.ShowImageOnButton;
                    layout.ShowPriceOnButton = buttonLayoutItem.ShowPriceOnButton;
                }
                if (buttonLayoutItem != null)
                {
                    if (buttonLayoutItem.Id == 0)
                        buttonLayoutItem.Id = (int)(DateTimeOffset.UtcNow.ToUnixTimeMilliseconds() % int.MaxValue);
                    //TODO Maintain the update operation for these

                    if (!buttonConfigurationListing.ButtonLayoutListing.Any(item => item.Id == buttonLayoutItem.Id))
                    {
                        buttonConfigurationListing.ButtonLayoutListing.Insert(0, layout);
                    }
                    else
                    {
                        var indexOf = buttonConfigurationListing.ButtonLayoutListing.FindIndex(item => item.Id == buttonLayoutItem.Id);
                        if (indexOf >= 0)
                        {
                            buttonConfigurationListing.ButtonLayoutListing.RemoveAt(indexOf);
                            buttonConfigurationListing.ButtonLayoutListing.Insert(indexOf, layout);
                        }
                    }
                }
            }

        }


        public async Task OnDeleteOfButtonLayoutItem(ButtonLayoutListing item)
        {
            var parameters = new DialogParameters<StoreGeneralDialog>
            {
                { dialog => dialog.ContentText, AppStrings.DeleteButtonLayoutConfirmationTxt },
                { dialog => dialog.PositiveBtnTxt, AppStrings.Delete },
                { dialog => dialog.NegativeBtnTxt, AppStrings.Cancel},
                { dialog => dialog.Color, Color.Error },
                { dialog => dialog.IsShowNegativeButton, true},
                { dialog => dialog.DialogTitle, AppStrings.DeleteButtonLayoutDialogTitle},
                { dialog => dialog.VariantData, Variant.Text}
            };

            var options = new DialogOptions() { CloseButton = true, MaxWidth = MaxWidth.Small, CloseOnEscapeKey = true, FullWidth = true, BackgroundClass = "background-blur-class" };

            var confirmationDialog = await DialogService.ShowAsync<StoreGeneralDialog>(null, parameters, options);

            var result = await confirmationDialog.Result;

            if (result != null && !result.Canceled)
            {
                buttonConfigurationListing.ButtonLayoutListing.Remove(item);
            }
        }

        public void OnClickOfViewCategoryChange()
        {
            IsListingVisible = !IsListingVisible;
        }

        public void EditAddButtonLayoutPage(ButtonLayoutListing layoutItem)
        {
            var item = System.Text.Json.JsonSerializer.Serialize(layoutItem);
            navigationManager.NavigateTo($"/addbuttonlayoutview?buttonLayout={item}");
        }

        public void OpenAddButtonLayoutPage()
        {
            //navigationManager.NavigateTo("/addbutton");
            navigationManager.NavigateTo("/addbuttonlayoutview");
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
                        Actions = [0,1],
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
                        Actions = [0,1],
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
