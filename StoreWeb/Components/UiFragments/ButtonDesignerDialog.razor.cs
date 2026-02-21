using Common.Models;
using Common.resources;
using Microsoft.AspNetCore.Components;
using MudBlazor;
using StoreWeb.Components.Models;
using System.Text.RegularExpressions;

namespace StoreWeb.Components.UiFragments
{
    public partial class ButtonDesignerDialog
    {
        [Inject] private IDialogService DialogService { get; set; }

        [Parameter]
        public DefaultButtonConfiguration DefaultButtonConfiguration { get; set; }

        [Parameter]
        public ButtonGridDetail? ButtonConfigurationDetail { get; set; }

        [Parameter]
        public int RowPosition { get; set; }

        [Parameter]
        public int ColumnPosition { get; set; }

        [CascadingParameter]
        private MudDialogInstance MudDialog { get; set; }

        private bool IsErrorToSelectCategory = false;
        private bool IsErrorToSelectItem = false;
        private bool IsErrorToSelectAddonCategory = false;
        private bool IsErrorToSelectAddonItem = false;
        private bool IsErrorToSelectAddonPrice = false;
        private bool IsErrorToSelectNavigationName = false;
        private bool IsErrorToSelectActionName = false;
        private bool IsChangesTookPlaceFromDefault = false;

        /* private List<string> mCategoryList = new() { "Concessions", "Lunch", "Fees", "Events" };
         private List<string> mAddonsCategoryList = new() { "Concessions", "Lunch", "Fees", "Events" };
         private List<string> mButtonTypeList = new() { "Item", "Navigation", "Action" };
         private List<string> mConcessionItemList = new() { "Concession 1", "Concession 2", "Concession 3", "Concession 4", "Concession 5" };
         private List<string> mLunchItemList = new() { "Lunch 1", "Lunch 2", "Lunch 3", "Lunch 4", "Lunch 5" };
         private List<string> mFeesItemList = new() { "Fees 1", "Fees 2", "Fees 3", "Fees 4", "Fees 5" };
         private List<string> mEventsItemList = new() { "Events 1", "Events 2", "Events 3", "Events 4", "Events 5" };
         private List<string> mAddonsConcessionItemList = new() { "Addons Concession 1", "Addons Concession 2", "Addons Concession 3", "Addons Concession 4", "Addons Concession 5" };
         private List<string> mAddonsLunchItemList = new() { "Addons Lunch 1", "Addons Lunch 2", "Addons Lunch 3", "Addons Lunch 4", "Addons Lunch 5" };
         private List<string> mAddonsFeesItemList = new() { "Addons Fees 1", "Addons Fees 2", "Addons Fees 3", "Addons Fees 4", "Addons Fees 5" };
         private List<string> mAddonsEventsItemList = new() { "Addons Events 1", "Addons Events 2", "Addons Events 3", "Addons Events 4", "Addons Events 5" };
         private List<string> mButtonColorsList = new() { "Amber", "Aqua", "Beige","Black","Blue","Bronze","Brown","Burgundy","Charcoal","Coral","Cyan","Emerald","Fuchsia","Gold","Gray","Green","Indigo","Ivory","Lavender","Magenta","Maroon","Navy","Olive","Orange","Pink","Purple","Red","Silver","Teal","Turquoise","Violet","White","Yellow" };
         private List<string> mTextColorsList = new() { "Amber", "Aqua", "Beige","Black","Blue","Bronze","Brown","Burgundy","Charcoal","Coral","Cyan","Emerald","Fuchsia","Gold","Gray","Green","Indigo","Ivory","Lavender","Magenta","Maroon","Navy","Olive","Orange","Pink","Purple","Red","Silver","Teal","Turquoise","Violet","White","Yellow" };
         private List<string> mNavigationTargetList = new() { "MAIN", "Food Details", "Event Details" };*/

        private List<string> mCategoryList = new();
        private List<string> mAddonsCategoryList = new();
        private List<string> mButtonTypeList = new();
        private List<string> mConcessionItemList = new();
        private List<string> mLunchItemList = new();
        private List<string> mFeesItemList = new();
        private List<string> mEventsItemList = new();
        private List<string> mAddonsConcessionItemList = new();
        private List<string> mAddonsLunchItemList = new();
        private List<string> mAddonsFeesItemList = new();
        private List<string> mAddonsEventsItemList = new();
        private List<string> mButtonColorsList = new();
        private List<string> mTextColorsList = new();
        private List<string> mNavigationTargetList = new();

        private bool isIncludeAddons { get; set; } = false;
        private string NavigationName { get; set; } = string.Empty;
        private string ActionName { get; set; } = string.Empty;
        private List<Addon> mAddonItemsList = new();   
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
                _selectedButtonType= value;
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

