using System.Net.NetworkInformation;
using Common.Utility.Models;
using Microsoft.AspNetCore.Components;
using Microsoft.JSInterop;
using MudBlazor;
using Nextended.Core.DeepClone;
using Nextended.Core.Extensions;
using StoreInterface.Models.Location;
using StoresUI.Shared.Resources;
using StoresUI.Shared.Utils;
using StoreUI.Pages.Interfaces;
using StoreUI.Pages.Pages.CommonComponents;
using StoreUI.Pages.Services;

namespace StoreUI.Pages.Pages.ButtonLayoutFeature
{
    public partial class BulkButtonLayoutConfiguration
    {
        [Inject] IJSRuntime? JSRuntime { get; set; }

        [Inject] private IDialogService DialogService { get; set; }

        [Inject] private IAppState AppState { get; set; }

        [Inject] private SharedHeaderStateService? SharedHeaderStateService { get; set; }

        private bool IsHeaderVisible => SharedHeaderStateService?.IsHeaderVisible ?? false;

        [Parameter]
        public EventCallback OnClickOfCancelButtonOfBulkConfig { get; set; }

        /// <summary>
        /// This parameter represents the list of available locations.
        /// </summary>
        /// <remarks>
        /// <para>
        /// <b>What is this param:</b> This parameter holds a collection of <see cref="LocationModel"/> objects, 
        /// which represent the locations available for selection or configuration.
        /// </para>
        /// <para>
        /// <b>What is the use of this param:</b> It is used to provide location data to various components 
        /// or dialogs that require location-related information, such as assigning items to buttons.
        /// </para>
        /// <para>
        /// <b>Where it is being used:</b> This parameter is passed to dialogs like 
        /// <c>ButtonConfigAssignItemDialog</c> to display and manage location-specific configurations.
        /// </para>
        /// </remarks>
        [Parameter]
        public List<LocationModel> AvailableLocations { get; set; } = [];

        [Parameter]
        public EventCallback<ButtonLayoutScreenConfigModel> OnClickOfSaveButtonOfBulkConfig { get; set; }

        /// <summary>
        /// This param is used to track any unsaved changes.
        /// 
        /// This param is used while navigation to the previous screen
        /// for checking changes.
        /// </summary>
        private bool IsThereAnyChangeOnScreen = false;

        /// <summary>
        /// This param is bound with the grid's checkbox to show the UI as marked.
        /// 
        /// This param is used as binding value requires a property to be used to show
        /// the checkbox.
        /// </summary>
        private bool SetItemToCheckTrue { get; set; } = true;

        /// <summary>
        /// This param is used to contain the five flags related to "Show on button".
        /// 
        /// This param will be removed when button wise show on button functionality will be introduced.
        /// </summary>
        private ButtonLayoutDetailModel _buttonLayoutModel = new();
        [Parameter]
        public ButtonLayoutDetailModel ButtonLayoutModel
        {
            get => _buttonLayoutModel;
            set => _buttonLayoutModel = Utilities.Clone(value) ?? new ButtonLayoutDetailModel();
        }

        /// <summary>
        /// This param contains the basic required data for the assign items dialog
        /// as well as for the modify button dialog.
        /// 
        /// this param will have category and its repective items listed down in it.
        /// This param will not update with any user interaction as this will only showcase
        /// </summary>
        private DefaultButtonConfiguration defaultBtnConfig = new DefaultButtonConfiguration();
        [Parameter]
        public DefaultButtonConfiguration DefaultButtonConfig
        {
            get
            {
                return defaultBtnConfig;
            }
            set
            {
                defaultBtnConfig = value;
            }
        }

        /// <summary>
        /// This param is bound with the Select All checkbox present on the screen.
        /// 
        /// Upon selection of the checkbox, all the button will be marked as selected.
        /// Also this will reset when any assigned items are added.
        /// </summary>
        private bool isAllItemSelected = false;
        public bool IsAllItemSelected
        {
            get
            {
                return isAllItemSelected;
            }
            set
            {
                isAllItemSelected = value;
                SetAllItemsAsSelectedOrUnSelected(value);

            }
        }

        /// <summary>
        /// This param contains the button configurations which came from the 
        /// previous screen.
        /// 
        /// This is used to fetch the model details and bound with the UI button
        /// grid.
        /// 
        /// This param is also being updated upon assign item process and sent back
        /// to the previous screen with updated data.
        /// </summary>
        private ButtonLayoutScreenConfigModel selectedButtonLayoutScreenConfig = new();
        [Parameter]
        public ButtonLayoutScreenConfigModel SelectedButtonLayoutScreenConfig
        {
            get
            {
                return selectedButtonLayoutScreenConfig;
            }
            set
            {
                selectedButtonLayoutScreenConfig = Utilities.Clone(value) ?? new ButtonLayoutScreenConfigModel();
            }
        }

