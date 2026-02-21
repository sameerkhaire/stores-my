using System.Globalization;
using System.Text.RegularExpressions;
using System.Threading.Tasks;
using Common.Utility.Extensions;
using Common.Utility.Models;
using ESCPOS_NET.Utils;
using Microsoft.AspNetCore.Components;
using Microsoft.JSInterop;
using MudBlazor;
using Nextended.Core.DeepClone;
using Nextended.Core.Extensions;
using StoreApi;
using StoreInterface.Enums;
using StoreInterface.Models.Color;
using StoreInterface.Models.Item;
using StoreInterface.Models.Location;
using StoreInterface.Models.Screen;
using StoresUI.Shared.Resources;
using StoresUI.Shared.Utils;
using StoreUI.Pages.Interfaces;
using StoreUI.Pages.MockServices;
using StoreUI.Pages.Navigation;
using StoreUI.Pages.Pages.Base;
using StoreUI.Pages.Pages.CommonComponents;
using StoreUI.Pages.Services;

namespace StoreUI.Pages.Pages.ButtonLayoutFeature
{
    public partial class AddButtonLayoutView : AuthPageBase
    {
        [Inject] public IDialogService DialogService { get; set; }
        [Inject] IJSRuntime JSRuntime { get; set; }
        [Inject] IAppState AppState { get; set; }
        private List<int> RowsAndColumnList = new() { 1, 2, 3, 4, 5, 6, 7, 8, 9, 10 };
        private string ButtonLayoutScreenTitle = string.Empty;
        private bool IsErrorForProperScreenId = false;
        private bool IsErrorForProperName = false;
        private bool IsErrorForProperDescription = false;
        private string ScreenIdValidationMessage = string.Empty;
        private string NameFieldValidationMessage = string.Empty;
        private string DescFieldValidationMessage = string.Empty;
        private bool IsFirstMobileScreenCompleted = false;
        private bool IsBulkConfigurationEnabled = false;
   
        private MudSelect<string>? ScreensToEdit { get; set; }

        //This is temporary purpose remove it once you intergate with the actual data.
        private static string TestingImage = "https://fastly.picsum.photos/id/866/200/300.jpg?hmac=rcadCENKh4rD6MAp6V_ma-AyWv641M4iiOpe1RyFHeI";

        /// <summary>
        /// This object is Currently initialized with some data, however, this data will come from the API.
        /// Keep this instance as newly initialized. As this will get filled based on edit or add new data flow.
        /// 
        /// PLEASE REMOVE THE STATIC DATA PRESENT IN THIS INSTANCE AS IT IS FOR TESTING ONLY...
        /// </summary>
        private ButtonLayoutDetailModel _buttonLayoutDetailModel =
            new()
            {
                LayoutData = new ButtonLayoutConfigModel()
            };

        private ButtonLayoutDetailModel? ButtonLayoutDetailsUnchangedModel;

        private List<LayoutCopyOption<ButtonLayoutScreenConfigModel>> AvailableButtonLayoutScreensToCopyFrom = new();

        /// <summary>
        /// This flag is used to handle the click event issue faced in drop container.
        /// 
        /// when we have more than 3 columns and rows, clicking on any of the existing item 
        /// resulted in swapping of item with differently random configured cell as identifiers 
        /// were taken by default internally and being called to swap the items.
        /// 
        /// This flag will check whether Item is clicked or not to prevent the auto swapping
        /// issue in the grid.
        /// 
        /// This issue mentioned above is specific to the Android and iOS, Not specific to Web.
        /// 
        /// This flag will be set on click of grid item of button and will reset on the dialog close
        /// of the button.
        /// </summary>
        private bool IsClickEventInProgress = false;

        private List<LayoutCopyOption<ButtonLayoutScreenConfigModel>> FilteredAvailableButtonLayoutScreensToCopyFrom
        {
            get
            {
                var filtered = AvailableButtonLayoutScreensToCopyFrom
                    .Where(copyLayout => copyLayout.LayoutId != _buttonLayoutDetailModel.ButtonLayoutId).ToList();

                var currentLayoutScreenConfigs = _buttonLayoutDetailModel.LayoutData?.ScreenConfigs ?? new();
                for (var index = currentLayoutScreenConfigs.Count - 1; index >= 0; index--)
                {
                    var screenConfig = currentLayoutScreenConfigs[index];
                    if (screenConfig.Id == ScreenId)
                        continue;

                    filtered.Insert(0, new LayoutCopyOption<ButtonLayoutScreenConfigModel>
                    {
                        LayoutConfig = screenConfig,
                        LayoutId = _buttonLayoutDetailModel.ButtonLayoutId,
                        Name = $"{_buttonLayoutDetailModel.Name} - {screenConfig.Id}",
                    });
                }

                return filtered;
            }
        }

        MudForm form;

        public bool IsValidate { get; set; } = false;

        [Parameter] public string ErrorName { get; set; } = AppStrings.MSG_VALID_NAME;
        [Parameter] public string ErrorDescription { get; set; } = AppStrings.MSG_VALID_DESCRIPTION;


        private bool HasEditPermission { get; set; }
        private bool HasCreatePermission { get; set; }
        private bool HasViewPermission { get; set; }

        string[] errors = { };

        /// <summary>
        /// This parameter holds the list of available locations.
        /// </summary>
        /// <remarks>
        /// <para>
        /// <b>What is this param:</b> This parameter is a list of <see cref="LocationModel"/> objects representing the locations
        /// available for selection or configuration in the button layout screen.
        /// </para>
        /// <para>
        /// <b>What is the use of this param:</b> It is used to populate location-related data in the button configuration dialog
        /// and other UI components where location selection or display is required.
        /// </para>
        /// <para>
        /// <b>Where it is being used:</b> This parameter is primarily used in the button configuration dialog to provide
        /// location options for buttons. It is also referenced in methods that involve location-based operations or configurations.
        /// </para>
        /// </remarks>
        private List<LocationModel> AvailableLocations { get; set; } = [];

        /// <summary>
        /// This param is keeping the value of current selected button screen layout.
        /// 
        /// This parameter will be updated based on the changes performed in the screen layout configuration and in button grid view.
        /// </summary>
        private ButtonLayoutScreenConfigModel _buttonLayoutScreen = new();
        public ButtonLayoutScreenConfigModel SelectedButtonLayoutScreen
        {
            get
            {
                return _buttonLayoutScreen;
            }
            set
            {
                _buttonLayoutScreen = value;
                SelectedRows = value.Rows.ToString();
                SelectedColumns = value.Columns.ToString();
                SelectedScreenToEdit = value.Id;
                ScreensToEdit?.ForceRender(true);
            }
        }

        /// <summary>
        /// Gets or sets the default button configuration for the button
        /// layout designer.
        /// 
        /// This parameter is used to provide default values such as 
        /// available colors, button types, and category/item lists
        /// when configuring or designing a new button layout screen. 
        /// 
        /// It ensures that the UI components and dialogs have access to
        /// the necessary default settings and options for button creation
        /// and editing.
        /// </summary>
        private DefaultButtonConfiguration defaultBtnConfigs;
        public DefaultButtonConfiguration DefaultBtnConfigs
        {
            get { return defaultBtnConfigs; }
            set { defaultBtnConfigs = value; }
        }


