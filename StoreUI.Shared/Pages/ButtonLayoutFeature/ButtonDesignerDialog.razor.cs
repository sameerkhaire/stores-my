using Common.Utility.Models;
using Common.Utility.Models.GeneralModels;
using Microsoft.AspNetCore.Components;
using MudBlazor;
using StoreInterface.Models.Color;
using StoresUI.Shared.Resources;
using StoresUI.Shared.Utils;
using StoreUI.Pages.Pages.CommonComponents;
using System.Text.RegularExpressions;
using Nextended.Core.Extensions;
using StoreInterface.Models.Item;
using System.Globalization;
using StoreInterface.Models.Location;
using NPOI.HSSF.Record;

namespace StoreUI.Pages.Pages.ButtonLayoutFeature
{
    public partial class ButtonDesignerDialog
    {
        [Inject] private IDialogService DialogService { get; set; }
        [Parameter]
        public DefaultButtonConfiguration DefaultButtonConfiguration { get; set; }

        [Parameter]
        public ButtonConfigModel? ButtonConfig { get; set; }

        [Parameter]
        public List<LocationModel> AvailableLocations { get; set; } = [];

        [Parameter]
        public string? Identifier { get; set; }

        [Parameter]
        public int RowPosition { get; set; }

        [Parameter]
        public int ColumnPosition { get; set; }

        [CascadingParameter]
        private MudDialogInstance MudDialog { get; set; }

        private bool IsErrorToSelectCategory = false;
        private bool IsErrorToSelectItem = false;
        private bool IsErrorToSelectNavigationName = false;
        private bool IsErrorToSelectActionName = false;
        private bool IsChangesTookPlaceFromDefault = false;
        private bool IsNaviagationTargetNotSelected = false;
        private List<string> mCategoryList = new();
        private List<ItemInfoModel> mCategoryItemList = new List<ItemInfoModel> ();

        private List<string> mButtonTypeList = new();
        private List<string> mButtonColorsList = new();
        private List<string> mTextColorsList = new();
        private List<string> mNavigationTargetList = new();
        private List<LocationModel> SelectedLocations = [];
        private string LocationPlaceholder =>
    SelectedLocations.IsNullOrEmpty() ? Strings.AllLocations : Strings.SelectLocations;
        private MudTextField<string> NavigationNameTextField;
        private string NavigationName { get; set; } = string.Empty;
        private string ActionName { get; set; } = string.Empty;
        private string _selectedButtonType = "";
        public string SelectedButtonType
        {
            get
            {
                if (!_selectedButtonType.Equals(""))
                {
                    SelectedButtonTypeId = mButtonTypeList.IndexOf(_selectedButtonType);
                }
                return _selectedButtonType;
            }
            set
            {
                _selectedButtonType = value;
                IsChangesTookPlaceFromDefault = true;
            }
        }

        private int _selectedButtonTypeId = 0;
        public int SelectedButtonTypeId
        {
            get
            {
                return _selectedButtonTypeId;
            }
            set
            {
                _selectedButtonTypeId = value;
            }
        }

        private string _selectedCategory = "";
        private string SelectedCategory
        {
            get => _selectedCategory;
            set
            {
                IsChangesTookPlaceFromDefault = true;
                _selectedCategory = value;
            }
        }

        private IEnumerable<string> _selectedCategoryOptions = new HashSet<string>();
        private IEnumerable<string> SelectedCategoryOptions
        {
            get => _selectedCategoryOptions;
            set
            {
                // SelectedItem = "";
                if (!CategoryItemList.Contains(SelectedItem))
                {
                    SelectedItem = "";
                }
                _selectedCategoryOptions = value;
            }
        }

        /// <summary>
        /// This param is bound with the validation of the field and will be updated
        /// based on required validations for the category
        /// </summary>
        private bool IsErrorToSelectShowOnButton = false;

        /// <summary>
        /// This field is used to feed the data in dropdown box of category items.
        /// </summary>
        private List<string> _categoryItemList = new();
        private List<string> CategoryItemList
        {
            get
            {
                _categoryItemList.Clear();
                InitiateFillingItemsInList();
                return _categoryItemList;
            }
            set { }
        }

