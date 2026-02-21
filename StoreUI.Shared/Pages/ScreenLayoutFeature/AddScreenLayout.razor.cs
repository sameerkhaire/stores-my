using Common.Utility.Models.ScreenLayoutModels;
using Microsoft.AspNetCore.Components;
using Microsoft.JSInterop;
using MudBlazor;
using StoresUI.Shared;
using StoresUI.Shared.Resources;
using StoresUI.Shared.Utils;
using StoreUI.Pages.Pages.CommonComponents;
using System.Drawing;
using System.Text.RegularExpressions;

namespace StoreUI.Pages.Pages.ScreenLayoutFeature
{
    public partial class AddScreenLayout
    {
        [Inject] IDialogService DialogService { get; set; }
        [Inject] NavigationManager navigationManager { get; set; }
        [Inject] IJSRuntime JSRuntime { get; set; }

        private bool IsErrorForProperName = false;
        private bool IsErrorForProperDescription = false;
        private string NameFieldValidationMessage = "";
        private string DescFieldValidationMessage = "";
        public bool IsValidate { get; set; } = false;

        /// <summary>
        /// This param contains value of height and the width set in the razor component
        /// for Added screen Layout block.
        /// </summary>
        private int AddWidgetBlockHeightWidth = 160;
        string[] errors = { };
        public MudDropContainer<ScreenLayoutDetailsModel> _dropContainer;


        public int _selectedRows = 6;
        public int _selectedColumns = 6;

        /// <summary>
        /// This list is bound with the dropzone of the razor component.
        /// 
        /// This list will update based on the tab selection.
        /// </summary>
        private List<ScreenLayoutDetailsModel> _dropZoneDataList = new ();
        public List<ScreenLayoutDetailsModel> DropZoneDataList
        {
            get
            {
                return _dropZoneDataList;
            }
            set
            {
                _dropZoneDataList.Clear ();
                _dropZoneDataList.AddRange (value);
            }
        }




        /// <summary>
        /// This param is used to identify the type of the device is selected from the tab
        /// 
        /// Using this, it would be easy to identify the view whether it is web, mobile or 
        /// tablet is selected.
        /// 
        /// This enum contains 3 values.
        /// 
        /// Web = 0
        /// Mobile = 1
        /// Tablet = 2
        /// 
        /// </summary>
        private ScreenLayoutDeviceTypeEnum _deviceTypeEnum;
        public ScreenLayoutDeviceTypeEnum CurrentSelectedDeviceTypeEnum
        {
            get
            {
                return _deviceTypeEnum;
            }
            set
            {
                this._deviceTypeEnum = value;
            }
        }




        /// <summary>
        /// This param is used to handle the screen title.
        /// 
        /// i.e. 
        /// Add Screen Layout = if user comes with add new screen layout option.
        /// Edit Screen Layout = if user comes with edit option to edit the screen layout.
        /// </summary>
        private string managescreentitle;
        public string ManageScreenTitle
        {
            get
            {
                return managescreentitle;
            }
            set
            {
                managescreentitle = value;
            }
        }




        /// <summary>
        /// This param is used to save the old data.
        /// 
        /// Here old data is the one which came from previous screen by the means of edit.
        /// 
        /// This model is used to prefill the data in the field and compare the same at the time
        /// of saving the data.
        /// </summary>
        private ScreenLayoutListModel screenLayoutConfigurationModel;
        private ScreenLayoutListModel OldDataOfScreenLayoutConfigModel
        {
            get
            {
                return screenLayoutConfigurationModel;
            }
            set
            {
                screenLayoutConfigurationModel = value;
            }
        }
      



        /// <summary>
        /// This param is responsible for updating the changes performed by the user in the fields.
        /// 
        /// This model also contains the screen layout listing blocks which would further be utilized
        /// for merging and deleting.
        /// </summary>
        private ScreenLayoutListModel screenLayoutConfigModel;
        public ScreenLayoutListModel ScreenLayoutConfigModel
        {
            get
            {
              return screenLayoutConfigModel;
            }
            set
            {
                screenLayoutConfigModel = value;
            }
        }

        [Parameter, SupplyParameterFromQuery(Name = "screenLayout")]
        public string ScreenLayoutParameter { get; set; }