        /// <summary>
        /// This param is used to show the text on the dropdown of Select screen to edit.
        /// This param value will update based on the selection of the value from the dropdown.
        /// </summary>
        private string _selectedScreenToEdit = string.Empty;
        public string SelectedScreenToEdit
        {
            get
            {
                return _selectedScreenToEdit;
            }
            set
            {
                var screenLayout = _buttonLayoutDetailModel.LayoutData?.ScreenConfigs.FirstOrDefault(screenConfig => screenConfig.Id == value);
                if (screenLayout != null)
                {
                    _buttonLayoutScreen = screenLayout;
                    SelectedRows = screenLayout.Rows.ToString();
                    SelectedColumns = screenLayout.Columns.ToString();
                }
                _selectedScreenToEdit = value.Trim();
                ScreenId = _selectedScreenToEdit;
                InvokeAsync(StateHasChanged);
            }
        }

        /// <summary>
        /// This param is used to show the text on the dropdown of copy button from.
        /// This param value will update based on the selection of the value from the dropdown.
        /// </summary>
        public LayoutCopyOption<ButtonLayoutScreenConfigModel>? SelectedButtonLayoutToCopyFrom { get; set; }

        /// <summary>
        /// This param is holding the row count for the button grid.
        /// This field will update based on the selection of values from dropdown
        /// </summary>
        private int _selectedRows = 1;
        public string SelectedRows
        {
            get
            {
                return _selectedRows.ToString();
            }
            set
            {
                _selectedRows = int.Parse(value);
                _buttonLayoutScreen.Rows = _selectedRows;
            }
        }

        /// <summary>
        /// This param is holding the column count for the button grid.
        /// This field will update based on the selection of values from dropdown
        /// </summary>
        private int _selectedColumns = 1;
        public string SelectedColumns
        {
            get
            {
                return _selectedColumns.ToString();
            }
            set
            {
                _selectedColumns = int.Parse(value);
                _buttonLayoutScreen.Columns = _selectedColumns;
            }
        }

        /// <summary>
        /// This param is bound with the textfield of Screen Id in Add button layout screen.
        /// 
        /// This field will be updated based on the selection of Select screen to edit dropdown.
        /// 
        /// Also, when any changes made to the textfield of screen ID, this param will update its
        /// value and upon pressing the Update button this field data will replace the old data in 
        /// listing of dropdown. 
        /// </summary>
        public string ScreenId { get; set; } = string.Empty;

        /// <summary>
        /// This param contains the list of string.
        /// 
        /// This data will be used to show the item listing in the select screen to edit dropdown.
        /// </summary>
        private List<string> _screenToEditListing = new();
        public List<string> ScreenToEditListing
        {
            get
            {
                return _screenToEditListing;
            }
            set
            {
                _screenToEditListing.Clear();
                value.ForEach(item => _screenToEditListing.Add(item));
            }
        }

        private List<ColorModel> _colors = new();

        public List<ColorModel> AvailableColors { get => _colors; }

        /// <summary>
        /// This param is used to convey the object from other screen in the form of Json format.
        /// </summary>
        [Parameter]
        public string ButtonLayoutId { get; set; } = string.Empty;

        [Parameter]
        public string ActionType { get; set; } = string.Empty;

        private bool IsViewMode { get; set; }
        private bool IsAddFlow { get; set; }
        /// <summary>
        /// This param contains the data which conveyed from previous screen...
        /// </summary>
        private ButtonLayoutListing oldData = new ButtonLayoutListing();
        private List<CategoryModel> CategoryList = new List<CategoryModel>();
        private List<ItemInfoModel> CategoryItemList = new List<ItemInfoModel>();
        /// <summary>
        /// This method is initialization method for the screen.
        /// </summary>
        /// 

        protected override async Task OnAuthenticatedInitializedAsync()
        {
            if (MainLayout != null)
            {                
                MainLayout.AppBarTitle = Strings.AddButtonLayout;   
            }
            GetPermission(); 
            SetMainButtonLayoutScreenAsDefault();
            await IsBusyFor(async () =>
            {
                await LoadInitialData();
                if (string.IsNullOrEmpty(ButtonLayoutId) || ButtonLayoutId.ToLower() == "add")
                {
                    //in case of add button layout flow, reset the ButtonLayoutId to empty.
                    if (ButtonLayoutId.ToLower() == "add")
                    {
                        ButtonLayoutId = string.Empty;
                    }
                    ButtonLayoutScreenTitle = Strings.AddButtonLayout;
                    ScreenToEditListing = _buttonLayoutDetailModel.LayoutData?.ScreenNames ?? [Strings.Main];
                    
                    IsAddFlow = true;
                    StateHasChanged();
                }
                else
                {
                    if (!string.IsNullOrEmpty(ActionType) && ActionType.ToLower() == "edit")
                    {
                        ButtonLayoutScreenTitle = Strings.EditButtonLayout;
                        IsViewMode = false;
                    }
                    else
                    {
                        ButtonLayoutScreenTitle = Strings.ViewButtonLayout;
                        IsViewMode = true;
                    }
                    IsAddFlow = false;
                    StateHasChanged();
                    var responseWrapper = await TerminalData.DataApi.ButtonLayoutGet<ButtonLayoutConfigModel>(
                        new ButtonLayoutIdRequest { ButtonLayoutId = ButtonLayoutId });

                    if (responseWrapper is { IsSuccess: true, Data: not null })
                    {
                        _buttonLayoutDetailModel = responseWrapper.Data?.ToButtonLayoutDetailModel() ?? new ButtonLayoutDetailModel();
                        foreach (var (button, updatedItem) in from buttonConfig in _buttonLayoutDetailModel.LayoutData?.ScreenConfigs ?? []
                                                              from button in buttonConfig.Buttons
                                                              let updatedItem = CategoryItemList.Find(item => item.ItemId == button.ItemId)
                                                              where updatedItem != null
                                                              select (button, updatedItem))
                        {
                            button.Item = updatedItem.Name;
                            button.ImageId = updatedItem.ImageId;
                            button.ItemCategoryId = updatedItem.CategoryId;
                            button.ItemPrice = updatedItem.PriceMax.HasValue && updatedItem.PriceMin != updatedItem.PriceMax
                                                            ? $"{updatedItem.PriceMin.ToString("C", CultureInfo.GetCultureInfo("en-US"))} - {updatedItem.PriceMax.Value.ToString("C", CultureInfo.GetCultureInfo("en-US"))}"
                                                            : updatedItem.PriceMin.ToString("C", CultureInfo.GetCultureInfo("en-US"));
                        }

                        ButtonLayoutDetailsUnchangedModel = _buttonLayoutDetailModel.CloneDeep();
                        ScreenToEditListing = _buttonLayoutDetailModel.LayoutData?.ScreenNames ?? [Strings.Main];
                        SelectedButtonLayoutScreen = _buttonLayoutDetailModel.LayoutData?.ScreenConfigs.FirstOrDefault() ?? GetMainLayoutScreen();
                        await InvokeAsync(StateHasChanged);
                    }
                }
                DefaultBtnConfigs = await GetDefaultConfigsForButtonType();
            });
        }