        /// <summary>
        /// This param contains the selected show on button configs from the field.
        /// </summary>
        private string _selectedShowOnButtons = string.Empty;
        private string SelectedShowOnButtons
        {
            get => _selectedShowOnButtons;
            set
            {
                _selectedShowOnButtons = value;
            }
        }

        /// <summary>
        /// This param contains the multi selected show on button options from multi selection view.
        /// 
        /// This param is process based on unselection or selection of fields from the dropdown.
        /// It is bound in UI with field of Show on button.
        /// </summary>
        private IEnumerable<string> _selectedShowOnButtonOptions = new HashSet<string>();
        private IEnumerable<string> SelectedShowOnButtonOptions
        {
            get => _selectedShowOnButtonOptions;
            set
            {
                _selectedShowOnButtonOptions = value;
            }
        }

        /// <summary>
        /// This field is bound to Selected Item dropdown UI.
        /// </summary>
        private string _selectedItem = "";
        public string SelectedItem
        {
            get
            {
                return _selectedItem;
            }
            set
            {
                IsChangesTookPlaceFromDefault = true;
                _selectedItem = value;
            }
        }

        /// <summary>
        /// This param contains the list of Show on button values.
        /// 
        /// It is bound with the multi selection field to show the list of items
        /// when dropdown is shown.
        /// </summary>
        private List<ShowOnButtonModel> ShowOnButtonList = new List<ShowOnButtonModel>();

        /// <summary>
        /// This param is bound to the UI of Button Color field.
        /// This param will not only show the name of the color but also show the hint to user in square box.
        /// </summary>
        private ColorModel _selectedButtonColor = new ColorModel() { Name = "008080", Value = "Teal" };
        public ColorModel SelectedButtonColor
        {
            get
            {
                return _selectedButtonColor;
            }
            set
            {
                IsChangesTookPlaceFromDefault = true;
                _selectedButtonColor = value;
            }
        }

        /// <summary>
        /// This param is bound to the UI of Text Color field.
        /// This param will not only show the name of the color but also show the hint to user in square box.
        /// </summary>
        private ColorModel _selectedTextColor = new ColorModel() { Name = "000000", Value = "Black" };
        public ColorModel SelectedTextColor
        {
            get
            {
                return _selectedTextColor;
            }
            set
            {
                IsChangesTookPlaceFromDefault = true;
                _selectedTextColor = value;
            }
        }

        /// <summary>
        /// This property is responsible for Setting the Navigation Target in the dialog Dropdown field.
        /// </summary>
        private string _selectedNavigationTarget = "";
        public string SelectedNavigationTarget
        {
            get
            {
                if (_selectedNavigationTarget.Equals(string.Empty))
                {
                    _selectedNavigationTarget = mNavigationTargetList.FirstOrDefault() ?? string.Empty;
                }
                return _selectedNavigationTarget;
            }
            set
            {
                IsChangesTookPlaceFromDefault = true;
                _selectedNavigationTarget = value;
            }
        }

        /// <summary>
        /// deletedButtonvisibility field use for set visibility hidden and vissible for show and hide delete button.
        /// deletedButtonvisibility field use with colored-green-back-button-style class on razor page.
        /// </summary>
        private bool IsDeletedButtonVisible = false;
        public static int SAVE=1;
        public static int DELETE=2;

        /// <summary>
        /// This is called when the screen is initialized.
        /// </summary>
        protected override void OnInitialized()
        {
            base.OnInitialized();
            FillDefaultDataInFields();
            SetShowOnButtonData();
            

            if (ButtonConfig != null)
            {
                IsDeletedButtonVisible = true;
                FillPassedDataInFields();
            }
            else
            {
                SelectedButtonType = mButtonTypeList[0];
                SelectedTextColor = DefaultButtonConfiguration.DefaultTextColor;
                SelectedButtonColor = DefaultButtonConfiguration.DefaultButtonColor;
                SelectedNavigationTarget = mNavigationTargetList.IsEmpty() ? string.Empty : mNavigationTargetList[0];
                IsDeletedButtonVisible = false;
            }
            IsChangesTookPlaceFromDefault = false;
        }