        /// <summary>
        /// This param contains the selected buttons in the list on which assign items 
        /// or modify items process will be performed.
        /// 
        /// Select all and unselect all process will also impact the data inside this
        /// param.
        /// </summary>
        private List<ButtonConfigModel> SelectedButtonsList = new();

        /// <summary>
        /// This method is used to check whether the particular button with identifier is 
        /// selected or not.
        /// </summary>
        /// <param name="identifier">
        /// This method needs the identifier present in the model to tract the selection of
        /// button.
        /// </param>
        /// <returns>
        /// true  => if button is selected with particular identifier.
        /// false => if button is selected with particular identifier.
        /// </returns>
        private bool IsItemSelected(string identifier) => SelectedButtonsList.FirstOrDefault(buttonConfigModel => buttonConfigModel.Id == identifier) != null;

        private bool IsSelectedButtonEmpty()
        {
          return  SelectedButtonsList.IsEmpty();
        }

        /// <summary>
        /// This method will be called from select all UI part.
        /// 
        /// This method will select all the buttons and will add the items in the
        /// SelectedButtonList
        /// 
        /// Upon unselection of all the items, the list will be cleared.
        /// </summary>
        /// <param name="isAllSelected"></param>
        private void SetAllItemsAsSelectedOrUnSelected(bool isAllSelected)
        {
            if (isAllSelected)
            {
                SelectedButtonsList.Clear();
                SelectedButtonsList = SelectedButtonLayoutScreenConfig.Buttons.Clone();
                for (int i = 0; i < SelectedButtonLayoutScreenConfig.Rows; i++)
                {
                    for (int j = 0; j < SelectedButtonLayoutScreenConfig.Columns; j++)
                    {
                        if (!SelectedButtonsList.Any(item => item.Id == $"{i}{j}"))
                        {
                            SelectedButtonsList.Add
                            (
                                new ButtonConfigModel
                                {
                                    Id = $"{i}{j}",
                                }
                            );
                        }

                    }
                }
            }
            else
            {
                SelectedButtonsList.Clear();
            }
            InvokeAsync(StateHasChanged);
        }

        /// <summary>
        /// This method will add the selected button to the SelectedButtonList and if
        /// item already exist, it will be removed.
        /// 
        /// Here, if selected item already exist in the main list we are fetching it 
        /// otherwise creating new.
        /// 
        /// Based on the selection if user has selected all the buttons this will also 
        /// trgger the flag of Select All and mark the checkbox. and same goes other way.
        /// i.e. from all selected, if anyone button is unselected it will uncheck the 
        /// checkbox of Select all.
        /// 
        /// This is utilizing the identifier to identify particular button from the 
        /// Shared list of button from previous screen and adding it to the SelectedButtonList.
        /// </summary>
        /// <param name="buttonId">
        /// This param is string and used to identify the particular button from main list.
        /// </param>
        private void AddButtonToSelectedItems(string buttonId)
        {
            var buttonGridDetail = SelectedButtonsList.FirstOrDefault(item => item.Id == buttonId);
            if (buttonGridDetail != null)
            {
                SelectedButtonsList.RemoveAll(buttonConfigModel => buttonConfigModel.Id == buttonId);
            }
            else
            {
                if (!SelectedButtonLayoutScreenConfig.Buttons.IsEmpty())
                {
                    var buttonDetail = SelectedButtonLayoutScreenConfig.Buttons.FirstOrDefault(button => button.Id == buttonId);
                    if (buttonDetail != null)
                    {
                        SelectedButtonsList.Add(buttonDetail);
                        isAllItemSelected = SelectedButtonsList.Count == SelectedButtonLayoutScreenConfig.Rows * SelectedButtonLayoutScreenConfig.Columns;
                        InvokeAsync(StateHasChanged);
                        return;
                    }
                }
                SelectedButtonsList.Add(new ButtonConfigModel { Id = buttonId });
            }
            isAllItemSelected = SelectedButtonsList.Count == SelectedButtonLayoutScreenConfig.Rows * SelectedButtonLayoutScreenConfig.Columns;
            InvokeAsync(StateHasChanged);
        }