        private void GetPermission()
        {
            //Currently using Permission directly, Can change to Permission utitlity in future
            var user = TerminalData.DataApi.StoreUser;
            HasViewPermission = user.HasAllPermissions(Permission.ButtonLayoutView);
            HasEditPermission = user.HasAllPermissions(Permission.ButtonLayoutEdit);
            HasCreatePermission = user.HasAllPermissions(Permission.ButtonLayoutCreate);
            StateHasChanged();
        }

        /// <summary>
        /// Applies the bulk configuration operation to the current button layout screen.
        /// 
        /// This method is used to update the button layout screen with the configuration
        /// provided from the bulk configuration dialog. It is called from the bulk configuration
        /// dialog's save action to apply the selected bulk settings to the current screen.
        /// 
        /// </summary>
        /// 
        /// <param name="buttonConfigs">
        /// The <see cref="ButtonLayoutScreenConfigModel"/> instance containing the bulk configuration
        /// settings to be applied to the current button layout screen.
        /// </param>
        private async Task GetButtonLayoutFromBulkConfig(ButtonLayoutScreenConfigModel? buttonConfigs)
        {
            if (buttonConfigs != null)
            {
                await ApplyBulkConfigurationOperation(buttonConfigs);
                await InvokeAsync(StateHasChanged);
            }
        }

        private async Task LoadInitialData()
        {
            await Task.WhenAll(FetchCopyLayoutOptions(), GetCategoryList(), GetLocationsList());
            await GetItemListAsync();
        }

        /// <summary>
        /// Fetches the list of available locations for the logged-in user.
        /// This method is used to populate the `AvailableLocations` property with location data retrieved from the API.
        /// 
        /// It is being called during the initialization process of the page to ensure location data is available for use in the UI.
        /// </summary>
        private async Task GetLocationsList()
        {
            await IsBusyFor(async () =>
            {
                var request = new LocationTreeRequest
                {
                    Embed = "detail"
                };

                var response = await TerminalData.DataApi.LocationTree(request);

                if (response is { IsError: true })
                {
                    await ShowDialog(title: Strings.Error,
                        contentText: response.Error?.Message ?? string.Empty,
                        showNegativeButton: false,
                        positiveBtnText: Strings.Ok,
                        negativeBtnText: null);
                    return;
                }

                // Logged-in user locations
                AvailableLocations = response.Data?.ToList() ?? [];
            });
        }

        private async Task GetCategoryList()
        {
            var response = await TerminalData.DataApi.CategorySearch(new CategorySearchRequest()
            {
                IncludeInactive = false,
                Limit = int.MaxValue,
                ReturnCount = true,
                Order = 1,
                Offset = 0
            });

            CategoryList = response?.Data ?? new();
        }

        /// <summary>
        /// Handles the cancel action for the bulk configuration dialog.
        /// 
        /// This method is used to reset the bulk configuration state 
        /// when the user cancels the bulk configuration operation.
        /// 
        /// It is called from the bulk configuration dialog's cancel 
        /// button event handler.
        /// </summary>
        private void OnClickOfCancelButtonOfBulkConfig()
        {
            IsBulkConfigurationEnabled = false;
        }

        /// <summary>
        /// Handles the save action for the bulk configuration dialog.
        /// 
        /// This method is called from the bulk configuration dialog
        /// when the user clicks the save button.
        /// 
        /// It accepts a <see cref="ButtonLayoutScreenConfigModel"/> 
        /// parameter containing the bulk configuration settings to apply.
        /// 
        /// The method disables the bulk configuration UI and applies the
        /// provided configuration to the current button layout screen.
        /// </summary>
        /// 
        /// <param name="buttonConfig">
        /// The <see cref="ButtonLayoutScreenConfigModel"/> instance 
        /// containing the bulk configuration settings to be applied.
        /// </param>
        /// 
        /// <returns>
        /// A task representing the asynchronous operation.
        /// </returns>
        private async Task OnClickOfSaveButtonOfBulkConfig(ButtonLayoutScreenConfigModel buttonConfig)
        {
            IsBulkConfigurationEnabled = false;
            await GetButtonLayoutFromBulkConfig(buttonConfig);
        }

        /// <summary>
        /// Asynchronously retrieves the list of items from the data API,
        /// including inactive items, and stores them in <c>mCategoryItemList</c>.
        /// </summary>
        /// <remarks>
        /// This method sets <c>mCategoryItemList</c> to an empty list if the API response is null
        /// or if an exception occurs during the fetch operation.
        /// </remarks>
        /// <returns>A task representing the asynchronous operation.</returns>
        private async Task GetItemListAsync()
        {
            var request = new ItemSearchRequest
            {
                Limit = int.MaxValue,
                Order = 1,
                Offset = 0,
                IncludeInactive = false
            };

            var response = await TerminalData.DataApi.ItemSearch(request);
            CategoryItemList = response?.Data ?? new List<ItemInfoModel>();

        }

        private async Task FetchCopyLayoutOptions()
        {
            var responseWrapper =
                await TerminalData.DataApi.ButtonLayoutSearchDetail<ButtonLayoutConfigModel>(new());
            var buttonLayoutInfoModel = responseWrapper.Data ?? new();
            var buttonLayoutConfigs = buttonLayoutInfoModel.Select(infoModel => infoModel.ToButtonLayoutDetailModel());

            AvailableButtonLayoutScreensToCopyFrom.Clear();
            foreach (var buttonLayoutConfig in buttonLayoutConfigs)
            {
                var layoutName = buttonLayoutConfig.Name;
                var availableScreenConfigs = buttonLayoutConfig.LayoutData?.ScreenConfigs ?? new();

                foreach (var screenConfig in availableScreenConfigs)
                {
                    AvailableButtonLayoutScreensToCopyFrom.Add(new()
                    {
                        LayoutConfig = screenConfig,
                        Name = $"{layoutName} - {screenConfig.Id}",
                        LayoutId = buttonLayoutConfig.ButtonLayoutId,
                    }
                    );
                }
            }

            await InvokeAsync(StateHasChanged);
        }

        /// <summary>
        /// This method Sets the MAIN button layout screen in the field.
        /// 
        /// Upon delete of any screen layout or while loading any configuration regardless of
        /// preconfigured button configuration or edit configuration, This method will be used
        /// to set the button layout screen as default to be shown first.
        /// 
        /// This method first obtains the ButtonLayoutScreen instance data if there is any data
        /// already present in the existing button layout screens, else it creates new MAIN 
        /// screen layout to be presented.
        /// </summary>
        private void SetMainButtonLayoutScreenAsDefault()
        {
            var mainButtonLayout = _buttonLayoutDetailModel.LayoutData?.ScreenConfigs.FirstOrDefault(screenConfig => screenConfig.Id == Strings.Main);

            if (mainButtonLayout == null)
            {
                mainButtonLayout = GetDefaultLayoutScreen();
                _buttonLayoutDetailModel.LayoutData?.ScreenConfigs.Insert(0, mainButtonLayout);
            }

            SelectedButtonLayoutScreen = mainButtonLayout;
        }