        /// <summary>
        /// This method sets the data in the ShowOnButtonList as this list is being used
        /// in the UI for showing the list of options under Show on button field.
        /// 
        /// List contains models where each model has two fields id and title.
        /// </summary>
        private void SetShowOnButtonData()
        {
            ShowOnButtonList.Clear();
            ShowOnButtonList =
            [
                new ShowOnButtonModel
                {
                    Id = (int)ShowOnButtonEnum.ItemName,
                    Title = Strings.ShowItemNameButton
                },
                new ShowOnButtonModel
                {
                    Id = (int)ShowOnButtonEnum.Image,
                    Title = Strings.ShowImageButton
                },
                new ShowOnButtonModel
                {
                    Id = (int)ShowOnButtonEnum.Price,
                    Title = Strings.ShowPriceButton
                },
                new ShowOnButtonModel
                {
                    Id = (int)ShowOnButtonEnum.AdditionalInfo,
                    Title = Strings.ShowAdditionalInfoButton
                },
                new ShowOnButtonModel
                {
                    Id = (int)ShowOnButtonEnum.AddButton,
                    Title = Strings.ShowAddButton
                },
            ];
            _selectedShowOnButtonOptions = ObtainPreSelectedShowOnButtonData();
            if(_selectedShowOnButtonOptions.Count() == 0)
            {
                _selectedShowOnButtonOptions = [
                    ShowOnButtonList.First(item => item.Id == (int)ShowOnButtonEnum.ItemName)?.Title ?? string.Empty,
                    ShowOnButtonList.First(item => item.Id == (int)ShowOnButtonEnum.Image)?.Title ?? string.Empty,
                    ShowOnButtonList.First(item => item.Id == (int)ShowOnButtonEnum.Price)?.Title ?? string.Empty,
                ];
            }
        }

        /// <summary>
        /// This method shows the information related to the show on button function.
        /// 
        /// For the description and detail to show the user for Show on button, this 
        /// dialog is used.
        /// 
        /// This will be called from the info icon present in the field Show on Button.
        /// </summary>
        /// <param name="title">
        /// Title of the dialog
        /// </param>
        /// <param name="text">
        /// Dialog information text
        /// </param>
        /// <param name="posBtn">
        /// Positive button text
        /// </param>
        /// <param name="negBtn">
        /// Negative button text.
        /// </param>
        /// <returns></returns>
        private async Task ShowAdditionalInfoTip(string title, string text, string posBtn, string negBtn)
        {
            var parameters = new DialogParameters<StoreGeneralDialog>
            {
                { dialog => dialog.DialogTitle, title},
                { dialog => dialog.ContentText, text },
                { dialog => dialog.PositiveBtnTxt, posBtn},
                { dialog => dialog.NegativeBtnTxt, negBtn },
                { dialog => dialog.Color, Color.Error },
                { dialog => dialog.IsShowNegativeButton, false},
                { dialog => dialog.VariantData, Variant.Text}
            };
            var dialog = await DialogService.ShowAsync<StoreGeneralDialog>(null, parameters, StoreGeneralDialog.GetDialogOptions());
            var result = await dialog.Result;
            if (result != null)
            {
                dialog.Close();
            }
        }

        /// <summary>
        /// Updates the selected locations and validates the selected item based on the updated locations.
        /// This method ensures that the selected item remains valid after the location selection changes.
        /// This method is called whenever the selected locations are changed in the UI.
        /// The method does not return any value.
        /// </summary>
        /// 
        /// <param name="list">The list of newly selected locations.</param>
        private void OnChangeOfSelectedValues(List<LocationModel> list)
        {
            SelectedLocations = list;
            if (!CategoryItemList.Any(item => item.Equals(SelectedItem)))
            {
                SelectedItem = string.Empty;
            }
            InvokeAsync(StateHasChanged);
        }