        /// <summary>
        /// This method is bound with the dropzone.
        /// 
        /// This method has logic to swap the position of two button grid layout. This method will
        /// only work when there is any item rendered in the button layout.
        /// </summary>
        /// <param name="updatedDropdownItem"></param>
        private void ItemUpdated(MudItemDropInfo<ButtonConfigModel> updatedDropdownItem)
        {
            var item = SelectedButtonLayoutScreenConfig.Buttons.FirstOrDefault(button => button.Id == updatedDropdownItem.DropzoneIdentifier);
            if (item != null)
            {
                var index = SelectedButtonLayoutScreenConfig.Buttons.IndexOf(item);
                var dropdownItemId = updatedDropdownItem.Item?.Id;
                if (!string.IsNullOrEmpty(dropdownItemId))
                {
                    SelectedButtonLayoutScreenConfig.Buttons[index].Id = dropdownItemId;
                }
            }

            var dropdownItem = updatedDropdownItem.Item;
            if (dropdownItem != null)
            {
                dropdownItem.Id = updatedDropdownItem.DropzoneIdentifier;
            }
        }

        /// <summary>
        /// This method is used in UI part under the dropzones.
        /// 
        /// This function is used to check whether the identifier of individual button already exists or 
        /// not.
        /// 
        /// if button layout already exist, then ItemRenderer will draw the UI of particular button layout.
        /// else dropzone's Icon button will be drawn.
        /// </summary>
        /// 
        /// <param name="id">
        /// This function access identifier in the string format, which uniquly identifies UI and model
        /// component.
        /// </param>
        /// 
        /// <returns>
        /// True : if identifier already exists in the listing.
        /// False: if identifier do not exist in the listing.
        /// </returns>
        public bool IsDataThereWithIdentifier(string id)
        {
            foreach (var item in SelectedButtonLayoutScreenConfig.Buttons)
            {
                if (item.Id == id)
                {
                    return true;
                }
            }
            return false;
        }

        /// <summary>
        /// This method is bound with the Assign Items button 
        /// 
        /// This button will open the dialog showing the Item configuration operation for
        /// Button.
        /// 
        /// Upon successfull configurations, the content will be set in the Button grid in ascending
        /// order.
        /// 
        /// otherwise dialog dismisses and no changes will be performed.
        /// </summary>
        private async void OnClickOfAssignItems()
        {
            var parameters = new DialogParameters<ButtonConfigAssignItemDialog>
            {
                {dialog => dialog.DefaultButtonConfig, DefaultButtonConfig },
                {dialog => dialog.AvailableLocations, AvailableLocations },
                {dialog => dialog.SelectedButtonsList, SelectedButtonsList },
            };
            var options = new DialogOptions() { BackdropClick = false, CloseButton = false, NoHeader = true, MaxWidth = MaxWidth.ExtraExtraLarge, CloseOnEscapeKey = false, FullWidth = true, BackgroundClass = "my-custom-class" };
            var dialog = await DialogService.ShowAsync<ButtonConfigAssignItemDialog>(string.Empty, parameters, options);
            var result = await dialog.Result;
            if (result != null && !result.Canceled)
            {
                var returnedResult = await dialog.GetReturnValueAsync<List<ButtonConfigModel>>();
                if (returnedResult != null)
                {
                    var buttonGridDetailList = returnedResult.Where(item => item.Item != null).ToList();
                    await AssignItemsToTheSelectedButtons(buttonGridDetailList);
                    await InvokeAsync(StateHasChanged);
                    IsThereAnyChangeOnScreen = true;
                }
            }
        }

        /// <summary>
        /// This method is bound with UI button of Modify buttons on screen.
        /// 
        /// This method will show the dialog of modify buttons and pass the required 
        /// configurations in to it such as default data required for the dialog etc.
        /// 
        /// Based on successfull response from dialog with data, it will be applied in
        /// the button grid list in ButtonGridDetail list.
        /// 
        /// Also this will update the flag for validation to trigger upon cancel or back
        /// operation.
        /// </summary>
        private async void OnClickOfModifyButtons()
        {
            var parameters = new DialogParameters<ButtonConfigModifyButtonDialog>
            {
                {dialog => dialog.DefaultButtonConfig, DefaultButtonConfig },
                {dialog => dialog.SelectedButtonsList, SelectedButtonsList },
            };
            var options = new DialogOptions { BackdropClick = false, CloseButton = false, NoHeader = true, MaxWidth = MaxWidth.ExtraExtraLarge, CloseOnEscapeKey = false, FullWidth = true, BackgroundClass = "my-custom-class" };
            var dialog = await DialogService.ShowAsync<ButtonConfigModifyButtonDialog>(string.Empty, parameters, options);
            var result = await dialog.Result;
            if (result is { Canceled: false })
            {
                var returnedResult = await dialog.GetReturnValueAsync<List<ButtonConfigModel>>();
                if (returnedResult != null)
                {
                    var buttonGridDetailList = returnedResult.Where(item => item.Type != null).ToList();
                    await AssignItemsToTheSelectedButtons(buttonGridDetailList);
                    await InvokeAsync(StateHasChanged);
                    IsThereAnyChangeOnScreen = true;
                }
            }
        }