        /// <summary>
        /// This method Identifies whether there is any MAIN screen layout present, 
        /// 
        /// if there is any, It returns the existing MAIN layout screen.
        ///
        /// else it Initializes new MAIN ButtonScreenLayout.
        /// </summary>
        /// <returns>
        /// This method returns ButtonLayoutScreen.
        /// 
        /// If there is any existing MAIN layout screen, it returns it or else newly initialized 
        /// MAIN Button layout screen will be returned.
        /// </returns>
        private ButtonLayoutScreenConfigModel GetMainLayoutScreen()
        {
            var defaultScreen = GetDefaultLayoutScreen();
            return _buttonLayoutDetailModel.LayoutData?.ScreenConfigs.LastOrDefault(screen => screen.Id == Strings.Main) ?? defaultScreen;
        }

        /// <summary>
        /// This method returns the default initialzed MAIN button screen layout.
        /// </summary>
        /// <returns>
        ///     returns ButtonLayoutScreen instance which is freshly initialized.
        /// </returns>
        private ButtonLayoutScreenConfigModel GetDefaultLayoutScreen()
        {
            return new ButtonLayoutScreenConfigModel()
            {
                Rows = 3,
                Columns = 3,
                Id = Strings.Main,
                Buttons = new(),
            };
        }


       

        /// <summary>
        /// This method is utilized in the Razor UI component.
        /// 
        /// This method checks whether current selected button layout is MAIN or not.
        /// 
        /// Based on this method, some field can be disabled or enabled such as Update button,
        /// Delete button etc.
        /// </summary>
        /// <returns></returns>
        private bool CheckAndSetFieldDisabled()
        {
            return SelectedScreenToEdit == Strings.Main || IsViewMode;
        }

        /// <summary>
        /// This method is bound with the click of Continue to screen layout button.
        /// 
        /// This method will be called from the Mobile UI view. This method will validate the fields
        /// filled in the first part of the add button layout.
        /// 
        /// Add button layout screen is divided in two parts in mobile device view. this method will
        /// ensure fields are valid before moving to the next screen of Add button layout.
        /// 
        /// Once all fields are valid, it will navigate user to the second part of the screen.
        /// </summary>
        private async Task OnClickOfContinueToScreenLayout()
        {
            await ValidateForm();

            if (IsErrorForProperName)
            {
                SetLoading(false);
                await InvokeAsync(StateHasChanged);
                return;
            }

            SetLoading(false);
            IsFirstMobileScreenCompleted = true;
            await InvokeAsync(StateHasChanged);
        }

        /// <summary>
        /// This method is bound with the mobile UI's back arrow on app bar.
        /// 
        /// As Mobile UI has two parts of add button layout screen, this click will handle the case like
        /// whether user shall move from second part to first part or shall move to button layout listing.
        /// 
        /// This method will check whether there are any unsaved changes or not.
        /// 
        /// If there are any changes, then it will still allow user to navigate from second part to first part.
        /// but from first part to back will show unsaved changes dialog. otherwise it will allow user to go at
        /// button listing screen.
        /// </summary>
        public async void OnBackClickOfMobile()
        {
            if (IsFirstMobileScreenCompleted)
            {
                IsFirstMobileScreenCompleted = false;
            }
            else
            {
                if (GetWhetherChangesSavedOrNot())
                {
                    await JSRuntime.InvokeVoidAsync("history.back");
                }
                else
                {
                    ShowCancelDialog();
                }
            }
        }

        /// <summary>
        /// This method is bound with the back arrow of app bar.
        /// 
        /// This method will check for whether there are any unsaved changes or not.
        /// 
        /// If there are any changes then, it will show the unsaved changes dialog box. else
        /// It will navigate user back to listing screen.
        /// </summary>
        public async void OnBackClickOfWeb()
        {
            if (GetWhetherChangesSavedOrNot())
            {
                await JSRuntime.InvokeVoidAsync("history.back");
            }
            else
            {
                ShowCancelDialog();
            }
        }

        /// <summary>
        /// This method will check whether there are any changes saved or not.
        /// </summary>
        /// 
        /// <returns>
        /// True: It will return true if all the changes are either saved or there is no change in the data.
        /// False: It will return false if any changes are not saved or any changes made in the screen's default data.
        /// </returns>
        public bool GetWhetherChangesSavedOrNot()
        {
            if (string.IsNullOrEmpty(_buttonLayoutDetailModel.ButtonLayoutId) && (!string.IsNullOrEmpty(_buttonLayoutDetailModel.Name) || !string.IsNullOrEmpty(_buttonLayoutDetailModel.Description)))
            {
                return false;
            }
            else if (!string.IsNullOrEmpty(_buttonLayoutDetailModel.ButtonLayoutId) && IsThereAnyChangeInOldData())
            {
                return false;
            }
            else
            {
                return true;
            }
        }

        /// <summary>
        /// This method is bound with the Update button of screen layout whether Button layout screen Id is updated.
        /// 
        /// Upon click of this button the old layout screen Id will be replaced with the new value of [ScreenId].
        /// 
        /// This method also checks for the validations required on the field of the screen ID textfield.
        /// 
        /// This method will not be called due to disabled button of Update if selected button screen layout is MAIN.
        /// </summary>
        private void OnClickOfUpdateBtn()
        {
            bool isAllFieldsValid = true;
            if (ScreenId.Trim().Equals(string.Empty))
            {
                IsErrorForProperScreenId = true;
                ScreenIdValidationMessage = string.Format(Strings.PleaseEnter, Strings.ScreenIdLabel);
                isAllFieldsValid = false;
            }

            var availableScreenIds = _buttonLayoutDetailModel.LayoutData?.ScreenNames;
            if (availableScreenIds?.Contains(ScreenId, StringComparer.InvariantCultureIgnoreCase) == true)
            {
                IsErrorForProperScreenId = true;
                ScreenIdValidationMessage = Strings.ScreenIdAlreadyExists;
                isAllFieldsValid = false;
            }
            if (!isAllFieldsValid)
            {
                return;
            }
            if (SelectedScreenToEdit != Strings.Main)
            {
                IsErrorForProperScreenId = false;
                var removedItemIndex = ScreenToEditListing.IndexOf(SelectedScreenToEdit);
                ScreenToEditListing.RemoveAt(removedItemIndex);
                ScreenToEditListing.Insert(removedItemIndex, ScreenId);
                SelectedButtonLayoutScreen.Id = ScreenId;
                SelectedScreenToEdit = ScreenId;
                _ = InvokeAsync(StateHasChanged);
            }
        }

        /// <summary>
        /// This method is bound with the Delete button in the screen layout section.
        /// 
        /// This method will throw one confirmation dialog to confirm with user that the button
        /// layout screen is about to be deleted.
        /// 
        /// This method will not be called in the case of disabled button of Delete specifically
        /// in case if Selected button layout screen is MAIN.
        /// </summary>
        private async void OnClickOfDeleteButton()
        {
            var parameters = new DialogParameters<StoreGeneralDialog>
            {
                { dialog => dialog.ContentText, Strings.DeleteScreenConfirmationTxt },
                { dialog => dialog.PositiveBtnTxt, Strings.Delete },
                { dialog => dialog.NegativeBtnTxt, Strings.Cancel},
                { dialog => dialog.Color, Color.Error },
                { dialog => dialog.IsShowNegativeButton, true},
                { dialog => dialog.DialogTitle, Strings.DeleteScreenDialogTitle},
                { dialog => dialog.VariantData, Variant.Text}
            };

            var confirmationDialog = await DialogService.ShowAsync<StoreGeneralDialog>(null, parameters, StoreGeneralDialog.GetDialogOptions());

            var result = await confirmationDialog.Result;

            if (result is { Canceled: false })
            {
                if (SelectedButtonLayoutScreen.Id != Strings.Main)
                {
                    _buttonLayoutDetailModel.LayoutData?.ScreenConfigs.Remove(SelectedButtonLayoutScreen);
                    _screenToEditListing.Remove(SelectedScreenToEdit);
                    SelectedScreenToEdit = _buttonLayoutDetailModel.LayoutData?.ScreenConfigs[0].Id ?? string.Empty;
                    SetMainButtonLayoutScreenAsDefault();
                    await InvokeAsync(StateHasChanged);
                }
            }
        }