        private List<string> _categoryItemList = new();
        private List<string> CategoryItemList 
        {
            get
            {
                _categoryItemList.Clear();
                var SelectedCategoryList = SelectedCategoryOptions.ToList();
                if (SelectedCategoryList != null && SelectedCategoryList.Count > 0)
                {
                    if (SelectedCategoryList.Contains("Concessions"))
                    {
                        foreach (var item in mConcessionItemList)
                        {
                            _categoryItemList.Add(item);
                        }
                    }
                    if (SelectedCategoryList.Contains("Lunch"))
                    {
                        foreach (var item in mLunchItemList)
                        {
                            _categoryItemList.Add(item);
                        }
                    }
                    if (SelectedCategoryList.Contains("Fees"))
                    {
                        foreach (var item in mFeesItemList)
                        {
                            _categoryItemList.Add(item);
                        }
                    }
                    if (SelectedCategoryList.Contains("Events"))
                    {
                        foreach (var item in mEventsItemList)
                        {
                            _categoryItemList.Add(item);
                        }
                    }
                }
                return _categoryItemList;
            }
            set { }
        }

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

        private string _selectedButtonColor = "";
        public string SelectedButtonColor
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

        private string _selectedTextColor = "";
        public string SelectedTextColor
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

        private string _selectedAddonsCategory = "";
        private string SelectedAddonsCategory
        {
            get => _selectedAddonsCategory;
            set
            {
                IsChangesTookPlaceFromDefault = true;
                _selectedAddonsCategory = value;
            }
        }

        private IEnumerable<string> _selectedAddonsCategoryOptions = new HashSet<string>();
        private IEnumerable<string> SelectedAddonsCategoryOptions
        {
            get => _selectedAddonsCategoryOptions;
            set
            {
                if (!AddonsCategoryItemList.Contains(SelectedAddonsItem))
                {
                    SelectedAddonsItem = "";
                }
                _selectedAddonsCategoryOptions = value;
            }
        }

        private string _selectedAddonsItem = "";
        public string SelectedAddonsItem
        {
            get
            {
                return _selectedAddonsItem;
            }
            set
            {
                ButtonConfigDefaultValue? buttonConfigDefaultItemsValue = DefaultButtonConfiguration.ButtonConfigDefaultValues.Where(item => item.ButtonType == 0).FirstOrDefault();
                if (buttonConfigDefaultItemsValue != null)
                {
                    buttonConfigDefaultItemsValue.AddonsItemCategories.ForEach(
                        item => item.Contents.ForEach(
                            content =>
                            {
                                if (content.Label == value)
                                    _addonsPrice = ((decimal?)content.Price);
                            }
                        )
                    );
                    IsChangesTookPlaceFromDefault = true;
                    _selectedAddonsItem = value;
                }
            }
        }

        private List<string> _addonsCategoryItemList = new();
        private List<string> AddonsCategoryItemList
        {
            get
            {
                _addonsCategoryItemList.Clear();
                var SelectedAddonsCategoryList = SelectedAddonsCategoryOptions.ToList();
                if (SelectedAddonsCategoryList != null && SelectedAddonsCategoryList.Count > 0)
                {
                    if (SelectedAddonsCategoryList.Contains("Addons Concessions"))
                    {
                        foreach (var item in mAddonsConcessionItemList)
                        {
                            _addonsCategoryItemList.Add(item);
                        }
                    }
                    if (SelectedAddonsCategoryList.Contains("Addons Lunch"))
                    {
                        foreach (var item in mAddonsLunchItemList)
                        {
                            _addonsCategoryItemList.Add(item);
                        }
                    }
                    if (SelectedAddonsCategoryList.Contains("Addons Fees"))
                    {
                        foreach (var item in mAddonsFeesItemList)
                        {
                            _addonsCategoryItemList.Add(item);
                        }
                    }
                    if (SelectedAddonsCategoryList.Contains("Addons Events"))
                    {
                        foreach (var item in mAddonsEventsItemList)
                        {
                            _addonsCategoryItemList.Add(item);
                        }
                    }
                }
                return _addonsCategoryItemList;
            }
            set { }
        }

        private decimal? _addonsPrice;
        public decimal? AddonPrice 
        {
            get 
            {
                return _addonsPrice;
            }
            set
            {
                IsChangesTookPlaceFromDefault = true;
                _addonsPrice = value;
            } 
        }

        private string _selectedNavigationTarget = "";
        public string SelectedNavigationTarget
        {
            get
            {
                return _selectedNavigationTarget;
            }
            set
            {
                IsChangesTookPlaceFromDefault = true;
                _selectedNavigationTarget = value;
            }
        }

