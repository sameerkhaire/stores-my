using EmbeddedApiInterface.Extensions;
using Microsoft.AspNetCore.Components;
using MudBlazor;
using Nextended.Core.Extensions;
using StoreApi;
using StoreInterface.Models.Item;
using StoresUI.Shared.Resources;
using StoresUI.Shared.Utils;

namespace StoreUI.Pages.Pages.CommonComponents.DashboardLayout
{
    public partial class AddItemDialog
    {
        [CascadingParameter]
        private MudDialogInstance MudDialog { get; set; } = null!;

        [Inject] ISnackbar? Snackbar { get; set; }

        [Parameter]
        public List<CategoryModel> CategoryList { get; set; } = new();

        [Parameter]
        public string Barcode { get; set; } = string.Empty;

        [Parameter]
        public List<UnitModel> UnitList { get; set; } = new();

        private ItemCreateUpdateRequest ItemCreateUpdateRequest { get; set; } = new();


        /// <summary>
        /// This param is bound with the Category field to obtain the reference
        /// of UI component.
        /// 
        /// This is used for obtaining the latest text data from field and use as 
        /// joint string with +Add in the dropdown.
        /// </summary>
        private MudAutocomplete<string>? CategoryAutoCompleteField;

        /// <summary>
        /// Here we are taking this variable because price field placeholder is not showing as on ItemCreateUpdateRequest non-null price is 0.0 default.
        /// </summary>
        private decimal? ItemPrice { get;set; }

        // Validation fields
        private bool IsErrorForProperName { get; set; }
        private bool IsErrorForPrice { get; set; }
        private bool IsErrorForProperSKU { get; set; }
        private string NameFieldValidationMessage { get; set; } = string.Empty;
        private string PriceFieldValidationMsg { get; set; } = string.Empty;
        private string IsErrorForProperSKUMsg { get; set; } = string.Empty;

        // Selected values
        private string _selectedCategory = string.Empty;
        private string SelectedCategory
        {
            get => _selectedCategory;
            set => _selectedCategory = value;
        }

        private List<string> _itemsTitleList = new();
        public List<string> ItemsTitleList
        {
            get => _itemsTitleList;
            set => _itemsTitleList = value;
        }

        private string _selectedItems = string.Empty;
        private string SelectedItems
        {
            get => _selectedItems;
            set => _selectedItems = value;
        }

        private bool IsLoading { get; set; } = false;

        private void SetLoading(bool isLoading)
        {
            IsLoading = isLoading;
        }

        protected override async Task OnInitializedAsync()
        {
            await base.OnInitializedAsync();
            AssignDefaultCategory().ForgetOrThrow();
        }

        /// <summary>
        /// Concatenates a list of strings with commas for display purposes.
        /// </summary>
        private string GetMultiSelectionString(List<string> selectedValues)
        {
            return string.Join(", ", selectedValues);
        }

        /// <summary>
        /// Validates the price field, checking for emptiness and valid range (0-99999.99)
        /// </summary>
        private void CheckForPriceFieldValidation()
        {
            if (ItemPrice == null || string.IsNullOrEmpty(ItemPrice.ToString()))
            {
                IsErrorForPrice = true;
                PriceFieldValidationMsg = Strings.PriceFieldValidationMsg;
            }
            else if (ItemPrice > 99999.99M || ItemPrice < 0)
            {
                IsErrorForPrice = true;
                PriceFieldValidationMsg = Strings.PriceRangeValidationMessage;
            }
        }

        /// <summary>
        /// Automatically generates an SKU when the item name field loses focus and no SKU exists
        /// </summary>
        private void OnItemNameFieldFocusChanged()
        {
            if (ItemCreateUpdateRequest.Sku.IsNullOrEmpty())
            {
                ItemCreateUpdateRequest.Sku = Utilities.GenerateSku();
            }
        }

        /// <summary>
        /// Validates the SKU field for emptiness
        /// </summary>
        private void CheckForSKUFieldValidation()
        {
            if (ItemCreateUpdateRequest.Sku.IsNullOrEmpty())
            {
                IsErrorForProperSKU = true;
                IsErrorForProperSKUMsg = Strings.PleaseEnterSKU;
            }
        }

        /// <summary>
        /// Validates the Name field for emptiness
        /// </summary>
        private void CheckForNameFieldValidation()
        {
            var name = (ItemCreateUpdateRequest.Name ?? string.Empty).Trim();
            if (string.IsNullOrEmpty(name))
            {
                IsErrorForProperName = true;
                NameFieldValidationMessage = AppStrings.MSG_ENTER_NAME;
            }
        }

        public bool HasItemCreatePermission { get; private set; }
        public bool HasItemCreateOrEditPermission { get; private set; }
        public bool HasItemEditPermission { get; private set; }
        public bool HasItemDeletePermission { get; private set; }
        public bool HasItemEditOrDeletePermission { get; private set; }
        public bool HasItemEditOrDeleteOrViewPermission { get; private set; }
        public bool HasItemViewPermission { get; private set; }