        /// <summary>
        /// This method is bound with the Add new Screen layout button in button screen layout section.
        /// 
        /// this function will add a fresh initialized ButtonLayoutScreen instance to the listing in the 
        /// button configuration object's button screen layout listing.
        /// 
        /// This method will also ensure whether the MAIN button layout screen is there or not, if there
        /// is no MAIN screen in listing, it will add one.
        /// 
        /// If there are any unsaved changes in the button layout screen, then this method will first check 
        /// for unsaved changes and show the dialog in case if there are unsaved changes.
        /// 
        /// other wise this will add new screen.
        /// </summary>
        private void OnClickOfAddNewScreenButton()
        {
            _buttonLayoutDetailModel.LayoutData?.ScreenConfigs.Add(new ButtonLayoutScreenConfigModel
            {
                Rows = 3,
                Columns = 3,
                Buttons = [],
                Id = GetNewScreenLayoutScreenId(),
            });

            SelectedButtonLayoutScreen =
                _buttonLayoutDetailModel.LayoutData?.ScreenConfigs.LastOrDefault(screen => screen.Id != Strings.Main) ?? GetMainLayoutScreen();
            _screenToEditListing.Add(SelectedButtonLayoutScreen.Id);
            if (!_screenToEditListing.Contains(Strings.Main))
            {
                _screenToEditListing.Insert(0, Strings.Main);
            }
            InvokeAsync(StateHasChanged);
        }

        /// <summary>
        /// This method will check for any screen id existing in the listing with new screen
        /// and a number assigned to it.
        /// 
        /// If 3 screens are added [New Screen 1, New Screen 2, New Screen 3], and third screen will have 
        /// its screen Id updated from New Screen 3 to New Screen 4, then next addition of new Screen layout 
        /// will start from New Screen 4.
        /// </summary>
        /// 
        /// <returns>
        /// This function returns the New screen Id with incremented number.
        /// </returns>
        private string GetNewScreenLayoutScreenId()
        {
            string screenId = string.Empty;
            int bigestValue = 0;
            for (int i = 0; i < _screenToEditListing.Count; i++)
            {
                if (ScreenToEditListing[i].Contains(Strings.NewScreen))
                {
                    string pattern = @"\d+$";
                    Match match = Regex.Match(ScreenToEditListing[i], pattern);

                    if (match.Success)
                    {
                        int result = int.Parse(match.Value);
                        if (result > bigestValue)
                        {
                            bigestValue = result;
                        }
                    }
                }
            }
            return Strings.NewScreen + (bigestValue + 1);
        }

        /// <summary>
        /// This method is bound with the Bulk configuration button 
        /// 
        /// This button will open the full screen dialog showing the bulk configuration operation for
        /// user.
        /// 
        /// Upon successfull configurations, the content will be set in the add button layout screen.
        /// otherwise dialog dismisses and no changes will be performed.
        /// </summary>
        private async void OnClickOfBulkConfiguration()
        {
            if(!IsViewMode)
                IsBulkConfigurationEnabled = true;
        }