        /// <summary>
        /// This method fetches the already selected fields of Show on button data.
        /// 
        /// Based on the already existing selections of the fields, the options will
        /// be initiated, making it seen like already checked item.
        /// 
        /// This method is especially for the edit flow.
        /// </summary>
        /// <returns></returns>
        private List<string> ObtainPreSelectedShowOnButtonData()
        {
            List<string> selectedShowOnButtonData = new List<string>();
            ShowOnButtonList.ForEach(item =>
            {
                switch (item.Id)
                {
                    case (int)ShowOnButtonEnum.ItemName:
                        if (ButtonConfig?.ShowItemNameOnButton == true)
                        {
                            selectedShowOnButtonData.Add(item.Title);
                        }
                        break;
                    case (int)ShowOnButtonEnum.Image:
                        if (ButtonConfig?.ShowImageOnButton == true)
                        {
                            selectedShowOnButtonData.Add(item.Title);
                        }
                        break;
                    case (int)ShowOnButtonEnum.Price:
                        if (ButtonConfig?.ShowPriceOnButton == true)
                        {
                            selectedShowOnButtonData.Add(item.Title);
                        }
                        break;
                    case (int)ShowOnButtonEnum.AdditionalInfo:
                        if (ButtonConfig?.ShowAdditionalInfoOnButton == true)
                        {
                            selectedShowOnButtonData.Add(item.Title);
                        }
                        break;
                    case (int)ShowOnButtonEnum.AddButton:
                        if (ButtonConfig?.ShowAddButtonTextOnButton == true)
                        {
                            selectedShowOnButtonData.Add(item.Title);
                        }
                        break;
                }
            });
            return selectedShowOnButtonData;
        }

        /// <summary>
        /// Populates the `_categoryItemList` with items based on the selected categories and locations.
        /// This method ensures that only items matching the selected categories and locations are added to the list.
        /// </summary>
        /// <remarks>
        /// This method is called during the initialization of the dialog or when the selected categories or locations are updated.
        /// </remarks>
        private void InitiateFillingItemsInList()
        {
            var SelectedCategoryList = SelectedCategoryOptions.ToList();
            if (SelectedCategoryList != null && SelectedCategoryList.Count > 0)
            {
                foreach (var categoryItems in mCategoryItemList)
                {
                    if (SelectedCategoryList.Contains(categoryItems.CategoryName))
                    {
                        if (SelectedLocations.IsNullOrEmpty() || categoryItems.Locations.IsNullOrEmpty())
                        {
                            _categoryItemList.Add(categoryItems.Name);
                        }
                        else
                        {
                            foreach (var location in SelectedLocations)
                            {
                                if ((categoryItems.Locations ?? []).Any(loc => loc.LocationId.Equals(location.LocationId)))
                                {
                                    _categoryItemList.Add(categoryItems.Name);
                                    break;
                                }
                                else
                                {
                                    bool isLocationMatched = DoesLocationMatches(categoryItems, location);
                                    if (isLocationMatched)
                                    {
                                        _categoryItemList.Add(categoryItems.Name);
                                        break;
                                    }
                                }
                            }
                        }
                    }
                }
            }
        }

        /// <summary>
        /// Checks if a given location matches any of the locations associated with the provided item.
        /// This method is used to recursively verify if the item's locations match the given location or its child locations.
        /// </summary>
        /// <param name="item">The item whose locations are to be checked.</param>
        /// <param name="location">The location to compare against the item's locations.</param>
        /// <returns>
        /// Returns true if the item's locations match the given location or any of its child locations; otherwise, false.
        /// </returns>
        private bool DoesLocationMatches(ItemInfoModel item, LocationModel location)
        {
            var result = false;
            if (location.Children.IsNullOrEmpty())
            {
                return false;
            }

            foreach(var loc in location.Children ?? [])
            {
                if ((item.Locations ?? []).Any(l => l.LocationId.Equals(loc.LocationId)))
                {
                    return true;
                }
                else
                {
                    result = DoesLocationMatches(item, loc);
                    if (result == true)
                    {
                        return result;
                    }
                }
            }
            return result;
        }

        /// <summary>
        /// Below code will Add the focus on the textfield of Navigation Name.
        /// </summary>
        private async void FocusNavigationName()
        {
            if(NavigationNameTextField != null)
            {
                await NavigationNameTextField.FocusAsync();
            }
        }