        protected override void OnInitialized()
        {
            base.OnInitialized();
            FillDefaultDataInFields();
            SelectedButtonType = mButtonTypeList?[0] ?? string.Empty;
            SelectedButtonColor = mButtonColorsList?[15] ?? string.Empty;
            SelectedTextColor = mButtonColorsList?[3] ?? string.Empty;
            SelectedNavigationTarget = mNavigationTargetList?[0] ?? string.Empty;
            if (ButtonConfigurationDetail != null)
            {
                FillPassedDataInFields();
            }
            IsChangesTookPlaceFromDefault = false;
        }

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
            
                //Fill out Items from each category in param...
                mConcessionItemList.Clear();
                mLunchItemList.Clear();
                mFeesItemList.Clear();
                mEventsItemList.Clear();

                buttonConfigDefaultItemsValue?.ItemCategories.ForEach(item =>
                {
                    item.Contents.ForEach(content =>
                    {
                        switch (item.Title)
                        {
                            case "Concessions":
                                mConcessionItemList.Add(content.Label);
                                break;
                            case "Lunch":
                                mLunchItemList.Add(content.Label);
                                break;
                            case "Fees":
                                mFeesItemList.Add(content.Label);
                                break;
                            case "Events":
                                mEventsItemList.Add(content.Label);
                                break;
                        }
                    });
                });
            
                //Fill out Addons Category list in param...
                mAddonsCategoryList.Clear();
                buttonConfigDefaultItemsValue?.AddonsItemCategories.ForEach(item => mAddonsCategoryList.Add(item.Title));
            
                //Fill out Addons Items from each category...
                mAddonsConcessionItemList.Clear();
                mAddonsLunchItemList.Clear();
                mAddonsFeesItemList.Clear();
                mAddonsEventsItemList.Clear();

                buttonConfigDefaultItemsValue?.AddonsItemCategories.ForEach(item =>
                {
                    item.Contents.ForEach(content =>
                    {
                        switch (item.Title)
                        {
                            case "Addons Concessions":
                                mAddonsConcessionItemList.Add(content.Label);
                                break;
                            case "Addons Lunch":
                                mAddonsLunchItemList.Add(content.Label);
                                break;
                            case "Addons Fees":
                                mAddonsFeesItemList.Add(content.Label);
                                break;
                            case "Addons Events":
                                mAddonsEventsItemList.Add(content.Label);
                                break;
                        }
                    });
                });

                //Fill out Navigation Target in to the params...
                mNavigationTargetList.Clear();
                buttonConfigDefaultNavigationValue?.NavigationTarget.ForEach(item => mNavigationTargetList.Add(item.Label));
            
                //Fill out Colors from each button and text...
                mButtonColorsList.Clear();
                DefaultButtonConfiguration.ButtonColors.ForEach(item => mButtonColorsList.Add(item.ColorName));