        /// <summary>
        /// This method will be called from result of the bulk configuration 
        /// dialog.
        /// 
        /// Below method will apply the coming bulk configured buttons to the main
        /// rendering list.
        /// 
        /// if there are no prior configured button and first time bulk configurations
        /// are performed, in that case, configured buttons will be added to the main
        /// list.
        /// 
        /// else if there are already configured buttons present then only the buttons 
        /// coming through the bulk configuration will be replaced in the main list.
        /// Resulting in update of only selected buttons.
        /// </summary>
        /// <param name="buttonConfigs">
        /// This method requies List<ButtonConfigModel> type list containing the basic
        /// configuration for the buttons.
        /// </param>
        /// <returns></returns>
        private async Task ApplyBulkConfigurationOperation(ButtonLayoutScreenConfigModel buttonConfigs)
        {
            await Task.Run(() =>
            {
                SelectedButtonLayoutScreen.Rows = buttonConfigs.Rows;
                SelectedButtonLayoutScreen.Columns = buttonConfigs.Columns;
                if (SelectedButtonLayoutScreen.Buttons.Count > 0)
                {
                    buttonConfigs.Buttons.ForEach(buttonConfig =>
                    {
                        SelectedButtonLayoutScreen.Buttons = SelectedButtonLayoutScreen.Buttons
                            .Where(item => item.Id != buttonConfig.Id)
                            .ToList();
                        SelectedButtonLayoutScreen.Buttons.Add(buttonConfig);
                    });
                }
                else
                {
                    SelectedButtonLayoutScreen.Buttons = buttonConfigs.Buttons.CloneDeep();
                }
            });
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
        /// <param name="identifier">
        /// This function access identifier in the string format, which uniquly identifies UI and model
        /// component.
        /// </param>
        /// 
        /// <returns>
        /// True : if identifier already exists in the listing.
        /// False: if identifier do not exist in the listing.
        /// </returns>
        public bool isDataThereWithIdentifier(string identifier)
        {
            foreach (var item in SelectedButtonLayoutScreen.Buttons)
            {
                if (item.Id == identifier)
                {
                    return true;
                }
            }
            return false;
        }

        /// <summary>
        /// This method is bound with the screen layout cancel button.
        /// 
        /// There are two buttons Update and Cancel in the Web UI. This method is bound to its cancel button.
        /// 
        /// This method will check for any unsaved changes in the button layout section.
        /// 
        /// If there are any changes unsaved, then it will show the unsaved changes dialog other wise this 
        /// function will reset the content to MAIN screen.
        /// </summary>
        private async void OnClickOfScreenLayoutResetButton()
        {
            // Todo: we can verify whether the ButtonLayoutScreenConfig is same as the default one
            var parameters = new DialogParameters<StoreGeneralDialog>
            {
                { dialog => dialog.DialogTitle, AppStrings.ResetScreenDialogTitle},
                { dialog => dialog.ContentText, AppStrings.ChangesNotSavedMsg },
                { dialog => dialog.PositiveBtnTxt, AppStrings.KeepEditing },
                { dialog => dialog.NegativeBtnTxt, AppStrings.ResetLayoutBtnText },
                { dialog => dialog.Color, Color.Error },
                { dialog => dialog.IsShowNegativeButton, true},
                { dialog => dialog.VariantData, Variant.Text}
            };
            
            var dialog = await DialogService.ShowAsync<StoreGeneralDialog>(null, parameters, StoreGeneralDialog.GetDialogOptions());
            var result = await dialog.Result;
            if (result != null && result.Canceled)
            {
                SelectedButtonLayoutScreen.Buttons.Clear();
                SelectedButtonLayoutScreen.Rows = 3;
                SelectedButtonLayoutScreen.Columns = 3;
                _selectedColumns = 3;
                _selectedRows = 3;
                await InvokeAsync(StateHasChanged);
            }
        }

        /// <summary>
        /// This method is bound with the Copy button layout from's Copy button.
        /// 
        /// This method will fetch the button grid layout configurations of particular button layout 
        /// and paste it in current selected button layout screen.
        /// </summary>
        private void OnClickOfCopyButton()
        {
            var buttonLayoutConfigToCopyFrom = SelectedButtonLayoutToCopyFrom;

            // Verify whether use has selected any value for Copy Button Layout From dropdown
            if (buttonLayoutConfigToCopyFrom == null) return;

            // Clear currently configured button configs
            SelectedButtonLayoutScreen.Buttons.Clear();

            // Apply updated configs from the selected dropdown value
            SelectedRows = buttonLayoutConfigToCopyFrom.LayoutConfig.Rows.ToString();
            SelectedColumns = buttonLayoutConfigToCopyFrom.LayoutConfig.Columns.ToString();
            SelectedButtonLayoutScreen.Buttons.AddRange(buttonLayoutConfigToCopyFrom.LayoutConfig.Buttons.Clone());

            // Clear Copy Button Layout From dropdown selection
            SelectedButtonLayoutToCopyFrom = null;

            // Notify UI that state has been changed
            InvokeAsync(StateHasChanged);
        }

        private void OnEditClicked()
        {
            IsViewMode = false;  
            ButtonLayoutScreenTitle = Strings.EditButtonLayout;
            StateHasChanged();
        }


        /// <summary>
        /// This method is bound with the save button in the add button layout screen.
        /// 
        /// This method will check for validations present on the screen and also will save the 
        /// data including name, description and other button layouts which got configured in the
        /// screen.
        /// 
        /// Post saving the data, user will also be navigated back to the button layout listing
        /// screen.
        /// </summary>
        private async Task OnSaveLayout()
        {
            await ValidateForm();

            if (IsErrorForProperName)
            {
                SetLoading(false);
                return;
            }

            //Adding the data to Mock for testing
            MockButtonDataProvider.AddButtonLayoutView(_buttonLayoutDetailModel);

            if (string.IsNullOrEmpty(ButtonLayoutId))
            {

                var buttonLayoutApiModel = _buttonLayoutDetailModel.ToApiModel();
                var responseWrapper =
                await TerminalData.DataApi.ButtonLayoutCreate(new ButtonLayoutRequest<ButtonLayoutConfigModel>(buttonLayoutApiModel));

                if (responseWrapper.IsSuccess)
                {
                    navigationManager.NavigateTo(Routes.ButtonLayouts.LayoutList, false, true);
                }
                else
                {
                    // Todo: Handle failure case here
                    await ShowDialog(Strings.Error, responseWrapper.Error.Message, false, Strings.Ok, "");
                }
            }
            else
            {
                RemoveUnnecessaryButtonConfigsIfExist(_buttonLayoutDetailModel);
                _buttonLayoutDetailModel.LayoutData.UpdateDate = DateTime.UtcNow;
                
                var buttonLayoutApiModel = _buttonLayoutDetailModel.ToApiModel();
                
                var responseWrapper =
                    await TerminalData.DataApi.ButtonLayoutUpdate(new ButtonLayoutRequest<ButtonLayoutConfigModel>(buttonLayoutApiModel));

                if (responseWrapper.IsSuccess)
                {
                    navigationManager.NavigateTo(Routes.ButtonLayouts.LayoutList, false, true);
                }
                else
                {
                    // Todo: Handle failure case here
                    await ShowDialog(Strings.Error, responseWrapper.Error.Message,false,Strings.Ok,"");
                }
            }
            SetLoading(false);
        }

        /// <summary>
        /// Removes unnecessary button configurations from each screen 
        /// in the provided button layout detail model.
        /// 
        /// This method iterates through each screen's button grid and
        /// ensures that only buttons matching the valid grid positions
        /// (based on the screen's row and column count) are retained 
        /// in the Buttons list. 
        /// 
        /// Any button whose Id does not match a valid grid position is 
        /// removed.
        /// 
        /// <param name="model">
        /// The <see cref="ButtonLayoutDetailModel"/> instance whose 
        /// screen configurations will be processed.
        /// 
        /// This parameter is used to access and update the Buttons 
        /// list for each screen configuration.
        /// </param>
        /// 
        /// This method is called from the <c>OnSaveLayout</c> method
        /// before updating the button layout to ensure only valid button 
        /// configurations are saved.
        /// </summary>
        private void RemoveUnnecessaryButtonConfigsIfExist(ButtonLayoutDetailModel model)
        {
            model.LayoutData?.ScreenConfigs.ForEach(item =>
            {
                var row = item.Rows;
                var col = item.Columns;

                var buttonsList = new List<ButtonConfigModel>();
                for (int i = 0; i < row; i++)
                {
                    for (int j = 0; j < col; j++)
                    {
                        var buttonWithMatchingId = item.Buttons.FirstOrDefault(button => button.Id.Equals($"{i}{j}"));
                        if (buttonWithMatchingId != null)
                        {
                            buttonsList.Add(buttonWithMatchingId);
                        }
                    }
                }
                item.Buttons.Clear();
                item.Buttons.AddRange(buttonsList);
            });
        }

        private async Task ValidateForm()
        {
            IsErrorForProperName = false;
            form?.Validate();
            _buttonLayoutDetailModel.Name = _buttonLayoutDetailModel.Name.Trim();
            _buttonLayoutDetailModel.Description = _buttonLayoutDetailModel.Description.Trim();

            if (string.IsNullOrEmpty(_buttonLayoutDetailModel.Name))
            {
                IsErrorForProperName = true;
                NameFieldValidationMessage = string.Format(Strings.PleaseEnter, Strings.Name);
                return;
            }

            SetLoading();
            // Check whether we have button layout with same name or not
            var buttonLayoutNameResponseWrapper = await TerminalData.DataApi.ButtonLayoutSearch(new ButtonLayoutSearchRequest
            { SearchBy = $"\"{_buttonLayoutDetailModel.Name}\"" });

            // Filter out the current record if user is editing the record, since server returns all the records
            var filteredButtonLayoutConfigs = buttonLayoutNameResponseWrapper.Data?
                .Where(buttonLayoutConfig => buttonLayoutConfig.ButtonLayoutId != ButtonLayoutId)
                .ToList() ?? new();

            if (filteredButtonLayoutConfigs.Any())
            {
                IsErrorForProperName = true;
                NameFieldValidationMessage = Strings.ButtonLayoutNameAlreadyExist;
            }
        }

        /// <summary>
        /// There are two buttons in add button layout screen, Save and Cancel. This method is bound with the 
        /// Cancel button.
        /// 
        /// This method will also check for the unsaved chagnes. If there are any found, then it will show the 
        /// dialog of unsaved changes. otherwise it will navigate user back to the button listing layout screen.
        /// </summary>
        private async void Cancel()
        {
            if (string.IsNullOrEmpty(_buttonLayoutDetailModel.ButtonLayoutId) && (!string.IsNullOrEmpty(_buttonLayoutDetailModel.Name) || !string.IsNullOrEmpty(_buttonLayoutDetailModel.Description)))
            {
                ShowCancelDialog();
            }
            else if (!string.IsNullOrEmpty(_buttonLayoutDetailModel.ButtonLayoutId) && IsThereAnyChangeInOldData())
            {
                ShowCancelDialog();
            }
            else
            {
                navigationManager.NavigateTo(Routes.ButtonLayouts.LayoutList, false, true);
                //await jsRunTime.InvokeVoidAsync("history.back");
            }
        }

        /// <summary>
        /// This method checks for the any changes performed in the first part of the Add button layout
        /// screen in mobile UI.
        /// </summary>
        /// 
        /// <returns>
        /// True : If there are changes performed in the existing data.
        /// False: If there are no changes performed in the data.
        /// </returns>
        private bool IsThereAnyChangeInOldData()
        {
            return !_buttonLayoutDetailModel.Equals(ButtonLayoutDetailsUnchangedModel);
        }

        /// <summary>
        /// This is general method to Show the Cancel dialog.
        /// 
        /// this will show the user that there are unsaved changes present on the screen. upon
        /// discarding the changes, it will remove all the changes. while choosing Keep Editing
        /// It will allow user to stay where user was.
        /// </summary>
        private async void ShowCancelDialog()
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
                navigationManager.NavigateTo(Routes.ButtonLayouts.LayoutList);
            }
            else
            {
                confirmationDialog.Close();
            }
        }