        /// <summary>
        /// Below function will fill the default data for the dialog Which is essential to 
        /// provide options to user such as button color, text color, item categories etc.
        /// </summary>
        private void FillDefaultDataInFields()
        {
            //Fill out Button type field in param...
            mButtonTypeList.Clear();
            DefaultButtonConfiguration.ButtonConfigDefaultValues.ForEach(item => mButtonTypeList.Add(item.ButtonTypeName));

            //Fill out the Item Category list in param...
            ButtonConfigDefaultValue? buttonConfigDefaultItemsValue = DefaultButtonConfiguration.ButtonConfigDefaultValues.Where(item => item.ButtonType == 0).FirstOrDefault();
            ButtonConfigDefaultValue? buttonConfigDefaultNavigationValue = DefaultButtonConfiguration.ButtonConfigDefaultValues.Where(item => item.ButtonType == 1).FirstOrDefault();
            if (buttonConfigDefaultItemsValue != null)
            {
                mCategoryList.Clear();
                buttonConfigDefaultItemsValue?.ItemCategories.ForEach(item => mCategoryList.Add(item.Title));

                //Fill out Category Items list in param...
                mCategoryItemList.Clear();
                buttonConfigDefaultItemsValue?.CatetoryItems.ForEach(item => mCategoryItemList.Add(item));

                //Fill out Navigation Target in to the params...
                mNavigationTargetList.Clear();
                buttonConfigDefaultNavigationValue?.NavigationTarget.ForEach(item => mNavigationTargetList.Add(item.Id));

                var colorNames = DefaultButtonConfiguration.Colors.Select(item => item.Name);

                //Fill out Colors from each button and text...
                mButtonColorsList.Clear();
                mButtonColorsList.AddRange(colorNames);

                mTextColorsList.Clear();
                mTextColorsList.AddRange(colorNames);
            }
        }

        /// <summary>
        /// This method is will be called only when the data has been passed in the dialog.
        /// This Data is not the default model data which contains basic setup of the dialog. 
        /// Instead this Data is when user has already configured the button and trying to edit the preconfigured button.
        /// </summary>
        private void FillPassedDataInFields()
        {
            ButtonConfigDefaultValue? buttonConfigDefaultItemsValue = DefaultButtonConfiguration.ButtonConfigDefaultValues.Where(item => item.ButtonType == 0).FirstOrDefault();

            SelectedButtonType = DefaultButtonConfiguration.ButtonConfigDefaultValues.FirstOrDefault(value => value.ButtonType == ButtonConfig?.Type)?.ButtonTypeName ?? string.Empty;
            if (ButtonConfig?.ItemCategoryId?.IsNullOrEmpty() == true){
                SelectedCategory = ButtonConfig?.ItemCategory ?? string.Empty;
                SelectedCategoryOptions = GetMultiSelectionItemCategoryList(ButtonConfig?.ItemCategory ?? string.Empty);
            } else if(buttonConfigDefaultItemsValue != null) 
            {
                var selectedCategoryNames = new List<string>();
                GetMultiSelectionItemCategoryList(ButtonConfig?.ItemCategoryId ?? string.Empty).ToList().ForEach(item =>
                {
                    var categoryname = buttonConfigDefaultItemsValue?.ItemCategories.Find(match: (category) => category.Id == item)?.Title ?? string.Empty;
                    if (!categoryname.IsNullOrEmpty())
                    {
                        selectedCategoryNames.Add(categoryname);
                    }
                });
                SelectedCategory = GetMultiSelectionString(selectedCategoryNames);
                SelectedCategoryOptions = selectedCategoryNames.ToArray();

            }
            if(ButtonConfig?.ItemId?.IsNullOrEmpty() == true)
            {
                SelectedItem = mCategoryItemList.Find(match: (item) => item.Name == ButtonConfig?.Item)?.Name ?? string.Empty;
            }
            else
            {
                SelectedItem = mCategoryItemList.Find(match: (item) => item.ItemId == ButtonConfig?.ItemId)?.Name ?? string.Empty;
            }
            SelectedNavigationTarget = ButtonConfig?.NavigationTarget ?? string.Empty;
            NavigationName = ButtonConfig?.NavigationName ?? string.Empty;
            SelectedButtonColor = DefaultButtonConfiguration.Colors?.FirstOrDefault
            (
                value => value.Name == ButtonConfig?.ButtonColor.Name
            ) ?? new ColorModel() { Name = string.Empty, Value = string.Empty };
            SelectedTextColor = DefaultButtonConfiguration.Colors?.FirstOrDefault
            (
                value => value.Name == ButtonConfig?.TextColor.Name
            ) ?? new ColorModel() { Name = string.Empty, Value = string.Empty };
            SelectedLocations = ButtonConfig?.Locations ?? [];
        }

        /// <summary>
        /// Below function is responsible for fetching the list of strings and concating them with ", ".
        /// The string data contains list of item category.
        /// </summary>
        /// <param name="selectedValues"></param>
        /// <returns></returns>
        private string GetMultiSelectionString(List<string> selectedValues)
        {
            return $"{string.Join(", ", selectedValues.Select(x => x))}";
        }