        /// <summary>
        /// This method used for initialize data.
        /// </summary>
        protected override void OnInitialized()
        {
            base.OnInitialized();
            ScreenLayoutConfigModel = new ScreenLayoutListModel() { ScreenLayoutName = "", Description = "" };
            OldDataOfScreenLayoutConfigModel=new ScreenLayoutListModel();
            try
            {
                if (ScreenLayoutParameter != null)
                {
                    var screenLayoutItem = System.Text.Json.JsonSerializer.Deserialize<ScreenLayoutConfigModel>(ScreenLayoutParameter);
                    if (screenLayoutItem != null)
                    {
                        OldDataOfScreenLayoutConfigModel.ScreenLayoutName= screenLayoutItem.ScreenLayoutName;
                        OldDataOfScreenLayoutConfigModel.Description = screenLayoutItem.Description;

                        ScreenLayoutConfigModel.ScreenLayoutName = screenLayoutItem.ScreenLayoutName;
                        ScreenLayoutConfigModel.Description = screenLayoutItem.Description;
                        ManageScreenTitle = @Strings.EditScreenLayout;
                    }
                }
                else
                {
                    ManageScreenTitle = @Strings.AddScreenLayout;
                }
            }
            catch (Exception ex)
            {
                string message = ex.Message;
            }

            SetDummyDataForWidgetsSection();
        }




        /// <summary>
        /// Below method is responsible for generating the dummy data for the 3 widgets which needs
        /// to be shown upon selection of the device type.
        /// 
        /// REMOVE THIS METHOD ONCE REAL DATA SET UP IS DONE.
        /// </summary>
        private void SetDummyDataForWidgetsSection()
        {
            ScreenLayoutConfigModel.WebDeviceTabScreenLayoutList =
            [
                new ScreenLayoutDetailsModel()
                {
                    ScreenDetailId = 123,
                    IconName = "",
                    ItemText = "",
                    IsItemSelected = false,
                    Identifier="00"
                },
                new ScreenLayoutDetailsModel()
                {
                    ScreenDetailId = 234,
                    IconName = "",
                    ItemText = "",
                    IsItemSelected = false,
                    Identifier="01"
                },
                new ScreenLayoutDetailsModel()
                {
                    ScreenDetailId = 345,
                    IconName = "",
                    ItemText = "",
                    IsItemSelected = false,
                    Identifier="02"
                }
            ];
            ScreenLayoutConfigModel.MobileDeviceTabScreenLayoutList = [
                new ScreenLayoutDetailsModel()
                {
                    ScreenDetailId = 456,
                    IconName = "",
                    ItemText = "",
                    IsItemSelected = false,
                    Identifier="00"
                },
                new ScreenLayoutDetailsModel()
                {
                    ScreenDetailId = 567,
                    IconName = "",
                    ItemText = "",
                    IsItemSelected = false,
                    Identifier="01"
                },
                new ScreenLayoutDetailsModel()
                {
                    ScreenDetailId = 678,
                    IconName = "",
                    ItemText = "",
                    IsItemSelected = false,
                    Identifier="02"
                }
            ];
            ScreenLayoutConfigModel.TabletDeviceTabScreenLayoutList = [
                new ScreenLayoutDetailsModel()
                {
                    ScreenDetailId = 789,
                    IconName = "",
                    ItemText = "",
                    IsItemSelected = false,
                    Identifier="00"
                },
                new ScreenLayoutDetailsModel()
                {
                    ScreenDetailId = 890,
                    IconName = "",
                    ItemText = "",
                    IsItemSelected = false,
                    Identifier="01"
                },
                new ScreenLayoutDetailsModel()
                {
                    ScreenDetailId = 901,
                    IconName = "",
                    ItemText = "",
                    IsItemSelected = false,
                    Identifier="02"
                }
            ];
            DropZoneDataList = ScreenLayoutConfigModel.WebDeviceTabScreenLayoutList;
        }




        /// <summary>
        /// This method is bound with the dropzone.
        /// 
        /// This method has logic to swap the position of two button grid layout. This method will
        /// only work when there is any item rendered in the button layout.
        /// </summary>
        /// <param name="dropItem"></param>
        private void ItemUpdated(MudItemDropInfo<ScreenLayoutDetailsModel> dropItem)
        {
            var item = ScreenLayoutConfigModel.WebDeviceTabScreenLayoutList.FirstOrDefault(x => x.Identifier == dropItem.DropzoneIdentifier);
            if (item != null)
            {
                var index = ScreenLayoutConfigModel.WebDeviceTabScreenLayoutList.IndexOf(item);
                ScreenLayoutConfigModel.WebDeviceTabScreenLayoutList[index].Identifier = dropItem.Item.Identifier.ToString();
            }
            dropItem.Item.Identifier = dropItem.DropzoneIdentifier;
        }




        /// <summary>
        /// This method use for save screen layout config details.
        /// </summary>
        private void OnClickOfSaveButton()
        {
            if(ValidateInputs())
            {
                var item = System.Text.Json.JsonSerializer.Serialize(ScreenLayoutConfigModel);
                navigationManager.NavigateTo($"/screenlayoutlist?managescreenLayout={item}");
            }
        }




        /// <summary>
        /// This method used for show popup message.
        /// </summary>
        private void OnCancelClick()
        {
            NavigateBackToListingScreen();
        }




