using System.Globalization;
using Common.Utility.Models;
using Common.Utility.Models.GeneralModels;
using Microsoft.AspNetCore.Components;
using MudBlazor;
using Nextended.Core.Extensions;
using SharpCompress;
using StoreApi;
using StoreInterface.Models.Color;
using StoreInterface.Models.Item;
using StoreInterface.Models.Location;
using StoresUI.Shared.Resources;
using StoresUI.Shared.Utils;
using StoreUI.Pages.Pages.CommonComponents;

namespace StoreUI.Pages.Pages.ButtonLayoutFeature
{
    public partial class ButtonConfigAssignItemDialog
    {
        [CascadingParameter]
        private MudDialogInstance MudDialog { get; set; }

        [Inject] public IDialogService DialogService { get; set; }

        /// <summary>
        /// This param is bound with the validation of the field and will be updated
        /// based on required validations for the categoryItem
        /// </summary>
        private bool IsErrorToSelectCategory = false;

        /// <summary>
        /// This param is bound with the validation of the field and will be updated
        /// based on required validations for the categoryItem
        /// </summary>
        private bool IsErrorToSelectShowOnButton = false;

        /// <summary>
        /// This param is bound with the validation of the field and will be updated
        /// based on required validations for the items
        /// </summary>
        private bool IsErrorToSelectItems = false;

        private string ItemDropdownValidationMsg = string.Empty;

        /// <summary>
        /// This param contains the categoryItem list of string.
        /// 
        /// This is used to add the required UI data in the mud multiselect part.
        /// </summary>
        private List<string> CategoryTitleList = new List<string>();
        private List<ItemInfoModel> CategoryItemList = new List<ItemInfoModel>();

        /// <summary>
        /// This parameter holds the list of locations selected by the user.
        /// <see cref="CheckForItemHavingSelectedLocation"/>, and <see cref="VerifyLocationMatches"/> 
        /// to dynamically update the item list and validate location-based associations.
        /// </summary>
        /// 
        /// <para><b>What is this param:</b></para>
        /// This parameter is a list of <see cref="LocationModel"/> objects representing the locations chosen by the user in the UI.
        /// 
        /// <para><b>What is the use of this param:</b></para>
        /// It is used to filter and validate items based on their association with the selected locations. 
        /// This ensures that only items relevant to the selected locations are displayed or processed.
        /// 
        /// <para><b>Where it is being used:</b></para>
        /// This parameter is utilized in methods like <see cref="OnChangeOfSelectedValues"/>, 
        private List<LocationModel> SelectedLocations { get; set; } = [];

        private string LocationPlaceholder =>
    SelectedLocations.IsNullOrEmpty() ? Strings.AllLocations : Strings.SelectLocations;

        /// <summary>
        /// This param contains the selected categoryItem from the field.
        /// </summary>
        private string _selectedCategory = "";
        private string SelectedCategory
        {
            get => _selectedCategory;
            set
            {
                _selectedCategory = value;
            }
        }

        /// <summary>
        /// This param contains the list of items which needs to be shown in the 
        /// UI of multi select dropdown.
        /// </summary>
        private List<string> itemsTitleList = new List<string>();
        public List<string> ItemsTitleList
        {
            get
            {

                return itemsTitleList;
            }
            set
            {
                itemsTitleList = value;
            }
        }

        /// <summary>
        /// This param contains the selected Selected Items.
        /// </summary>
        private string _selectedItems = "";
        private string SelectedItems
        {
            get => _selectedItems;
            set
            {
                _selectedItems = value;
            }
        }

        /// <summary>
        /// This param contains the multi selected categoryItem options from multi selection view.
        /// 
        /// This param is process based on unselection or selection of categoryItem from the dropdown.
        /// It is bound in UI with field of Category.
        /// </summary>
        private IEnumerable<string> _selectedCategoryOptions = new HashSet<string>();
        private IEnumerable<string> SelectedCategoryOptions
        {
            get => _selectedCategoryOptions;
            set
            {
                _selectedCategoryOptions = value;
                ItemsTitleList = GetItemsList();
            }
        }

        /// <summary>
        /// This param contains the multi selected items options from multi selection view.
        /// 
        /// This param is process based on unselection or selection of items from the dropdown.
        /// It is bound in UI with field of Items.
        /// </summary>
        private IEnumerable<string> _selectedItemsOptions = new HashSet<string>();
        private IEnumerable<string> SelectedItemsOptions
        {
            get => _selectedItemsOptions;
            set
            {
                _selectedItemsOptions = value;
            }
        }