        /// <summary>
        /// This method will be fired from the result of the Assigned items dialog.
        /// 
        /// Post successfull assignment of the items, this method will apply the button
        /// configuration in the main List of button.
        /// 
        /// The button which will be replaced in the main list will be based on the identifier.
        /// Remaining all the button configurations will be as it is.
        /// 
        /// Also, This method will clear the selection of button as Save operation is performed 
        /// from the assigned items dialog.
        /// </summary>
        /// <param name="buttonConfigs">
        /// This method needs list of ButtonGridDetail which will have changed configurations of 
        /// selected buttons.
        /// </param>
        /// <returns></returns>
        private async Task AssignItemsToTheSelectedButtons(List<ButtonConfigModel> buttonConfigs)
        {
            await IsBusyFor(async () =>
            {
                if (!SelectedButtonLayoutScreenConfig.Buttons.IsEmpty())
                {
                    foreach (var buttonConfig in buttonConfigs)
                    {
                        SelectedButtonLayoutScreenConfig.Buttons = SelectedButtonLayoutScreenConfig.Buttons
                            .Where(button => button.Id != buttonConfig.Id)
                            .ToList();

                        SelectedButtonLayoutScreenConfig.Buttons.Add(buttonConfig);
                    }
                }
                else
                {
                    SelectedButtonLayoutScreenConfig.Buttons = buttonConfigs.CloneDeep();
                }

                IsAllItemSelected = false;
            });
        }

        /// <summary>
        /// This method will be called through save button.
        /// 
        /// This method will close the dialog and pass the changed button grid
        /// to the calling screen.
        /// </summary>
        private async Task OnClickOfSaveButton()
        {
            /*AppState.ClearState(Strings.KeyButtonLayoutScreenConfigModel);
            AppState.ClearState(Strings.KeyDefaultConfiguration);
            AppState.ClearState(Strings.KeyButtonLayoutModel);
            AppState.SetState(Strings.KeyBulkConfigResult, SelectedButtonLayoutScreenConfig);
            await NavigateBack();*/
            await OnClickOfSaveButtonOfBulkConfig.InvokeAsync(SelectedButtonLayoutScreenConfig);
        }

        public async Task NavigateBack()
        {
            //await JS.InvokeVoidAsync("history.back");
            OnClickOfCancelButtonOfBulkConfig.InvokeAsync();
        }

        /// <summary>
        /// This method is bound with the back arrow of app bar and from the cancel button.
        /// 
        /// This method will check for whether there are any unsaved changes or not.
        /// 
        /// If there are any changes then, it will show the unsaved changes dialog box. else
        /// It will navigate user back to previous screen.
        /// </summary>
        private async Task OnClickOfCancelButton()
        {
            if (IsThereAnyChangeOnScreen)
            {
                ShowUnsavedChangesDialog();
            }
            else
            {
                await NavigateBack();
            }
        }

        /// <summary>
        /// This is general method to Show the Cancel dialog.
        /// 
        /// this will show the user that there are unsaved changes present on the screen. upon
        /// discarding the changes, it will remove all the changes. while choosing Keep Editing
        /// It will allow user to stay where user was.
        /// </summary>
        private async void ShowUnsavedChangesDialog()
        {
            var parameters = new DialogParameters<StoreGeneralDialog>
            {
                 { dialog => dialog.ContentText, AppStrings.ChangesNotSavedMsg },
                 { dialog => dialog.PositiveBtnTxt, AppStrings.KeepEditing },
                 { dialog => dialog.NegativeBtnTxt, AppStrings.DiscardChanges},
                 { dialog => dialog.Color, Color.Error },
                 { dialog => dialog.IsShowNegativeButton, true},
                 { dialog => dialog.DialogTitle, AppStrings.ChangesNotSavedTitle},
                 { dialog => dialog.VariantData, Variant.Text}
            };
            var confirmationDialog = await DialogService.ShowAsync<StoreGeneralDialog>(null, parameters, StoreGeneralDialog.GetDialogOptions());
            var result = await confirmationDialog.Result;
            if (result != null && result.Canceled)
            {
                confirmationDialog.Close();
                await NavigateBack();
            }
            else
            {
                confirmationDialog.Close();
            }
        }

        private string GetMarginBasedOnHeader()
        {
            return IsHeaderVisible ? "margin-top: 22px;" : "margin-top: 72px;";
        }
    }
}