        /// <summary>
        /// This is also general method to show the unsaved changes.
        /// 
        /// The difference is this method is used for the button layout section. where
        /// selecting discard changes will set the default MAIN button layout selected
        /// and removing any changes made in the button layout section.
        /// 
        /// While choosing keep editing, user will stay where user was.
        /// </summary>
        private async void ShowDialogForChangesNotSaved()
        {
            var parameters = new DialogParameters<StoreGeneralDialog>
                {
                    { dialog => dialog.DialogTitle, AppStrings.ChangesNotSavedTitle},
                    { dialog => dialog.ContentText, AppStrings.ChangesNotSavedMsg },
                    { dialog => dialog.PositiveBtnTxt, AppStrings.KeepEditing },
                    { dialog => dialog.NegativeBtnTxt, AppStrings.DiscardChanges },
                    { dialog => dialog.Color, Color.Error },
                    { dialog => dialog.IsShowNegativeButton, true},
                    { dialog => dialog.VariantData, Variant.Text}
                };
            var dialog = await DialogService.ShowAsync<StoreGeneralDialog>(null, parameters, StoreGeneralDialog.GetDialogOptions());
            var result = await dialog.Result;
            if (result != null && result.Canceled)
            {
                if (SelectedButtonLayoutScreen.Id == Strings.Main)
                {
                    SelectedButtonLayoutScreen = GetDefaultLayoutScreen();
                    var mainLayout = _buttonLayoutDetailModel.LayoutData?.ScreenConfigs.FirstOrDefault(x => x.Id == Strings.Main);
                    if (mainLayout != null)
                    {
                        _buttonLayoutDetailModel.LayoutData?.ScreenConfigs.Remove(mainLayout);
                        _buttonLayoutDetailModel.LayoutData?.ScreenConfigs.Add(GetDefaultLayoutScreen());
                    }
                    await InvokeAsync(StateHasChanged);
                }
                else
                {
                    SetMainButtonLayoutScreenAsDefault();
                }
                dialog.Close();
            }
        }

        /// <summary>
        /// This method checks the entire button layout screen section.
        /// 
        /// If there are any changes made in any part of the button layout section, this method
        /// will provide result on it.
        /// 
        /// One thing to note is that, this method will not provide any changes performed in the 
        /// button configuration section i.e. Name, description and other checkbox UI.
        /// 
        /// As name suggests it will give signal whether current selected button layout screen is
        /// good to swithc or are there any unsaved changes.
        /// </summary>
        /// 
        /// <returns>
        /// True : There are no changes and details are saved, user can change the layout screen.
        /// False: There are changes present in the button layout section.
        /// </returns>
        private bool IsGoodToChangeCurrentButtonScreenLayout()
        {
            bool IsGoodToAddNewScreen = false;
            var selectedButtonLayoutScreenFromList = _buttonLayoutDetailModel.LayoutData?.ScreenConfigs.FirstOrDefault(screen => screen.Id == SelectedButtonLayoutScreen.Id);

            if (selectedButtonLayoutScreenFromList != null)
            {
                bool IsGridDetailsMatched = AreButtonGridDetailsEqual(selectedButtonLayoutScreenFromList, SelectedButtonLayoutScreen);
                bool IsBasicDetailsMatched = _buttonLayoutDetailModel.LayoutData?.ScreenConfigs.Any(screen =>
                    screen.Id == SelectedButtonLayoutScreen.Id &&
                    screen.Rows == SelectedButtonLayoutScreen.Rows &&
                    screen.Columns == SelectedButtonLayoutScreen.Columns
                ) ?? false;

                IsGoodToAddNewScreen = IsGridDetailsMatched && IsBasicDetailsMatched;
            }
            else
            {
                IsGoodToAddNewScreen = false;
            }
            return IsGoodToAddNewScreen;
        }

        /// <summary>
        /// This method is bound with the dropzone.
        /// 
        /// This method has logic to swap the position of two button grid layout. This method will
        /// only work when there is any item rendered in the button layout.
        /// </summary>
        /// <param name="dropItem"></param>
        private void ItemUpdated(MudItemDropInfo<ButtonConfigModel> dropItem)
        {
            if (IsClickEventInProgress) return;
            var item = SelectedButtonLayoutScreen.Buttons.FirstOrDefault(x => x.Id == dropItem.DropzoneIdentifier);
            if (item != null)
            {
                var index = SelectedButtonLayoutScreen.Buttons.IndexOf(item);
                SelectedButtonLayoutScreen.Buttons[index].Id = dropItem.Item?.Id;
            }
            dropItem.Item.Id = dropItem.DropzoneIdentifier;
        }

        /// <summary>
        /// This method is bound with the Item renderer where dialog of button configuration needs to be opened 
        /// with certain pre-configurated details.
        /// </summary>
        /// 
        /// <param name="btnGridDetail">
        /// This method requires btnGridDetail a ButtonConfigModel type of object based in ButtonScreenLayout instance.
        /// </param>
        public async void ShowDialogOfButtonConfigsWIthData(ButtonClickContext buttonClickContext)
        {
            if (!IsViewMode)
            {
                OpenButtonConfigDialog(buttonClickContext.Button, buttonClickContext.Button.Id);
            }
            
        }

        /// <summary>
        /// This method is bound with the Drop zone's mud icon button.
        /// 
        /// This method will open button configuration dialog with the default values instead of pre-configured button
        /// configuration values.
        /// </summary>
        /// 
        /// <param name="identifier">
        /// This method takes string identifier which uniquly identifies any particular button from grid.
        /// </param>
        public async void ShowDialogOfButtonConfigsWithOutData(string identifier)
        {
            if (!IsViewMode)
            {
                OpenButtonConfigDialog(null, identifier);
            }
        }