        /// <summary>
        /// This param contains the basic required data for the assign items dialog
        /// as well as for the modify button dialog.
        /// 
        /// this param will have categoryItem and its repective items listed down in it.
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

        [Parameter]
        public List<LocationModel> AvailableLocations { get; set; } = [];

        /// <summary>
        /// This param is bound to the UI of Button Color field.
        /// This param will not only show the name of the color but also show the hint to user in square box.
        /// </summary>
        private ColorModel _selectedButtonColor = new ColorModel() { Name = string.Empty, Value = string.Empty };
        public ColorModel SelectedButtonColor
        {
            get
            {
                return _selectedButtonColor;
            }
            set
            {
                _selectedButtonColor = value;
            }
        }

        /// <summary>
        /// This param is bound to the UI of Text Color field.
        /// This param will not only show the name of the color but also show the hint to user in square box.
        /// </summary>
        private ColorModel _selectedTextColor = new ColorModel() { Name = string.Empty, Value = string.Empty };
        public ColorModel SelectedTextColor
        {
            get
            {
                return _selectedTextColor;
            }
            set
            {
                _selectedTextColor = value;
            }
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
        /// This param contains the list of Show on button values.
        /// 
        /// It is bound with the multi selection field to show the list of items
        /// when dropdown is shown.
        /// </summary>
        private List<ShowOnButtonModel> ShowOnButtonList = new List<ShowOnButtonModel>();

        /// <summary>
        /// This param is used for the loader component to show loader
        /// when color for background and text is being loaded in the 
        /// fields of select dropdown.
        /// </summary>
        private bool IsLoading = false;

        /// <summary>
        /// This is param contains the list of selected buttons which are chosen at the 
        /// bulk configuration screen=.
        /// 
        /// the same content is passed in this dialog to make changes in to.
        /// </summary>
        [Parameter]
        public List<ButtonConfigModel> SelectedButtonsList { get; set; } = new();

        /// <summary>
        /// Called when this component is initialized.
        /// </summary>
        /// <returns></returns>
        protected override async Task OnInitializedAsync()
        {
            IsLoading = true;
            CategoryTitleList = await GetCategoryList();
            await GetItemListAsync();
            SelectedButtonColor = DefaultButtonConfig.DefaultButtonColor;
            SelectedTextColor = DefaultButtonConfig.DefaultTextColor;
            SetShowOnButtonData();
            _selectedShowOnButtonOptions = [
                ShowOnButtonList.First(item => item.Id == (int)ShowOnButtonEnum.ItemName)?.Title ?? string.Empty,
                ShowOnButtonList.First(item => item.Id == (int)ShowOnButtonEnum.Image)?.Title ?? string.Empty,
                ShowOnButtonList.First(item => item.Id == (int)ShowOnButtonEnum.Price)?.Title ?? string.Empty,
            ];
            await base.OnInitializedAsync();
        }

        /// <summary>
        /// called when UI rendering is complete.
        /// 
        /// Used this override method to stop the loader as when UI component
        /// is loaded and properly initialized especially color dropdowns, as 
        /// Color dropdowns object in text format as selected value. It needs
        /// some time to load.
        /// </summary>
        /// <param name="firstRender"></param>
        /// <returns></returns>
        protected override async Task OnAfterRenderAsync(bool firstRender)
        {
            await base.OnAfterRenderAsync(firstRender);
            IsLoading = false;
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

        }

        /// <summary>
        /// Updates the selected locations and refreshes the list of items based on the selected locations.
        /// 
        /// This method is called whenever the selected locations are changed in the UI. 
        /// 
        /// It updates the `SelectedLocations` property and refreshes the `ItemsTitleList` to reflect the items associated with the newly selected locations. 
        /// Finally, it triggers a UI state update.
        /// </summary>
        /// 
        /// <param name="list">The list of selected locations.</param>
        private void OnChangeOfSelectedValues(List<LocationModel> list)
        {
            SelectedLocations = list;
            ItemsTitleList = GetItemsList();
            InvokeAsync(StateHasChanged);
        }

        /// <summary>
        /// Below function is responsible for fetching the list of strings and concating them with ", ".
        /// The string data contains list of item categoryItem.
        /// </summary>
        /// <param name="selectedValues"></param>
        /// <returns></returns>
        private string GetMultiSelectionString(List<string> selectedValues)
        {
            return $"{string.Join(", ", selectedValues.Select(x => x))}";
        }

        /// <summary>
        /// This method obtains the list of categories from the main default data list.
        /// </summary>
        /// <returns>
        /// This method returns the list of categoryItem's title.
        /// </returns>
        private async Task<List<string>> GetCategoryList()
        {
            var categoryList = new List<string>();
            await Task.Run(() =>
            {
                DefaultButtonConfig.ButtonConfigDefaultValues
                    .Where(item => item.ButtonType == (int)ButtonTypeEnum.Item)
                    .ToList()
                    .ForEach(item => item.ItemCategories.ForEach(category => categoryList.Add(category.Title)));
            });

            return categoryList;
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

        /// <summary>
        /// This method will obtain the list of items.
        /// 
        /// This method also filters the data based on the categoryItem selection.
        /// If categoryItem is removed it will also remove the respected items from the list\
        /// and will returns the list of items.
        /// </summary>
        /// <returns>
        /// This method returns list of items's title post filtering based on the 
        /// categoryItem selection.
        /// </returns>
        private List<string> GetItemsList()
        {
            var itemsList = new List<string>();
            var selectedItemsInList = new List<string>();

            DefaultButtonConfig.ButtonConfigDefaultValues
            .Where(item => item.ButtonType == (int)ButtonTypeEnum.Item)
            .ToList()
            .ForEach(item =>
                item.CatetoryItems.ForEach(categoryItem =>
                {
                    var isItemHasSelectedLocation = CheckForItemHavingSelectedLocation(categoryItem);
                    if (SelectedCategoryOptions.Contains(categoryItem.CategoryName))
                    {
                        if (isItemHasSelectedLocation)
                        {
                            itemsList.Add(categoryItem.Name);
                        }
                        if (SelectedItemsOptions.Contains(categoryItem.Name))
                        {
                            if (isItemHasSelectedLocation)
                            {
                                selectedItemsInList.Add(categoryItem.Name);
                            }
                            else
                            {
                                selectedItemsInList.Remove(categoryItem.Name);
                            }
                        }
                    }
                    else
                    {
                        if (SelectedItemsOptions.Contains(categoryItem.Name))
                        {
                            selectedItemsInList.Remove(categoryItem.Name);
                        }
                    }
                })
            );
            _selectedItemsOptions = selectedItemsInList.ToArray();
            InvokeAsync(StateHasChanged);
            return itemsList;
        }

        /// <summary>
        /// Checks if the given item is associated with any of the selected locations.
        /// This method ensures that the item is valid for the selected locations.
        /// 
        /// <para>Use:</para>
        /// This method is used to filter items based on their association with the selected locations.
        /// 
        /// <para>Called From:</para>
        /// This method is called within the `GetItemsList` method to validate items against selected locations.
        /// </summary>
        /// <param name="item">The item to check for location association.</param>
        /// <returns>
        /// Returns <c>true</c> if the item is associated with any of the selected locations or if no locations are selected; otherwise, <c>false</c>.
        /// </returns>
        private bool CheckForItemHavingSelectedLocation(ItemInfoModel item)
        {
            if (SelectedLocations.IsNullOrEmpty() || item.Locations.IsNullOrEmpty())
            {
                return true;
            }

            foreach(var location in SelectedLocations)
            {
                if ((item.Locations ?? []).Any(loc => loc.LocationId.Equals(location.LocationId)))
                {
                    return true;
                }
                else
                {
                    bool isLocationMatched = VerifyLocationMatches(item, location);
                    if (isLocationMatched)
                    {
                        return true;
                    }
                }
            }
            return false;
        }

        /// <summary>
        /// Recursively verifies if the given item matches the specified location or any of its child locations.
        /// 
        /// <para>Use:</para>
        /// This method is used to perform a recursive check for location matching, including child locations.
        /// 
        /// <para>Called From:</para>
        /// This method is called within the `CheckForItemHavingSelectedLocation` method to validate nested location matches.
        /// </summary>
        /// <param name="item">The item to check for location association.</param>
        /// <param name="location">The location to verify against the item's associated locations.</param>
        /// <returns>
        /// Returns <c>true</c> if the item matches the specified location or any of its child locations; otherwise, <c>false</c>.
        /// </returns>
        private bool VerifyLocationMatches(ItemInfoModel item, LocationModel location)
        {
            var result = false;
            if (location.Children.IsNullOrEmpty())
            {
                return false;
            }

            foreach (var loc in location.Children ?? [])
            {
                if ((item.Locations ?? []).Any(l => l.LocationId.Equals(loc.LocationId)))
                {
                    return true;
                }
                else
                {
                    result = VerifyLocationMatches(item, loc);
                    if (result == true)
                    {
                        return result;
                    }
                }
            }
            return result;
        }

        /// <summary>
        /// This method will be called upon save button click.
        /// 
        /// This method will check for the categoryItem and items selection from the dialog
        /// and validates the selection.
        /// 
        /// This method will also checks that whether selection of the buttons exceed the
        /// selection of the items from the dropdown which are about to be assigned in 
        /// buttons.
        /// 
        /// Upon all validation's success, it will arrange the items based on the order
        /// of the selection and then assign the buttons with the selected items data.
        /// 
        /// </summary>
        private void OnClickOfAssignItemSaveButton()
        {
            var IsItemNameSelected = SelectedShowOnButtonOptions.Any(item => item == ShowOnButtonList.FirstOrDefault(onButton => onButton.Id == (int)ShowOnButtonEnum.ItemName)?.Title);
            var IsPriceSelected = SelectedShowOnButtonOptions.Any(item => item == ShowOnButtonList.FirstOrDefault(onButton => onButton.Id == (int)ShowOnButtonEnum.Price)?.Title);
            var IsImageSelected = SelectedShowOnButtonOptions.Any(item => item == ShowOnButtonList.FirstOrDefault(onButton => onButton.Id == (int)ShowOnButtonEnum.Image)?.Title);
            var IsAdditionalInfoSelected = SelectedShowOnButtonOptions.Any(item => item == ShowOnButtonList.FirstOrDefault(onButton => onButton.Id == (int)ShowOnButtonEnum.AdditionalInfo)?.Title);
            var IsAddButtonSelected = SelectedShowOnButtonOptions.Any(item => item == ShowOnButtonList.FirstOrDefault(onButton => onButton.Id == (int)ShowOnButtonEnum.AddButton)?.Title);

            if (!IsItemNameSelected && !IsPriceSelected && !IsImageSelected)
            {
                IsErrorToSelectShowOnButton = true;
            }

            if (SelectedItemsOptions.Count() == 0 || SelectedCategoryOptions.Count() == 0)
            {
                IsErrorToSelectItems = SelectedItemsOptions.Count() == 0;
                IsErrorToSelectCategory = SelectedCategoryOptions.Count() == 0;
                if (IsErrorToSelectItems)
                {
                    ItemDropdownValidationMsg = Strings.ItemSelectionMissing;
                }
            }
            else if (SelectedItemsOptions.Count() > SelectedButtonsList.Count())
            {
                IsErrorToSelectItems = true;
                ItemDropdownValidationMsg = Strings.ItemsExceedsSelection;
            }
            else if (!IsErrorToSelectShowOnButton)
            {
                IsErrorToSelectItems = false;
                ArrangeSelectedButtonInOrder();
                AssignItemsToSelectedButtons(IsItemNameSelected, IsPriceSelected, IsImageSelected, IsAdditionalInfoSelected, IsAddButtonSelected);
                IsErrorToSelectShowOnButton = false;
            }
        }

        /// <summary>
        /// This method will arange the selected button list data in the increasing 
        /// order as it is important to assign the selected items in the same order
        /// visible buttons which are selected. 
        /// 
        /// Here, the order in which buttons are selected is not considered instead,
        /// after selection, buttons list will traverse in identifier's increasing 
        /// order. and will assign the data later on.
        /// </summary>
        private void ArrangeSelectedButtonInOrder()
        {
            SelectedButtonsList = SelectedButtonsList.OrderBy(item => item.Id).ToList();
        }

        /// <summary>
        /// This is the method being called post successful validations in save button
        /// calling method.
        /// 
        /// After arranging the selected button list, this method will assign the items
        /// data in the grid.
        /// 
        /// Post assignment, the dialog will be called and the final result of Button grid
        /// will be returned back to the calling screen.
        /// </summary>
        /// 
        /// <param name="IsItemNameSelected">
        /// This param shows that button needs to show name if flagged as true otherwise not.
        /// </param>
        /// 
        /// <param name="IsPriceSelected">
        /// This param shows that button needs to show price if flagged as true otherwise not.
        /// </param>
        /// 
        /// <param name="IsImageSelected">
        /// This param shows that button needs to show image if flagged as true otherwise not.
        /// </param>
        /// 
        /// <param name="IsAdditionalInfoSelected">
        /// This param shows that button needs to show additional info if flagged as true 
        /// otherwise not.
        /// </param>
        /// 
        /// <param name="IsAddButtonSelected">
        /// This param shows that button needs to show add button if flagged as true otherwise 
        /// not.
        /// </param>
        private void AssignItemsToSelectedButtons(bool IsItemNameSelected, bool IsPriceSelected, bool IsImageSelected, bool IsAdditionalInfoSelected, bool IsAddButtonSelected)
        {
            var category = DefaultButtonConfig.ButtonConfigDefaultValues
            .First(item => item.ButtonType == (int)ButtonTypeEnum.Item);

            if (category != null)
            {
                List<Tuple<string, string>> itemAndCategoryList = new List<Tuple<string, string>>();

                SelectedItemsOptions.ForEach(item =>
                {
                    category.CatetoryItems.ForEach(itemCategory =>
                    {
                        if (itemCategory.Name == item)
                        {
                            itemAndCategoryList.Add(Tuple.Create(itemCategory.CategoryName, item));
                        }
                    });
                });

                SelectedButtonsList.ForEach(async item =>
                {
                    if (!itemAndCategoryList.IsEmpty())
                    {
                        item.Id = item.Id == string.Empty ? DateTimeOffset.UtcNow.ToUnixTimeMilliseconds().ToString() : item.Id;
                        item.Type = (int)ButtonTypeEnum.Item;
                        item.ItemCategory = itemAndCategoryList[0].Item1.ToString();
                        item.ItemCategoryId = category.CatetoryItems.Find(match: (selectedCategory) => selectedCategory.CategoryName == item.ItemCategory)?.CategoryId ?? string.Empty;
                        item.Item = itemAndCategoryList[0].Item2.ToString();
                        item.ButtonColor = SelectedButtonColor;
                        item.ItemId = category.CatetoryItems.Find(match: (selectedCategory) => selectedCategory.Name == item.Item)?.ItemId ?? string.Empty;
                        var minPrice = category.CatetoryItems.Find(match: (selectedCategory) => selectedCategory.Name == item.Item)?.PriceMin;
                        var maxPrice = category.CatetoryItems.Find(match: (selectedCategory) => selectedCategory.Name == item.Item)?.PriceMax;
                        item.ItemPrice = maxPrice.HasValue && minPrice != maxPrice
                                                    ? $"{minPrice?.ToString("C", CultureInfo.GetCultureInfo("en-US"))} - {maxPrice.Value.ToString("C", CultureInfo.GetCultureInfo("en-US"))}"
                                                    : minPrice?.ToString("C", CultureInfo.GetCultureInfo("en-US"));
                        item.TextColor = SelectedTextColor;
                        item.NavigationTarget = null;
                        item.Locations = SelectedLocations;
                        item.NavigationName = null;
                        item.ShowItemNameOnButton = (item.Type != (int)ButtonTypeEnum.Item) ? true : IsItemNameSelected;
                        item.ShowPriceOnButton = IsPriceSelected;
                        item.ShowImageOnButton = IsImageSelected;
                        item.ShowAdditionalInfoOnButton = IsAdditionalInfoSelected;
                        item.ShowAddButtonTextOnButton = IsAddButtonSelected;
                        item.ImageId = category.CatetoryItems.Find(match: (selectedCategory) => selectedCategory.ItemId == item.ItemId)?.ImageId ?? string.Empty;
                        itemAndCategoryList.RemoveAt(0);
                    }
                });

                MudDialog.Close(SelectedButtonsList);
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
        /// This method is bound in the mark up with the disable parameter of
        /// MudSelectItem.
        /// 
        /// This method will check whether number of selected items from dropdown 
        /// has reached the number of selected buttons.
        /// 
        /// If Selected item count matches the number of selected button, this method
        /// will disable all the remaining items from dropdown.
        /// 
        /// Items will be enabled again for selection if any of the selected item is
        /// unselected.
        /// </summary>
        /// 
        /// <param name="chosenItem">
        /// This param contains the string of selected or unselected item text from the
        /// multiselect dropdown.
        /// </param>
        /// 
        /// <returns>
        /// True : if other checkboxes of multi select shall be turned to disabled.
        /// False: if other checkboxes of multi select shall be turned to enabled.
        /// </returns>
        private bool ShouldDisableItem(string chosenItem)
        {
            var selected = SelectedItemsOptions?.ToHashSet() ?? new HashSet<string>();

            // If this item is already selected, allow it to remain selectable
            if (selected.Contains(chosenItem))
                return false;

            // Otherwise, disable if 4 items are already selected
            return selected.Count >= SelectedButtonsList.Count;
        }

        /// <summary>
        /// This method will be called from the cancel button dialog.
        /// here the unsaved changes dialog will not trigger as per the requirement.
        /// </summary>
        private void OnClickOfAssignItemCancelButton()
        {
            MudDialog.Close();
        }
    }
}