        /// <summary>
        /// This method will be called upon click of cancel or the back button press.
        /// 
        /// This function will check whether there are any changes performed or not. 
        /// If there are any changes, then it will show the unsaved changes dialog. other wise
        /// It will allow user to navigate back to the listing screen.
        /// </summary>
        private async void NavigateBackToListingScreen()
        {
            try
            {
                if (!string.IsNullOrEmpty(OldDataOfScreenLayoutConfigModel.ScreenLayoutName))
                {
                    if ((OldDataOfScreenLayoutConfigModel.ScreenLayoutName != ScreenLayoutConfigModel.ScreenLayoutName) || (OldDataOfScreenLayoutConfigModel.Description != ScreenLayoutConfigModel.Description))
                    {
                        ShowCancelDialog();
                    }
                    else
                    {
                        await JSRuntime.InvokeVoidAsync("history.back");
                    }
                }
                else if (!string.IsNullOrEmpty(ScreenLayoutConfigModel.ScreenLayoutName) || !string.IsNullOrEmpty(ScreenLayoutConfigModel.Description))
                {
                    ShowCancelDialog();
                }
                else
                {
                    await JSRuntime.InvokeVoidAsync("history.back");
                }
            }
            catch (Exception ex)
            {
                string msg = ex.Message;
            }
        }




        /// <summary>
        /// This mentod used for show popup.
        /// </summary>
        private async void ShowCancelDialog()
        {
            var parameters = new DialogParameters<StoreGeneralDialog>
            {
                 { dialog => dialog.ContentText, AppStrings.CancelScreenLayoutConfirmation },
                 { dialog => dialog.PositiveBtnTxt, AppStrings.KeepEditing },
                 { dialog => dialog.NegativeBtnTxt, AppStrings.DiscardChanges},
                 { dialog => dialog.IsShowNegativeButton, true},
                 { dialog => dialog.DialogTitle, AppStrings.ChangesNotSavedTitle},
                 { dialog => dialog.VariantData, Variant.Text}
            };

            var options = new DialogOptions() { CloseButton = true, MaxWidth = MaxWidth.Small, CloseOnEscapeKey = true, FullWidth = true, BackgroundClass = "background-blur-class" };

            var confirmationDialog = await DialogService.ShowAsync<StoreGeneralDialog>(null, parameters, options);

            var result = await confirmationDialog.Result;

            if (result != null && result.Canceled)
            {
                ScreenLayoutConfigModel.ScreenLayoutName = OldDataOfScreenLayoutConfigModel.ScreenLayoutName;
                ScreenLayoutConfigModel.Description = OldDataOfScreenLayoutConfigModel.Description;
                confirmationDialog.Close();
                await JSRuntime.InvokeVoidAsync("history.back");
            }
            else
            {
                confirmationDialog.Close();
            }
        }




        /// <summary>
        /// This method used for validate user input.
        /// </summary>
        /// <returns></returns>
        private bool ValidateInputs()
        {
            bool status=true;
            try
            {
                IsErrorForProperName = false;
                IsErrorForProperDescription = false;
                if (string.IsNullOrEmpty(ScreenLayoutConfigModel.ScreenLayoutName))
                {
                    status = false;
                    IsErrorForProperName = true;
                    NameFieldValidationMessage = AppStrings.MSG_ENTER_NAME;
                }
                if (!Regex.IsMatch(ScreenLayoutConfigModel.ScreenLayoutName, AppStrings.AllowedSpecialCharacterPattern))
                {
                    status=false;
                    IsErrorForProperName = true;
                    NameFieldValidationMessage = AppStrings.MSG_VALID_NAME;
                }

                if (!string.IsNullOrEmpty(ScreenLayoutConfigModel.Description))
                {
                    if (!Regex.IsMatch(ScreenLayoutConfigModel.Description, AppStrings.AllowedSpecialCharacterPattern))
                    {
                        status = false;
                        IsErrorForProperDescription = true;
                        DescFieldValidationMessage = AppStrings.MSG_VALID_DESCRIPTION;
                    }
                }
               return status;
            }
            catch (Exception ex)
            {
                string msg = ex.Message;
            }
            return status;
        }




        /// <summary>
        /// This method used for go back.
        /// </summary>
        public void OnBackClick()
        {
            NavigateBackToListingScreen();
        }




       /// <summary>
       /// This method for web tab.
       /// </summary>
        public void OnClickOfWebTab()
        {
            CurrentSelectedDeviceTypeEnum = ScreenLayoutDeviceTypeEnum.Web;
            DropZoneDataList = ScreenLayoutConfigModel.WebDeviceTabScreenLayoutList;
            _dropContainer.Refresh();
        }