        /// <summary>
        /// Below method takes the string which was converted by MultiSelection Item category and returns the list.
        /// For Example if string is passed as "item 1, item 2" it will transform string and provide as 
        /// [ "item 1", "item 2" ] as IEnumerable<string>
        /// This is useful in case of Edit flow as there will not be any need in fresh button configuration with default values.
        /// </summary>
        /// <param name="selectedValues"></param>
        /// <returns></returns>
        private IEnumerable<string> GetMultiSelectionItemCategoryList(string selectedValues)
        {
            return selectedValues
                .Split(new[] { ',' }, StringSplitOptions.RemoveEmptyEntries)
                .Select(x => $"{x.Trim()}");
        }

        /// <summary>
        /// Below function will be fired upon click of the Save button.
        /// It will check for the any mandatory field missing to fill.
        /// </summary>
        private void OnClickOfSaveButton(int actionStatus)
        {
            if (actionStatus.Equals(SAVE))
            {
                if (IsAnyMandatoryFieldsMissingToFill())
                {
                    return;
                }
            }
            ObtainTheSelectedData(actionStatus); 
        }

        /// <summary>
        /// Below function will be called after save button is clicked.
        /// This function will collect all the data which is filled in the dialog and send it back to the calling screen.
        /// Data which is being received at the parent screen who is calling this dialog needs to handle the data coming back from this function.
        /// </summary>
        private void ObtainTheSelectedData(int actionStatus)
        {
            ButtonConfigModel buttonGridDetail = new ButtonConfigModel();
            buttonGridDetail.Id = Identifier ?? string.Empty;
            
            buttonGridDetail.ShowItemNameOnButton = SelectedShowOnButtonOptions.Any(item => item == ShowOnButtonList.FirstOrDefault(onButton => onButton.Id == (int)ShowOnButtonEnum.ItemName)?.Title);
            buttonGridDetail.ShowPriceOnButton = SelectedShowOnButtonOptions.Any(item => item == ShowOnButtonList.FirstOrDefault(onButton => onButton.Id == (int)ShowOnButtonEnum.Price)?.Title);
            buttonGridDetail.ShowImageOnButton = SelectedShowOnButtonOptions.Any(item => item == ShowOnButtonList.FirstOrDefault(onButton => onButton.Id == (int)ShowOnButtonEnum.Image)?.Title);
            buttonGridDetail.ShowAdditionalInfoOnButton = SelectedShowOnButtonOptions.Any(item => item == ShowOnButtonList.FirstOrDefault(onButton => onButton.Id == (int)ShowOnButtonEnum.AdditionalInfo)?.Title);
            buttonGridDetail.ShowAddButtonTextOnButton = SelectedShowOnButtonOptions.Any(item => item == ShowOnButtonList.FirstOrDefault(onButton => onButton.Id == (int)ShowOnButtonEnum.AddButton)?.Title);

            var buttonTypeData = DefaultButtonConfiguration.ButtonConfigDefaultValues.FirstOrDefault(x => x.ButtonTypeName == SelectedButtonType);
            if (buttonTypeData != null)
            {
                buttonGridDetail.Type = buttonTypeData.ButtonType;
                buttonGridDetail.RowPosition = RowPosition;
                buttonGridDetail.ColumnPosition = ColumnPosition;
                var buttonColor = DefaultButtonConfiguration.Colors.FirstOrDefault(item => item.Name == SelectedButtonColor.Name);
                if (buttonColor != null)
                {
                    buttonColor.Name = buttonColor.Name.Trim();
                    buttonColor.Value = buttonColor.Value.Trim();
                    buttonGridDetail.ButtonColor = buttonColor;
                }
                var textColor = DefaultButtonConfiguration.Colors.FirstOrDefault(item => item.Name == SelectedTextColor.Name);
                if (textColor != null)
                {
                   textColor.Name = textColor.Name.Trim();
                   textColor.Value = textColor.Value.Trim();
                   buttonGridDetail.TextColor = textColor;
                }
                switch (buttonTypeData.ButtonType)
                {
                    case (int)ButtonTypeEnum.Item:
                        buttonGridDetail.ItemCategory = SelectedCategory;
                        buttonGridDetail.Item = SelectedItem;
                        buttonGridDetail.ItemId = mCategoryItemList.Find(match: (item) => item.Name == SelectedItem)?.ItemId ?? string.Empty;
                        buttonGridDetail.ImageId = mCategoryItemList.Find(match: (item) => item.ItemId == buttonGridDetail.ItemId)?.ImageId ?? string.Empty;
                        buttonGridDetail.Locations = SelectedLocations;
                        var minPrice = mCategoryItemList.Find(match: (item) => item.ItemId == buttonGridDetail.ItemId)?.PriceMin;
                        var maxPrice = mCategoryItemList.Find(match: (item) => item.ItemId == buttonGridDetail.ItemId)?.PriceMax;
                        buttonGridDetail.ItemPrice = maxPrice.HasValue && minPrice != maxPrice
                                                    ? $"{minPrice?.ToString("C", CultureInfo.GetCultureInfo("en-US"))} - {maxPrice.Value.ToString("C", CultureInfo.GetCultureInfo("en-US"))}"
                                                    : minPrice?.ToString("C", CultureInfo.GetCultureInfo("en-US"));
                        var selectedCategoryIds = new List<string>();
                        GetMultiSelectionItemCategoryList(SelectedCategory).ToList().ForEach(item =>
                        {
                            var categoryId = DefaultButtonConfiguration.ButtonConfigDefaultValues.Where(category => category.ButtonType == 0).FirstOrDefault()?.ItemCategories.Find(match: (category) => category.Title == item)?.Id ?? string.Empty;
                            if (!categoryId.IsNullOrEmpty())
                            {
                                selectedCategoryIds.Add(categoryId);
                            }
                        });
                      buttonGridDetail.ItemCategoryId = mCategoryItemList.Find(match: (item) => item.ItemId == buttonGridDetail.ItemId).CategoryId ?? String.Empty;
                        
                        buttonGridDetail.NavigationName = "";
                        buttonGridDetail.NavigationTarget = "";
                        break;
                    case (int)ButtonTypeEnum.Navigation:
                        buttonGridDetail.NavigationTarget = SelectedNavigationTarget;
                        buttonGridDetail.NavigationName = NavigationName;
                        break;
                }
                MudDialog.Close(new Tuple<ButtonConfigModel, int>(buttonGridDetail, actionStatus));
            }

        }