                mTextColorsList.Clear();
                DefaultButtonConfiguration.TextColors.ForEach(item => mTextColorsList.Add(item.ColorName));
            }
        }

        private void FillPassedDataInFields()
        {

        }

        private string GetMultiSelectionItemCategoryList(List<string> selectedValues)
        {
            return $"{string.Join(", ", selectedValues.Select(x => x))}";
        }

        private async void OnClickOfAddAddonBtn()
        {
            if (IsAnyMandatoryAddonsFieldsMissingToFill())
            {
                return;
            }
            else 
            {
                var addonItemId = 0;
                DefaultButtonConfiguration.ButtonConfigDefaultValues.ForEach(item =>
                {
                    item.AddonsItemCategories.ForEach(category => 
                    {
                        var content = category.Contents.FirstOrDefault(contentData => contentData.Label == SelectedAddonsItem);
                        if (content != null) 
                        {
                            addonItemId = content.Id;
                        }
                    });
                });
                mAddonItemsList.Add(
                    new Addon
                    {
                        Id = addonItemId,
                        AddonsCategory = SelectedAddonsCategory,
                        AddonItem = SelectedAddonsItem,
                        AddonsPrice = (double)(AddonPrice ?? 0)
                    }
                );
                AddonPrice = null;
                SelectedAddonsItem = "";
            }
        }

        private async void OnClickOfSaveButton()
        {
            if (IsAnyMandatoryFieldsMissingToFill()) 
            {
                return;
            }
            await ShowSaveBtnSuccessDialog();
        }

        private void ObtainTheSelectedData()
        {
            ButtonGridDetail buttonGridDetail = new ButtonGridDetail();
            buttonGridDetail.Id = ButtonConfigurationDetail != null ? ButtonConfigurationDetail.Id : (int) DateTimeOffset.UtcNow.ToUnixTimeMilliseconds();
            var buttonTypeData = DefaultButtonConfiguration.ButtonConfigDefaultValues.FirstOrDefault(x => x.ButtonTypeName == SelectedButtonType);
            if (buttonTypeData != null)
            {
                buttonGridDetail.ButtonType = buttonTypeData.ButtonType;
                buttonGridDetail.RowPosition = RowPosition;
                buttonGridDetail.ColumnPosition = ColumnPosition;
                var buttonColor = DefaultButtonConfiguration.ButtonColors.FirstOrDefault(item => item.ColorName == SelectedButtonColor);
                if (buttonColor != null)
                {
                    buttonGridDetail.ButtonColor = buttonColor;
                }
                var textColor = DefaultButtonConfiguration.TextColors.FirstOrDefault(item => item.ColorName == SelectedTextColor);
                if (textColor != null)
                {
                    buttonGridDetail.TextColor = textColor;
                }
                switch (buttonTypeData.ButtonType)
                {
                    case 0:
                        buttonGridDetail.ItemCategory = SelectedCategory;
                        buttonGridDetail.Item = SelectedItem;
                        if (isIncludeAddons)
                        {
                            buttonGridDetail.Addons = mAddonItemsList;
                        }
                        else
                        {
                            buttonGridDetail.Addons = new();
                        }
                        buttonGridDetail.NavigationName = "";
                        buttonGridDetail.NavigationTarget = "";
                        buttonGridDetail.ActionName = "";
                        break;
                    case 1:
                        buttonGridDetail.NavigationTarget = SelectedNavigationTarget;
                        buttonGridDetail.NavigationName = NavigationName;
                        break;
                    case 2:
                        buttonGridDetail.ActionName = ActionName;
                        break; 
                }
                //todo pass the object from this dialog back to previous screen...
                MudDialog.Close<ButtonGridDetail>(buttonGridDetail);
            }

        }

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

        private bool IsAnyMandatoryFieldsMissingToFill()
        {
            switch (SelectedButtonTypeId)
            {
                case 0:
                    IsErrorToSelectCategory = SelectedCategoryOptions.ToList().Count == 0;
                    IsErrorToSelectItem = SelectedItem.Equals(string.Empty);
                    return IsErrorToSelectCategory || IsErrorToSelectItem; 
                case 1: IsErrorToSelectNavigationName = NavigationName.Equals(string.Empty) || !MatchTheTextFieldWithRegex(NavigationName);
                    return IsErrorToSelectNavigationName;
                case 2: IsErrorToSelectActionName = ActionName.Equals(string.Empty) || !MatchTheTextFieldWithRegex(ActionName);
                    return IsErrorToSelectActionName;
                default: return true;
            }
        }

        private bool MatchTheTextFieldWithRegex(string data)
        {
            var value = Regex.IsMatch(data, AppStrings.AllowedSpecialCharacterPattern);
            return value;
        }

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
                    if(ActionName.Equals(string.Empty))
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

        private bool IsAnyMandatoryAddonsFieldsMissingToFill()
        {
            IsErrorToSelectAddonCategory = SelectedAddonsCategoryOptions.ToList().Count == 0;
            IsErrorToSelectAddonItem = SelectedAddonsItem.Equals(string.Empty);
            IsErrorToSelectAddonPrice = AddonPrice == null;

            return IsErrorToSelectAddonCategory || IsErrorToSelectAddonItem || IsErrorToSelectAddonPrice;
        }

        void OnDeleteOfAddOns(Addon item)
        {
            mAddonItemsList.Remove(item);
        }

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

            var options = new DialogOptions() { CloseButton = true, MaxWidth = MaxWidth.Small, CloseOnEscapeKey = true, FullWidth = true, BackgroundClass = "background-blur-class" };

            var confirmationDialog = await DialogService.ShowAsync<StoreGeneralDialog>(null, parameters, options);

            var result = await confirmationDialog.Result;

            if (result != null && result.Canceled)
            {
                MudDialog.Cancel();
            }
        }

        //TODO REMOVE BELOW METHOD LATER ON.....
        private async Task ShowSaveBtnSuccessDialog()
        {
            var parameters = new DialogParameters<StoreGeneralDialog>
            {
                { dialog => dialog.ContentText, "Button configuration has been saved successfully." },
                { dialog => dialog.PositiveBtnTxt, AppStrings.Ok },
                { dialog => dialog.Color, Color.Secondary },
                { dialog => dialog.IsShowNegativeButton, false},
                { dialog => dialog.DialogTitle, "Button configuration saved!"},
                { dialog => dialog.VariantData, Variant.Text}
            };

            var options = new DialogOptions() { CloseButton = false, MaxWidth = MaxWidth.Small, CloseOnEscapeKey = true, FullWidth = true, BackgroundClass = "background-blur-class" };

            var saveDialog = await DialogService.ShowAsync<StoreGeneralDialog>(null, parameters, options);

            var result = await saveDialog.Result;

            if (result != null && !result.Canceled) 
            {
                ObtainTheSelectedData();
            }
        }
    }
}