        /// <summary>
        /// 
        /// This method provides the suggestions for the auto complete textfield.
        /// 
        /// This method is used in the UI under Category section. If the text is 
        /// either empty or contains text which is already existing in the list then,
        /// the entire list will be shown.
        /// 
        /// If Typed list do not exist, then an option to Add the newly type data will be
        /// Provided to the user.
        /// 
        /// Upon successful match of typed data will remove the option of Add from the list.
        /// 
        /// Otherwise, it will match the parts entered by the user and return the 
        /// suggestions list.
        /// 
        /// </summary>
        private async Task<IEnumerable<string>> SearchCategory(string value, CancellationToken token)
        {
            var categoryList = CategoryList;
            if (string.IsNullOrEmpty(value))
            {
                return categoryList.Select(item => item.Name ?? string.Empty).ToList();
            }
            var filteredCategories = categoryList.Select(item => item.Name ?? string.Empty).ToList().Where(x => x.Contains(value, StringComparison.InvariantCultureIgnoreCase)).ToList();
            return filteredCategories;
        }

        /// <summary>
        /// Handles the save button click event, performs validation and submits the form
        /// </summary>
        private async Task OnClickOfSaveButton()
        {
            ResetErrorFlags();
            ValidateAllFields();

            if (IsAnyValidationFlagTrue())
            {
                return;
            }

            SetLoading(true);
            // Set category if available
            AssignCategoryIfAvailable();

            // Set barcode and unit
            ItemCreateUpdateRequest.Barcode = Barcode;
            AssignDefaultUnitIfAvailable();

            //Set price
            ItemCreateUpdateRequest.Price = ItemPrice ?? 0.0M;

            // Submit the item creation request
            var response = await TerminalData.DataApi.ItemCreate(ItemCreateUpdateRequest);
            if (response != null)
            {
                HandleItemCreateResponse(response);
            }
            SetLoading(false);
        }

        /// <summary>
        /// Validates all input fields
        /// </summary>
        private void ValidateAllFields()
        {
            CheckForNameFieldValidation();
            CheckForPriceFieldValidation();
            CheckForSKUFieldValidation();
        }

        /// <summary>
        /// Assigns category ID based on selection or default
        /// </summary>
        private void AssignCategoryIfAvailable()
        {
            var selectedCategory = SelectedCategory.IsNullOrEmpty() == false
                ? CategoryList.FirstOrDefault(item => item.Name.ToLower() == SelectedCategory.ToLower())
                : getDefaultCategory();

            if (selectedCategory != null)
            {
                ItemCreateUpdateRequest.CategoryId = selectedCategory.CategoryId;
            }
        }

        /// <summary>
        /// Assigns the default category if available
        /// </summary>

        private async Task AssignDefaultCategory() {
            await Task.Run(() =>
              SelectedCategory = getDefaultCategory()?.Name ?? string.Empty
            );
            await InvokeAsync(StateHasChanged);
        }

        private CategoryModel? getDefaultCategory()
        {
            return CategoryList.FirstOrDefault(item => item.Default);
        }

        /// <summary>
        /// Assigns the default unit if available
        /// </summary>
        private void AssignDefaultUnitIfAvailable()
        {
            var selectedUnit = UnitList?.FirstOrDefault(item => item.Default);
            if (selectedUnit != null)
            {
                ItemCreateUpdateRequest.UnitId = selectedUnit.UnitId;
            }
        }

        /// <summary>
        /// Handles the API response from item creation
        /// </summary>
        private void HandleItemCreateResponse(dynamic response)
        {
            try { 
                if (response.IsError && string.IsNullOrEmpty(response?.Error?.Message) == false)
                {
                    ShowMessage(response.Error.Message);
                    return;
                }

                if (response?.Data != null)
                {
                    MudDialog.Close(DialogResult.Ok(response.Data));
                    return;
                }

                MudDialog.Close();
            }catch(Exception e)
            {
                ShowMessage(e.Message);
            }
            finally
            {
                SetLoading(false);
            }
        }

        /// <summary>
        /// Displays error messages to the user
        /// </summary>
        private void ShowMessage(string errorMessage)
        {
            // Implementation needed for showing messages to the user
            // Could use a MudBlazor Snackbar or other notification system
            if (string.IsNullOrEmpty(errorMessage) || Snackbar == null) return;

            Snackbar.Configuration.PositionClass = Defaults.Classes.Position.BottomCenter;
            Snackbar.Add(errorMessage, Severity.Error, config =>
            {
                config.Icon = Icons.Material.Outlined.Error;
            });
        }

        /// <summary>
        /// Checks if any validation flag is active
        /// </summary>
        private bool IsAnyValidationFlagTrue()
        {
            return IsErrorForProperName || IsErrorForPrice || IsErrorForProperSKU;
        }

        /// <summary>
        /// Resets all validation flags
        /// </summary>
        private void ResetErrorFlags()
        {
            IsErrorForProperName = false;
            IsErrorForPrice = false;
            IsErrorForProperSKU = false;
        }

        /// <summary>
        /// Handles the cancel button click event
        /// </summary>
        private void OnClickOfCancelButton()
        {
            MudDialog.Close();
        }
    }
}