        /// <summary>
        /// This method use for delete button layout details popup.
        /// Passing actionStatus parameter (2) from button.
        /// </summary>
        /// <param name="actionStatus"></param>
        private async void OnClickOfDialogButton(int actionStatus)
        {
            var parameters = new DialogParameters<StoreGeneralDialog>
            {
                { dialog => dialog.ContentText, @Strings.DeleteButtonLayoutMessage },
                { dialog => dialog.PositiveBtnTxt, AppStrings.Reset },
                { dialog => dialog.NegativeBtnTxt, AppStrings.Cancel},
                { dialog => dialog.Color, Color.Error },
                { dialog => dialog.IsShowNegativeButton, true},
                { dialog => dialog.DialogTitle, @Strings.DeleteButtonLayoutTitle},
                { dialog => dialog.VariantData, Variant.Text}
            };

            var confirmationDialog = await DialogService.ShowAsync<StoreGeneralDialog>(null, parameters, StoreGeneralDialog.GetDialogOptions());

            var result = await confirmationDialog.Result;

            if (result != null && !result.Canceled)
            {
                OnClickOfSaveButton(actionStatus);
            }
        }

        /// <summary>
        /// This function will be fired upon click of the cancel button.
        /// This will also verify whether any changes are made or not to the dialog.
        /// </summary>
        private async void OnClickOfCancelButton()
        {
            if (IsChangesTookPlaceFromDefault)
            {
                await ShowCancelBtnDialog();
            }
            else
            {
                MudDialog.Cancel();
            }
        }