        /// <summary>
        /// This method will open the button configuration dialog based on the data available.
        /// </summary>
        /// 
        /// <param name="buttonConfigModel">
        /// This method accepts instance of ButtonConfigModel. this is nullable instance as if there is any pre-configured 
        /// button detail are available it will work as edit. else it will null, resulting in opening the dialog with 
        /// default values.
        /// </param>
        /// 
        /// <param name="identifier">
        /// This method accepts second param as string which uniquly identifies any particular button from grid.
        /// </param>
        public async Task OpenButtonConfigDialog(ButtonConfigModel? buttonConfigModel, string identifier)
        {
            IsClickEventInProgress = true;
            DefaultButtonConfiguration dummyDefaultConfigs = await GetDefaultConfigsForButtonType();
            var parameters = new DialogParameters<ButtonDesignerDialog>
            {
                { dialog => dialog.DefaultButtonConfiguration, dummyDefaultConfigs },
                { dialog => dialog.Identifier, identifier },
                { dialog => dialog.AvailableLocations, AvailableLocations},
                { dialog => dialog.ButtonConfig, buttonConfigModel}
            };
            var options = new DialogOptions
            {
                NoHeader = true,
                FullWidth = true,
                CloseButton = false,
                BackdropClick = false,
                CloseOnEscapeKey = false,
                MaxWidth = MaxWidth.Small,
                BackgroundClass = "my-custom-class"
            };
            var dialog = await DialogService.ShowAsync<ButtonDesignerDialog>(string.Empty, parameters, options);
            var result = await dialog.Result;
            IsClickEventInProgress = false;
            if (result is { Canceled: false })
            {
                var returnedResult = await dialog.GetReturnValueAsync<Tuple<ButtonConfigModel, int>>();
                if (returnedResult != null)
                {
                    if (buttonConfigModel != null)
                    {
                        var btnDetails = SelectedButtonLayoutScreen.Buttons.FirstOrDefault(item => item.Id == buttonConfigModel.Id);
                        if (btnDetails != null)
                        {
                            SelectedButtonLayoutScreen.Buttons.Remove(btnDetails);
                        }
                    }
                    if (returnedResult.Item1.Type == (int)ButtonTypeEnum.Item)
                    {
                            var item = CategoryItemList.Find(item => item.ItemId == returnedResult.Item1.ItemId);
                            if (item?.ImageId.IsNullOrEmpty() == false)
                            {
                            returnedResult.Item1.ImageId = item.ImageId;
                            }
                            else {
                            returnedResult.Item1.ImageId = string.Empty;                            }
                    }

                    if (returnedResult.Item2.Equals(ButtonDesignerDialog.SAVE))
                    {
                        SelectedButtonLayoutScreen.Buttons.Add(returnedResult.Item1);
                    }
                    await InvokeAsync(StateHasChanged);
                }
            }
        }

        private async Task ShowAdditionalInfoTip(string title, string text, string posBtn, string negBtn)
        {
            var parameters = new DialogParameters<StoreGeneralDialog>
            {
                { dialog => dialog.DialogTitle, title},
                { dialog => dialog.ContentText, text },
                { dialog => dialog.Color, Color.Error },
                { dialog => dialog.PositiveBtnTxt, posBtn},
                { dialog => dialog.NegativeBtnTxt, negBtn },
                { dialog => dialog.VariantData, Variant.Text},
                { dialog => dialog.IsShowNegativeButton, false},
            };

            var dialog = await DialogService.ShowAsync<StoreGeneralDialog>(null, parameters, StoreGeneralDialog.GetDialogOptions());

            var result = await dialog.Result;

            if (result != null)
            {
                dialog.Close();
            }
        }

        private string getItemIdentifier(int row, int col)
        {
            return row.ToString() + "_" + col.ToString();
        }

        /// <summary>
        /// Below method gets the default configuration of the button configuration dialog.
        /// 
        /// This details will come from the API. This method is being kept to fill out the 
        /// configuration dialog with default values.
        /// 
        /// This method contains categories, button colors, text colors 
        /// 
        /// IMPORTANT: Please migrate the button colors and text colors to the api or take 
        /// back up of same before removing this method.
        /// </summary>
        /// 
        /// <returns>
        /// Returns the default button configuration details.
        /// </returns>
        private async Task<DefaultButtonConfiguration> GetDefaultConfigsForButtonType()
        {
            if (AvailableColors.IsEmpty())
            {
                var serverColors = await TerminalData.DataApi.ColorGet();
                AvailableColors.AddRange(serverColors?.Data ?? []);
            }

            var itemCategoriesList = new List<ItemCategory>();
            foreach (var item in CategoryList)
            {
                itemCategoriesList.Add(new ItemCategory()
                {
                    Id = item.CategoryId,
                    Title = item.Name,
                    Contents = new List<Content>(5)
                    {
                        new Content()
                        {
                            Id = 123,
                            Label = item.Name,
                            Price = 5.2
                        }
                    }
                });
            }

            var config = new DefaultButtonConfiguration()
            {
                Colors = AvailableColors,
                ButtonConfigDefaultValues = new List<ButtonConfigDefaultValue>()
                {
                    new()
                    {
                        ButtonType = 0,
                        ButtonTypeName = "Item",
                        NavigationTarget = new(),
                        ItemCategories = itemCategoriesList,
                        CatetoryItems = CategoryItemList,

                    },
                    new()
                    {
                        ButtonType = 1,
                        ButtonTypeName = "Navigation",
                        NavigationTarget = _buttonLayoutDetailModel.LayoutData?.ScreenConfigs
                            .Where(config => config.Id != SelectedScreenToEdit).ToList() ?? new(),
                        ItemCategories = new(),
                    },
                },
            };
            return config;
        }

        /// <summary>
        /// This method will check whether there any mismatch or changes in the button grid details
        /// under Button screen layout.
        /// </summary>
        /// 
        /// <param name="screenInListing">
        /// This param will have button layout screen which is in main listing.
        /// </param>
        /// 
        /// <param name="selectedScreen">
        /// This param will have the current selected button layout screen.
        /// </param>
        /// 
        /// <returns>
        /// True : If there are no changes in the button grid.
        /// False: If there are any changes in the button grid.
        /// </returns>
        public static bool AreButtonGridDetailsEqual(ButtonLayoutScreenConfigModel screenInListing, ButtonLayoutScreenConfigModel selectedScreen)
        {
            if (screenInListing.Buttons.Count != selectedScreen.Buttons.Count)
                return false;
            for (int i = 0; i < screenInListing.Buttons.Count; i++)
            {
                var screenInListingDetail = screenInListing.Buttons[i];
                var selectedScreenDetail = selectedScreen.Buttons[i];
                if (screenInListingDetail.Type != selectedScreenDetail.Type ||
                    screenInListingDetail.ItemCategory != selectedScreenDetail.ItemCategory ||
                    screenInListingDetail.Item != selectedScreenDetail.Item ||
                    screenInListingDetail.ButtonColor != selectedScreenDetail.ButtonColor ||
                    screenInListingDetail.TextColor != selectedScreenDetail.TextColor ||
                    screenInListingDetail.NavigationTarget != selectedScreenDetail.NavigationTarget ||
                    screenInListingDetail.RowPosition != selectedScreenDetail.RowPosition ||
                    screenInListingDetail.NavigationName != selectedScreenDetail.NavigationName ||
                    screenInListingDetail.ColumnPosition != selectedScreenDetail.ColumnPosition)
                {
                    return false;
                }
            }
            return true;
        }
    }
}