       /// <summary>
       /// This method use for mobile tab.
       /// </summary>
        public void OnClickOfMobileTab()
        {
            CurrentSelectedDeviceTypeEnum = ScreenLayoutDeviceTypeEnum.Mobile;
            DropZoneDataList = ScreenLayoutConfigModel.MobileDeviceTabScreenLayoutList;
            _dropContainer.Refresh();
        }




        /// <summary>
        /// This method used for tablet tab.
        /// </summary>
        public void OnClickOfTabletTab()
        {
            CurrentSelectedDeviceTypeEnum = ScreenLayoutDeviceTypeEnum.Tablet;
            DropZoneDataList = ScreenLayoutConfigModel.TabletDeviceTabScreenLayoutList;
            _dropContainer.Refresh();
        }




        /// <summary>
        /// This method is called when tapped on any of the screen layout block to add widget.
        /// 
        /// This method also will be called upon tap of any checkbox present on the UI of add
        /// widget.
        /// 
        /// This method will set the flag in the listing model.
        /// 
        /// Here _dropContainer is set refresh as there is an open issue with mudblazor's dropzone,
        /// as we change any param within the listing bound to dropzone, then UI is not immidiatly 
        /// updated, when tried dragging the component, it will only update then.
        /// 
        /// Link: https://github.com/MudBlazor/MudBlazor/issues/4642
        /// </summary>
        /// <param name="screenDetail">
        /// This param is the model instance provided by the razor component. This is model
        /// on whose UI, the user has clicked.
        /// </param>
        /// <param name="isSelected">
        /// This is the updated flag indicating the operation performed i.e. either select or unselect.
        /// true = Selected.
        /// false = Unselected.
        /// </param>
        public void updateSelectionInList(ScreenLayoutDetailsModel screenDetail, bool isSelected)
        {
            screenDetail.IsItemSelected = isSelected;
            _dropContainer.Refresh();
        }




        /// <summary>
        /// This function will be called to fetch the latest styling of the button.
        /// 
        /// Depending upon the current selected tab enum, this method returns respective
        /// style for the button.
        /// </summary>
        /// <param name="screenLayoutDeviceType">
        /// This method requires int value indicating the Enum instance bound to an Int value.
        /// </param>
        /// <returns>
        /// As a return type is string, it returns entire string of style value back to the 
        /// component to provide the dynamic string.
        /// </returns>
        private string GetButtonStyle(int screenLayoutDeviceType)
        {
            if(screenLayoutDeviceType == (int)CurrentSelectedDeviceTypeEnum)
            {
                return $"text-transform:none; padding-left: 32px; padding-right: 32px; padding-top: 4px; padding-bottom: 4px; color: {AppColors.SecondaryGreen}; background-color: {AppColors.SecondaryGreenHighTranparent}; width: 150px;";
            }
            else
            {
                return $"text-transform:none; padding-left: 32px; padding-right: 32px; padding-top: 4px; padding-bottom: 4px; color: {AppColors.HintGray}; background-color: {AppColors.White}; width: 150px;";
            }
        }




        /// <summary>
        /// This function provides the style for the Add widget UI block.
        /// 
        /// Kept this method and style dynamic to support the merging functionality's support.
        /// 
        /// AddWidgetBlockHeightWidth is added as class level constant to define the height and 
        /// width of the block.
        /// </summary>
        /// <param name="isItemSelected">
        /// This method requires the next stage of selection in form of boolean.
        /// true = Selected.
        /// false = Unselected.
        /// </param>
        /// <returns>
        /// Based on the available parameter, if true, it will return the selected style in form
        /// of a string to the calling razor component.
        /// 
        /// else it will return the unselected style of of the razor component in the form of string.
        /// </returns>
        private string GetAddWidgetBlockStyle(bool isItemSelected)
        {
            if (isItemSelected) 
            {
                return $"position: relative; border-width: 2px; margin: 4px;padding: 4px; border-color: {AppColors.SecondaryGreen}; border-radius: 2px; height: {AddWidgetBlockHeightWidth}px; width: {AddWidgetBlockHeightWidth}px;";
                //return $"width: {AddWidgetBlockHeightWidth}px; margin: 2px; height: {AddWidgetBlockHeightWidth}px; border-width: 2px; border-color: {AppColors.SecondaryGreen}; border-radius: 4px;";
            }
            else
            {
                return $"position: relative; border-width: 2px; margin: 4px; padding: 4px; border-color: {AppColors.BorderColor}; border-radius: 2px; height: {AddWidgetBlockHeightWidth}px; width: {AddWidgetBlockHeightWidth}px;";
                //return $"width: {AddWidgetBlockHeightWidth}px; margin: 2px; height: {AddWidgetBlockHeightWidth}px; border-width: 2px; border-color: {AppColors.BorderColor}; border-radius: 4px;";
            }
        } 
    }
}