        /// <summary>
        /// Below method will be fired with Save button to check whether any field is missing to be filled or not.
        /// This function is part of the validations.
        /// </summary>
        /// <returns></returns>
        private bool IsAnyMandatoryFieldsMissingToFill()
        {
            switch (SelectedButtonTypeId)
            {
                case 0:
                    IsErrorToSelectCategory = SelectedCategoryOptions.ToList().Count == 0;
                    IsErrorToSelectItem = SelectedItem.Equals(string.Empty);
                    IsErrorToSelectShowOnButton = !AreSelectedOptionsValidForShowOnButton();
                    return IsErrorToSelectCategory || IsErrorToSelectItem || IsErrorToSelectShowOnButton;
                case 1:
                    IsNaviagationTargetNotSelected = string.IsNullOrEmpty(_selectedNavigationTarget);
                    IsErrorToSelectNavigationName = NavigationName.Equals(string.Empty) || !MatchTheTextFieldWithRegex(NavigationName);
                    return IsNaviagationTargetNotSelected || IsErrorToSelectNavigationName;
                case 2:
                    IsErrorToSelectActionName = ActionName.Equals(string.Empty) || !MatchTheTextFieldWithRegex(ActionName);
                    return IsErrorToSelectActionName;
                default: return true;
            }
        }

        /// <summary>
        /// This method checks for the validation of Show on button field.
        /// 
        /// If Any of the option : Item name , price , image is not selected
        /// the validation message will be shown to the field.
        /// </summary>
        /// <returns></returns>
        private bool AreSelectedOptionsValidForShowOnButton() 
        {
            var IsItemNameSelected = SelectedShowOnButtonOptions.Any(item => item == ShowOnButtonList.FirstOrDefault(onButton => onButton.Id == (int)ShowOnButtonEnum.ItemName)?.Title);
            var IsPriceSelected = SelectedShowOnButtonOptions.Any(item => item == ShowOnButtonList.FirstOrDefault(onButton => onButton.Id == (int)ShowOnButtonEnum.Price)?.Title);
            var IsImageSelected = SelectedShowOnButtonOptions.Any(item => item == ShowOnButtonList.FirstOrDefault(onButton => onButton.Id == (int)ShowOnButtonEnum.Image)?.Title);

            return IsItemNameSelected || IsPriceSelected || IsImageSelected;
        }

        /// <summary>
        /// Below function will verify the text with regex that whether specified characters are allowed or not.
        /// </summary>
        /// <param name="data"></param>
        /// <returns></returns>
        private bool MatchTheTextFieldWithRegex(string data)
        {
            var value = Regex.IsMatch(data, AppStrings.AllowedSpecialCharacterPattern);
            return value;
        }

        /// <summary>
        /// Below function will set the Error text for the validation of the fields.
        /// This texts will only be visible to user on UI if entered data is failed to be validated.
        /// This function is part of the validation.
        /// </summary>
        /// <returns></returns>
        private string GetValidationMsgForTextField()
        {
            switch (SelectedButtonTypeId)
            {
                case 1:
                    if (NavigationName.Equals(string.Empty))
                    {
                        return AppStrings.NavigationNameIsMissing;
                    }
                    if (!MatchTheTextFieldWithRegex(NavigationName))
                    {
                        return AppStrings.EnterValidNavName;
                    }
                    return AppStrings.NavigationNameIsMissing;
                case 2:
                    if (ActionName.Equals(string.Empty))
                    {
                        return AppStrings.ActionNameIsMissing;
                    }
                    if (!MatchTheTextFieldWithRegex(ActionName))
                    {
                        return AppStrings.EnterValidActionName;
                    }
                    return AppStrings.ActionNameIsMissing;
                default: return string.Empty;
            }
        }

        /// <summary>
        /// This function is fired upon click of the cancel button.
        /// </summary>
        /// <returns></returns>
        private async Task ShowCancelBtnDialog()
        {
            var parameters = new DialogParameters<StoreGeneralDialog>
            {
                { dialog => dialog.ContentText, AppStrings.ChangesNotSavedMsg },
                { dialog => dialog.PositiveBtnTxt, AppStrings.KeepEditing },
                { dialog => dialog.NegativeBtnTxt, AppStrings.DiscardChanges },
                { dialog => dialog.Color, Color.Error },
                { dialog => dialog.IsShowNegativeButton, true},
                { dialog => dialog.DialogTitle, AppStrings.ChangesNotSavedTitle},
                { dialog => dialog.VariantData, Variant.Text}
            };

            var confirmationDialog = await DialogService.ShowAsync<StoreGeneralDialog>(null, parameters, StoreGeneralDialog.GetDialogOptions());

            var result = await confirmationDialog.Result;

            if (result != null && result.Canceled)
            {
                MudDialog.Cancel();
            }
        }

    }
}