using Common.Utility.Barcode.Policy;
using Common.Utility.Models.Inventory.Item;
using EmbeddedApiInterface.Requests;
using EmbeddedApiInterface.Service;
using Microsoft.AspNetCore.Components;
using Microsoft.AspNetCore.Components.Web;
using Microsoft.JSInterop;
using MudBlazor;
using MudBlazor.Utilities;
using Nextended.Core.Extensions;
using SharpCompress;
using StoreApi;
using StoreInterface.Enums;
using StoreInterface.Models.Image;
using StoreInterface.Models.Item;
using StoreInterface.Models.Location;
using StoreInterface.Models.TaxClass;
using StoreInterface.Models.Tenant;
using StoresUI.Shared.Resources;
using StoresUI.Shared.Utils;
using StoresUI.Shared.Validator.Item;
using StoreUI.Pages.Components.Common;
using StoreUI.Pages.Interfaces;
using StoreUI.Pages.Navigation;
using StoreUI.Pages.Pages.Base;
using StoreUI.Pages.Pages.CommonComponents;
using StoreUI.Pages.Pages.CommonComponents.SharableImageLibrary;
using StoreUI.Pages.Services;
using StoreUI.Pages.Utils;
using System.Text.RegularExpressions;
using FileUpload = Common.Utility.Models.ScreenLayoutModels.FileUpload;

namespace StoreUI.Pages.Pages.InventoryFeature.Items
{
    public partial class AddItemLayout: AuthPageBase, IDisposable
    {
        [Inject] IDialogService DialogService { get; set; }
        [Inject] IJSRuntime? JSRuntime { get; set; }
        [Inject] IBarcodeHelper BarcodeHelper { get; set; }
        [Inject] IBackgroundSyncQueue SyncQueue { get; set; } = default!;

        /// <summary>
        /// This param is added as Id to the attribute and values as the same
        /// value is also bound with the DropZone to identify the content
        /// which is present in respective zones.
        ///
        /// This param is used when there needs to change the dropzone. As of now
        /// It is not changing, kept this param as there would be no need to go
        /// at every Id set up.
        /// </summary>
        int IdForDrag = 1;

        /// <summary>
        /// This param is bound as reference to the MudDropZone.
        ///
        /// MudDropZone has issue of state refresh which do not renders
        /// the updated data on the UI.
        ///
        /// For it, we need to manually refresh the entire drop container
        /// for latest UI update.
        /// </summary>
        public MudDropContainer<AttributesAndValue> DropContainer;

        /// <summary>
        /// This param is used for showing the validation on Tab of
        /// Item Details.
        ///
        /// This flag will trigger if any field under Item Details tab
        /// has issue.
        /// </summary>
        private bool IsErrorAtItemDetails = false;

        /// <summary>
        /// This param is used for showing the validation on Tab of
        /// Modifiers.
        ///
        /// This flag will trigger if any field under Modifiers tab
        /// has issue.
        /// </summary>
        private bool IsErrorAtModifiers = false;

        /// <summary>
        /// This param is used for showing the validation on Tab of
        /// Manage by location.
        ///
        /// This flag will trigger if any field under Manage by location tab
        /// has issue.
        /// </summary>
        private bool IsErrorAtManageByLocation = false;

        /// <summary>
        /// This param is used for showing the validation on Tab of
        /// Variants.
        ///
        /// This flag will trigger if any field under Variants tab
        /// has issue.
        /// </summary>
        private bool IsErrorAtVariants = false;

        /// <summary>
        /// This param is used for validation for the field of Name.
        /// 
        /// This flag will trigger if field is empty or contains invalid 
        /// characters except - _ : ; ' “ . ( ) 
        /// </summary>
        private bool IsErrorForProperName = false;

        /// <summary>
        /// This param is used for validation for the field of Description.
        /// 
        /// This flag will trigger if field contains invalid 
        /// characters except - _ : ; ' “ . ( ) 
        /// </summary>
        private bool IsErrorForProperDescription = false;

        /// <summary>
        /// This param is used for validation for the field of Additional Info.
        /// 
        /// This flag will trigger if field contains invalid 
        /// characters except - _ : ; ' “ . ( ) 
        /// </summary>
        private bool IsErrorForProperAdditionalInfo = false;

        /// <summary>
        /// This param is used for validation for the field of Category.
        /// 
        /// This flag will trigger if field contains invalid 
        /// characters except - _ : ; ' “ . ( ) 
        /// </summary>
        private bool IsErrorForProperCategory = false;

        /// <summary>
        /// This param is used for validation for the field of Unit.
        /// 
        /// This flag will trigger if field contains invalid 
        /// characters except - _ : ; ' “ . ( ) 
        /// </summary>
        private bool IsErrorForProperUnit = false;

        /// <summary>
        /// This param is used for validation for the field of Brand.
        /// 
        /// This flag will trigger if field contains invalid 
        /// characters except - _ : ; ' “ . ( ) 
        /// </summary>
        private bool IsErrorForProperBrand = false;

        /// <summary>
        /// This param is used for validation for the field of Price.
        /// 
        /// This flag will trigger if field contains non numeric character
        /// or exceeds in amount from range of 0-99999.99
        /// </summary>
        private bool IsErrorForPrice = false;

        /// <summary>
        /// This param is used for validation for the field of Total Quantity.
        /// 
        /// This flag will trigger if field contains non numeric character
        /// or exceeds in amount from range of 1-99999
        /// </summary>
        private bool IsErrorForTotalQuantity = false;

        /// <summary>
        /// This param is used for validation for the field of Reorder Point.
        /// 
        /// This flag will trigger if field contains non numeric character
        /// or exceeds in amount from range of 1-99999
        /// </summary>
        private bool IsErrorForReorderPoint = false;

        /// <summary>
        /// This param is used for checkbox value.
        /// 
        /// true : If Tracking the inventory
        /// false: If Not Tracking the inventory.
        /// </summary>
        private bool IsTrackInventoryChecked = false;

        /// <summary>
        /// This param is used for validation for the field of SKU.
        /// 
        /// This flag will trigger if field contains any characters except
        /// alphanumeric and "-"
        /// </summary>
        private bool IsErrorForProperSKU = false;

        /// <summary>
        /// This param is used for showing validation message for the field 
        /// of SKU.
        /// 
        /// This flag will show the error on field.
        /// </summary>
        private string IsErrorForProperSKUMsg = string.Empty;

        /// <summary>
        /// This param is used for validation for the field of Barcode.
        /// 
        /// This param is being passed in the common component of Barcode to
        /// trigger the validation UI on text field.
        /// 
        /// This flag will trigger if field contains any non numeric characters
        /// </summary>
        private bool IsErrorForProperBarcode { get; set; } = false;

        /// <summary>
        /// This param is used to contain the message which will be carried
        /// along with the validation trigger flag for the barcode.
        /// 
        /// This param is used in the UI of General component to show the 
        /// message.
        /// </summary>
        private string IsErrorForProperBarcodeMsg = string.Empty;

        /// <summary>
        /// This param is used to mark the barcode field ready only in the case 
        /// where either barcode is scanned or generated.
        /// 
        /// in other cases user will be allowed to insert the barcode text e.g.
        /// Clearing the barcode data post scan or generate.
        /// </summary>
        private bool IsBarcodeFieldReadyOnly = false;

        /// <summary>
        /// This parameter is used to store the error message for locations in 
        /// the variant section.
        /// 
        /// This parameter holds the error message string that is displayed when
        /// there is an issue with the locations in the variant section.
        /// It is used to provide feedback to the user about any validation errors
        /// or issues related to the locations in the variant section.
        /// </summary>
        private string ErrorMsgForLocationsInVariant = string.Empty;

        /// <summary>
        /// This button reference is used to focus on.
        /// 
        /// this focus can help in keeping the screen to the bottom part
        /// when user taps on +Add Attriute button.
        /// </summary>
        private MudButton? configureVariantsButton;

        /// <summary>
        /// this button reference is used in mobile device
        /// to focus on the bottom part of the screen.
        ///
        /// this focus will trigger based on click of the
        /// add attribute button.
        /// </summary>
        private MudButton? bottomComponent;

        /// <summary>
        /// This param is referenced for the div to manually scroll up the screen
        /// upon performing some action. It is used in JavaScript.
        /// </summary>
        private ElementReference rootLayout;

        /// <summary>
        /// This param is used to contain the old Attribute and values list.
        /// 
        /// Based on the values stored in it, it can be used to match the old values.
        /// </summary>
        private List<AttributesAndValue> OldAttributeAndValueList = new List<AttributesAndValue>();

        /// <summary>
        /// This param is used to store list of locations which comes from LocationSearch API 
        /// </summary>
        private List<LocationModel> LocationList = new List<LocationModel>();

        private List<LocationModel> NonUpdatingLocationList = new List<LocationModel>();

        /// <summary>
        /// This param is use to show/display name of the location on selected locations dropdown 
        /// </summary>
        private Func<LocationModel, string> LocationDisplayFunc => value => (value.Name) ?? string.Empty;

        /// <summary>
        /// Gets or sets the list of selected locations.
        /// </summary>
        private List<LocationModel> SelectedLocation { get; set; } = [];

        /// <summary>
        /// This param contains the old variants list.
        /// 
        /// Useful for matching the old variants in edit flow when user changes
        /// any values in the UI. 
        /// </summary>
        private List<VariantsList> OldVariantsList = new List<VariantsList>();

        /// <summary>
        /// This param is used to reference the Values text box.
        /// 
        /// The value inside the textbox of Attributes and values section was
        /// not clearing upon hitting the enter button especially in the mobile
        /// hence bound this param with Text field of Values and clearing it upon
        /// Enter key detection.
        /// </summary>
        private MudTextField<string>? ValueInsertField;

        /// <summary>
        /// This param is used to reference the Values text box.
        ///
        /// The value inside the textbox of Attributes and values section was
        /// not clearing upon hitting the enter button especially in the mobile
        /// hence bound this param with Text field of Values and clearing it upon
        /// Enter key detection.
        /// </summary>
        private MudTextField<string>? ValueInsertFieldMobile;

        /// <summary>
        /// This param is used to handle the case where user needs to be prompted
        /// with warning dialog for changes in the attribute i.e. either add attribute
        /// or remove attribute.
        /// 
        /// This flag is useful in the edit flow and not in the add Item flow.
        /// </summary>
        private bool IsShowAttributeDialog = false;

        /// <summary>
        /// This param is bound with the field's Error Text to be shown
        /// in case respective validation flag is trigger.
        /// 
        /// Upon setting of flag IsErrorForProperName to true will make the
        /// text set in this param visible as error text on the field of Name.
        /// </summary>
        private string NameFieldValidationMessage = string.Empty;

        /// <summary>
        /// This param is bound with the field's Error Text to be shown
        /// in case respective validation flag is trigger.
        /// 
        /// Upon setting of flag IsErrorForProperDescription to true will make the
        /// text set in this param visible as error text on the field of Description.
        /// </summary>
        private string DescFieldValidationMessage = string.Empty;

        /// <summary>
        /// This param is bound with the field's Error Text to be shown
        /// in case respective validation flag is trigger.
        /// 
        /// Upon setting of flag IsErrorForProperAdditionalInfo to true 
        /// will make the text set in this param visible as error text 
        /// on the field of Additional Info.
        /// </summary>
        private string AdditionalInfoFieldValidationMsg = string.Empty;

        /// <summary>
        /// This param is bound with the field's Error Text to be shown
        /// in case respective validation flag is trigger.
        /// 
        /// Upon setting of flag IsErrorForTotalQuantity to true 
        /// will make the text set in this param visible as error text 
        /// on the field of Total Quantity.
        /// </summary>
        private string TotalQuantityFieldValidationMsg = string.Empty;

        /// <summary>
        /// This param is bound with the field's Error Text to be shown
        /// in case respective validation flag is trigger.
        /// 
        /// Upon setting of flag IsErrorForReorderPoint to true 
        /// will make the text set in this param visible as error text 
        /// on the field of Reorder point.
        /// </summary>
        private string ReorderPointFieldValidationMsg = string.Empty;

        /// <summary>
        /// This param is bound with the field's Error Text to be shown
        /// in case respective validation flag is trigger.
        /// 
        /// Upon setting of flag IsErrorForPrice to true 
        /// will make the text set in this param visible as error text 
        /// on the field of Price.
        /// </summary>
        private string PriceFieldValidationMsg = string.Empty;

        /// <summary>
        /// This param is bound with the Category field to obtain the reference
        /// of UI component.
        /// 
        /// This is used for obtaining the latest text data from field and use as 
        /// joint string with +Add in the dropdown.
        /// </summary>
        private MudAutocomplete<string>? CategoryAutoCompleteField;

        /// <summary>
        /// This param is bound with the Unit field to obtain the reference
        /// of UI component.
        /// 
        /// This is used for obtaining the latest text data from field and use as 
        /// joint string with +Add in the dropdown.
        /// </summary>
        private MudAutocomplete<string>? UnitAutoCompleteField;

        /// <summary>
        /// This param is bound with the Brand field to obtain the reference
        /// of UI component.
        /// 
        /// This is used for obtaining the latest text data from field and use as 
        /// joint string with +Add in the dropdown.
        /// </summary>
        private MudAutocomplete<string>? BrandAutoCompleteField;

        /// <summary>
        /// This param is bound with the Brand field to obtain the reference
        /// of UI component.
        /// 
        /// This is used for obtaining the latest text data from field and use as 
        /// joint string with +Add in the dropdown.
        /// </summary>
        private MudAutocomplete<string>? MerchantAutoCompleteField;

        private List<string> deletedImageId = new List<string>();

        public List<FileUpload> ItemGroupImagesWebApp  = new();

        public int MaxSelectableImages = 5;

        public bool IsImageLoading { get; set; } = false;

        /// <summary>
        /// This will either enable or disable the input field of the Add Item form.
        /// </summary>
        public bool AllowEdiItemField { get; set; } = true;

        /// <summary>
        /// This param is bound with the Category field's data.
        /// 
        /// This will provide the entered user's text in the param.
        /// Param is essential as It will check for the selected "+Add" 
        /// option from the listing and will show the dialog of Add entity.
        /// </summary>
        private string selectedCategoryName = string.Empty;
        public string SelectedCategoryName
        {
            get
            {
                return selectedCategoryName;
            }
            set
            {
                IsErrorForProperCategory = false;
                if(value != null  && value.Contains(Strings.AddNew))
                {
                    selectedCategoryName = string.Empty;
                    InvokeAsync(StateHasChanged);
                    OnClickOfAddNewCategory(GetUserNewlyTypedData(value));
                }
                else 
                {
                    var selectedCategory = CategoryList
            .FirstOrDefault(c => string.Equals(c?.Name, value?.Trim()));

                    if (selectedCategory is not null)
                    {
                        selectedCategoryName = value;
                        ItemData.CategoryId = selectedCategory.CategoryId ?? string.Empty;
                        ItemData.CategoryName = value;

                        if (!selectedCategory.MerchantKey.IsNullOrEmpty())
                        {
                            var categoryMerchant = MerchantList.FirstOrDefault(merchant => string.Equals( merchant?.MerchantKey, selectedCategory?.MerchantKey.Trim()));
                            if(categoryMerchant != null)
                            {
                                SelectedMerchantName = AddCategoryDefaultMerchant(categoryMerchant);
                            } else
                            {
                                SelectedMerchantName = AddTenantDefaultMerchant();
                            }
                           
                        } else
                        {
                            SelectedMerchantName = AddTenantDefaultMerchant();
                        }

                            InvokeAsync(StateHasChanged);
                    }
                }
            }
        }

        private Breakpoint CurrentBreakpoint { get; set; }

        private void OnBreakpointChanged(Breakpoint breakpoint)
        {
            CurrentBreakpoint = breakpoint;
        }

        /// <summary>
        /// This param is bound with the Merchant field's data.
        /// 
        /// This will provide the entered user's text in the param.
        /// Param is essential as It will check for the selected "+Add" 
        /// option from the listing and will show the dialog of Add entity.
        /// </summary>
        private string selectedMerchantName = string.Empty;
        public string SelectedMerchantName
        {
            get
            {
                return selectedMerchantName;
            }
            set
            {
                selectedMerchantName = value;
                ItemData.MerchantKey = MerchantList.FirstOrDefault(Item => Item.MerchantName == value)?.MerchantKey ?? string.Empty;
                ItemData.MerchantName = value;
            }
        }

        private string selectedTaxClass = string.Empty;
        /// <summary>
        /// Gets or sets the selected tax class name for the item.
        /// <para>
        /// <b>What is this param:</b> This property holds the name of the currently selected tax class from the available tax class list.
        /// </para>
        /// <para>
        /// <b>What is use of this param:</b> 
        /// When set, it updates the <c>ItemData.TaxClassId</c> property with the corresponding tax class ID from <c>TaxClassList</c>.
        /// This ensures that the selected tax class is properly associated with the item being created or edited.
        /// </para>
        /// <para>
        /// <b>Where it is being used:</b> 
        /// This property is used in the UI for binding the tax class selection field (such as an autocomplete or dropdown).
        /// It is also referenced in the item save and validation logic to ensure the correct tax class is applied to the item.
        /// </para>
        /// </summary>
        public string SelectedTaxClass
        {
            get
            {
                return selectedTaxClass;
            }
            set
            {
                selectedTaxClass = value;
                ItemData.TaxClassId = TaxClassList.FirstOrDefault(item => item.Name == value)?.TaxClassId ?? string.Empty;
            }
        }

        /// <summary>
        /// This param is bound with the Unit field's data.
        /// 
        /// This will provide the entered user's text in the param.
        /// Param is essential as It will check for the selected "+Add" 
        /// option from the listing and will show the dialog of Add entity.
        /// </summary>
        private string selectedUnitName = string.Empty;
        public string SelectedUnitName
        {
            get
            {
                return selectedUnitName;
            }
            set
            {
                IsErrorForProperUnit = false;
                if (value != null && value.Contains(Strings.AddNew))
                {
                    selectedUnitName = string.Empty;
                    InvokeAsync(StateHasChanged);
                    OnClickOfAddNewUnit(GetUserNewlyTypedData(value));
                }
                else
                {
                    selectedUnitName = value;
                    ItemData.UnitId = UnitList.FirstOrDefault(Item => $"{Item.Name} - {Item.Abbreviation}" == value)?.UnitId ?? string.Empty;
                    ItemData.UnitName = value?.Split('-')[0].Trim() ?? string.Empty;
                    ItemData.UnitAbbreviation = value?.Split('-')[1].Trim() ?? string.Empty;
                    InvokeAsync(StateHasChanged);
                }
            }
        }

        /// <summary>
        /// This param is bound with the Brand field's data.
        /// 
        /// This will provide the entered user's text in the param.
        /// Param is essential as It will check for the selected "+Add" 
        /// option from the listing and will show the dialog of Add entity.
        /// </summary>
        private string selectedBrandName = string.Empty;
        public string SelectedBrandName
        {
            get
            {
                return selectedBrandName;
            }
            set
            {
                IsErrorForProperBrand = false;
                if (value != null && value.Contains(Strings.AddNew))
                {
                    selectedBrandName = string.Empty;
                    InvokeAsync(StateHasChanged);
                    OnClickOfAddNewBrand(GetUserNewlyTypedData(value));
                }
                else
                {
                    selectedBrandName = value;
                    ItemData.BrandId = BrandList.FirstOrDefault(Item => Item.Name == value)?.BrandId ?? string.Empty;
                    ItemData.BrandName = value;
                    InvokeAsync(StateHasChanged);
                }
            }
        }

        /// <summary>
        /// This param is bound with the UI Check box of track inventory.
        /// 
        /// This param is used instead of ItemData model bool because there
        /// is case to handle the validation flag marking the field under 
        /// track inventory to false when checkbox is unchecked.
        /// </summary>
        private bool isTrackingInventory = false;
        public bool IsTrackingInventory
        {
            get => isTrackingInventory;
            set
            {
                if(IsErrorForReorderPoint || IsErrorForTotalQuantity)
                {
                    IsErrorForTotalQuantity = false;
                    IsErrorForReorderPoint = false;
                }
                isTrackingInventory = value;
                ItemData.TrackInventory = value;
            }
        }

        private bool isItemTaxable = false;
        /// <summary>
        /// Gets or sets the taxable status of the item.
        /// <para>
        /// <b>What is this param:</b> This property indicates whether the item is taxable (true) or not (false).
        /// </para>
        /// <para>
        /// <b>What is use of this param:</b> 
        /// When set, it updates the <c>ItemData.Taxable</c> property and, if set to true and no tax class is selected, assigns the default tax class.
        /// It also triggers a UI refresh to reflect the change.
        /// </para>
        /// <para>
        /// <b>Where it is being used:</b> 
        /// This property is used in the UI for binding the taxable checkbox or toggle.
        /// It is also referenced in the item save and validation logic to ensure the correct taxable status is applied to the item.
        /// </para>
        /// </summary>
        public bool IsItemTaxable
        {
            get => isItemTaxable;
            set
            {
                isItemTaxable = value;
                ItemData.Taxable = value;
                if (value == true && SelectedTaxClass.IsNullOrEmpty())
                {
                    SelectedTaxClass = GetDefaultTaxClass();
                }
                InvokeAsync(StateHasChanged);
            }
        }

        /// <summary>
        /// This param is used to contain the final data entered by the user.
        /// 
        /// ItemInventory instance's variables are already bound in the UI to 
        /// write the data inserted by user directly in the model.
        /// 
        /// Params of this class is used for validation verification at the time
        /// of saving the Item.
        /// 
        /// This instance will get filled through the API to show the prefilled data
        /// in the form.
        /// </summary>
        private ItemInventory ItemData = new ItemInventory();

        /// <summary>
        /// This param contains the data of Old Item details.
        /// 
        /// This is useful for matching the data for any changes in the 
        /// model and based on that, trigger the unsaved changes dialog.
        /// </summary>
        private ItemInventory OldItemData = new ItemInventory();

        /// <summary>
        /// This param is used for updating the UI forcefully as in Mobile
        /// APK, even if data bound with UI is cleared, UI still holds visuals
        /// of previously inserted data.
        ///
        /// This flag is used to refresh the UI component of Values section
        /// forcefully.
        /// </summary>
        private bool showInputValueField = true;

        /// <summary>
        /// This param is used to convey the object from other screen in the form of Json format.
        /// </summary>
        [Parameter]
        public string ItemId { get; set; } = string.Empty;
        [Parameter]
        public string ActionType { get; set; } = string.Empty;

        private decimal? price;
        private decimal? Price
        {
            get
            {
                return price;
            }
            set
            {
                price = value;
                ItemData.Price = (decimal)(value != null ? value : default(decimal));
            }
        }

        /// <summary>
        /// Gets or sets the list of categories available for item selection.
        /// <para>
        /// <b>What is this param:</b> This parameter holds a list of <see cref="CategoryModel"/> objects representing all available categories that can be assigned to an item.
        /// </para>
        /// <para>
        /// <b>What is use of this param:</b> It is used to populate category selection controls (such as autocomplete or dropdown) in the UI, and to look up category details when saving or editing an item.
        /// </para>
        /// <para>
        /// <b>Where it is being used:</b> This parameter is used throughout the Add/Edit Item workflow, including category search, selection, validation, and when constructing API requests for item creation or update.
        /// </para>
        /// </summary>
        private List<CategoryModel> CategoryList = [];

        /// <summary>
        /// Gets or sets the list of brands available for item selection.
        /// <para>
        /// <b>What is this param:</b> This parameter holds a list of <see cref="BrandModel"/> objects representing all available brands that can be assigned to an item.
        /// </para>
        /// <para>
        /// <b>What is use of this param:</b> It is used to populate brand selection controls in the UI, provide brand suggestions, and to look up brand details when saving or editing an item.
        /// </para>
        /// <para>
        /// <b>Where it is being used:</b> This parameter is used in brand autocomplete, validation, and when constructing API requests for item creation or update.
        /// </para>
        /// </summary>
        private List<BrandModel> BrandList = [];

        /// <summary>
        /// Gets or sets the list of units available for item selection.
        /// <para>
        /// <b>What is this param:</b> This parameter holds a list of <see cref="UnitModel"/> objects representing all available units that can be assigned to an item.
        /// </para>
        /// <para>
        /// <b>What is use of this param:</b> It is used to populate unit selection controls in the UI, provide unit suggestions, and to look up unit details when saving or editing an item.
        /// </para>
        /// <para>
        /// <b>Where it is being used:</b> This parameter is used in unit autocomplete, validation, and when constructing API requests for item creation or update.
        /// </para>
        /// </summary>
        private List<UnitModel> UnitList = [];

        /// <summary>
        /// Gets or sets the list of tax classes available for item selection.
        /// <para>
        /// <b>What is this param:</b> This parameter holds a list of <see cref="TaxClassModel"/> objects representing all available tax classes that can be assigned to an item.
        /// </para>
        /// <para>
        /// <b>What is use of this param:</b> It is used to populate tax class selection controls in the UI, provide tax class suggestions, and to look up tax class details when saving or editing an item.
        /// </para>
        /// <para>
        /// <b>Where it is being used:</b> This parameter is used in tax class autocomplete, validation, and when constructing API requests for item creation or update.
        /// </para>
        /// </summary>
        private List<TaxClassModel> TaxClassList = [];

        /// <summary>
        /// Gets or sets the list of merchants available for item selection.
        /// <para>
        /// <b>What is this param:</b> This parameter holds a list of <see cref="TenantMerchantModel"/> objects representing all available merchants that can be associated with an item or category.
        /// </para>
        /// <para>
        /// <b>What is use of this param:</b> It is used to populate merchant selection controls in the UI, provide merchant suggestions, and to look up merchant details when saving or editing an item or category.
        /// </para>
        /// <para>
        /// <b>Where it is being used:</b> This parameter is used in merchant autocomplete, validation, and when constructing API requests for item or category creation or update.
        /// </para>
        /// </summary>
        private List<TenantMerchantModel> MerchantList = [];

        /// <summary>
        /// Gets or sets the list of merchants available for new category creation.
        /// <para>
        /// <b>What is this param:</b> This parameter holds a list of <see cref="TenantMerchantModel"/> objects specifically used when adding a new category, to allow selection of a merchant for the new category.
        /// </para>
        /// <para>
        /// <b>What is use of this param:</b> It is used to populate the merchant selection control in the "Add Category" dialog, ensuring the user can assign a merchant to the new category.
        /// </para>
        /// <para>
        /// <b>Where it is being used:</b> This parameter is used in the dialog for adding a new category, and when constructing API requests for category creation.
        /// </para>
        /// </summary>
        private List<TenantMerchantModel> MerchantListForNewCategory = [];

        /// <summary>
        /// This param is bound with th question of optional field.
        ///
        /// Using this flag, additional optional fields will be visible if
        /// flag is set to true else it will go invisble.
        /// </summary>
        private bool IsOptionalFieldExpandedMobile = false;

        /// <summary>
        /// Gets the CSS class string for centering content horizontally.
        /// 
        /// <para>
        /// <b>What is this param:</b> This is a read-only property that returns a CSS class string.
        /// </para>
        /// 
        /// <para>
        /// <b>What is use of this param:</b> 
        /// It is used to apply horizontal centering styles to UI elements by combining
        /// the "justify-content-center" and "justify-items-center" CSS classes.
        /// </para>
        /// 
        /// <para>
        /// <b>Where it is being used:</b> This property is used in the UI markup to style components that require horizontal centering.
        /// </para>
        /// 
        /// </summary>
        private string CenterHorizontalStyle => new CssBuilder()
            .AddClass("justify-content-center")
            .AddClass("justify-items-center")
            .ToString();

        /// <summary>
        /// Gets the CSS class string for the checkbox text style.
        /// 
        /// <para>
        /// <b>What is this param:</b> This is a read-only property that returns a CSS class string.
        /// </para>
        /// <para>
        /// <b>What is use of this param:</b> It is used to apply the "checkbox-text-style" CSS class to checkbox text elements for consistent styling.
        /// </para>
        /// <para>
        /// <b>Where it is being used:</b> This property is used in the UI markup to style the text associated with checkboxes.
        /// </para>
        /// </summary>
        private string CheckBoxTextStyle => new CssBuilder()
            .AddClass("checkbox-text-style")
            .ToString();

        /// <summary>
        /// Gets the CSS class string for the tax field label.
        /// 
        /// <para>
        /// <b>What is this param:</b> This is a read-only property that returns a CSS class string for the tax field label.
        /// </para>
        /// <para>
        /// <b>What is use of this param:</b> 
        /// It is used to apply specific font weight and opacity styles to the tax field label, depending on whether the item is taxable.
        /// </para>
        /// <para>
        /// <b>Where it is being used:</b> 
        /// This property is used in the UI markup to style the label of the tax class selection field.
        /// </para>
        /// </summary>
        private string TaxFieldLabelClass => new CssBuilder()
            .AddClass("font-14-weight-700")
            .AddClass("opacity-half", !IsItemTaxable)
            .ToString();

        /// <summary>
        /// Gets the CSS class string for the tax field input.
        /// 
        /// <para>
        /// <b>What is this param:</b> This is a read-only property that returns a CSS class string for the tax field input component.
        /// </para>
        /// <para>
        /// <b>What is use of this param:</b> 
        /// It is used to apply font weight, custom text field, and opacity styles to the tax field input, depending on whether the item is taxable and if editing is allowed.
        /// </para>
        /// <para>
        /// <b>Where it is being used:</b> 
        /// This property is used in the UI markup to style the input component for selecting the tax class.
        /// </para>
        /// </summary>
        private string TaxFieldClass => new CssBuilder("font-14-weight-400")
            .AddClass("add-item-text-field", GetNotAllowEdiItemField())
            .AddClass("opacity-half", !IsItemTaxable && !GetNotAllowEdiItemField())
            .ToString();

        /// <summary>
        /// Gets the CSS class string for the inventory field input.
        /// <para>
        /// <b>What is this param:</b> This is a read-only property that returns a CSS class string for the inventory field input component.
        /// </para>
        /// <para>
        /// <b>What is use of this param:</b> 
        /// It is used to apply font weight, custom text field, and opacity styles to the inventory field input, depending on whether inventory tracking is enabled and if editing is allowed.
        /// </para>
        /// <para>
        /// <b>Where it is being used:</b> 
        /// This property is used in the UI markup to style the input component for inventory-related fields such as quantity and reorder point.
        /// </para>
        /// </summary>
        private string InventoryFieldClass => new CssBuilder("font-14-weight-400")
            .AddClass("add-item-text-field", GetNotAllowEdiItemField())
            .AddClass("opacity-half", !IsTrackingInventory && !GetNotAllowEdiItemField())
            .ToString();

        /// <summary>
        /// Gets the CSS class string for the total quantity and reorder point label.
        /// <para>
        /// <b>What is this param:</b> This is a read-only method that returns a CSS class string for the label of total quantity and reorder point fields.
        /// </para>
        /// <para>
        /// <b>What is use of this param:</b> 
        /// It is used to apply font weight, margin, padding, opacity, and required field styles to the label, depending on whether inventory tracking is enabled and if the field is required.
        /// </para>
        /// <para>
        /// <b>Where it is being used:</b> 
        /// This method is used in the UI markup to style the labels for the total quantity and reorder point fields in the inventory section.
        /// </para>
        /// </summary>
        private string TotalQuantityReOrderPointLabelClass(bool isRequired) => new CssBuilder()
            .AddClass("font-14-weight-700")
            .AddClass("mt-3")
            .AddClass("padding-left-6")
            .AddClass("opacity-half", !IsTrackingInventory)
            .AddClass("required", isRequired && IsTrackingInventory)
            .ToString();

        /// <summary>
        /// This method is bound with the mobile screen size view of
        /// layout.
        ///
        /// This method will receive callback on click of question of optional
        /// fields.
        /// </summary>
        private void ExpandOrCollapseOptionalFieldInMobile()
        {
            IsOptionalFieldExpandedMobile = !IsOptionalFieldExpandedMobile;
            InvokeAsync(StateHasChanged);
        }

        /// <summary>
        /// This method will navigate the user back to previous screen.
        /// </summary>
        private async void OnBackClick()
        {
            OnClickOfCancelButton();
            //await JsRuntime.InvokeVoidAsync("history.back");
        }

        /// <summary>
        /// This will check if the current action is Edit.
        /// </summary>
        /// <returns></returns>
        public bool IsActionEdit() => ActionType!=null && ActionType.Equals(Routes.Actions.Edit, StringComparison.OrdinalIgnoreCase);



        /// <summary>
        /// This will check if the current ItemId is Add irrespective of lower/upper case.
        /// </summary>
        /// <returns>Bool</returns>
        public bool IsItemIdAdd() => ItemId.Equals("add", StringComparison.OrdinalIgnoreCase);

        /// <summary>
        /// Save Button Only Enable if following
        /// #add  exist in url path with create permission.
        /// #actionEdit exist like ItemId/edit 
        /// #EditOrCreate Permission and user clicked edit.
        /// </summary>
        /// <returns>Bool</returns>
        private bool IsShowSave() => (IsItemIdAdd() && HasItemCreatePermission) || 
            (IsActionEdit() && HasItemEditPermission) ||
            (AllowEdiItemField && HasItemCreateOrEditPermission);

        public bool GetNotAllowEdiItemField()
        {
            return !AllowEdiItemField;
        }

        /// <summary>
        /// This method is called upon Initialization of screen.
        /// </summary>
        protected override async Task OnAuthenticatedInitializedAsync()
        {
            if (MainLayout != null)
            {
                MainLayout.AppBarTitle = Strings.AddItem;
            }

            InitializePermissionFlags();
           
            BarcodeHelper.BarcodeResultHandler += BarcodeHelper_ScannedBarcodeResultHandler;
            SetLoading();
            await GetMerchantsList();
            await GetLocationsList();
            await InvokeAsync(async () =>
            {
                await LoadInitialData();  
            });
            if (!string.IsNullOrEmpty(ItemId))
            {
                if (!ItemId.Equals("add", StringComparison.OrdinalIgnoreCase)) {
                   await GetItemDetail();
                }
                InitializeAttributeAndValues();
            }
            
            SetLoading(false);
        }
        /// <summary>
        /// This will fetch Item Detail when it is in edit mode.
        /// </summary>
        private async Task GetItemDetail()
        {
            await Task.Run(async() => {
                var request = new ItemIdRequest()
                {
                    ItemId = ItemId,
                };
                ResponseWrapper<ItemModel> responseWrapper = await TerminalData.DataApi.ItemGet(request, true);
                if (responseWrapper != null && responseWrapper.IsSuccess && responseWrapper.Data != null)
                {
                    await LoadItemData(responseWrapper.Data);
                    RemoveAddedLocationsFromLocationList(OldItemData.Locations ?? []);
                    if (OldItemData != null)
                    {
                        ItemData = OldItemData.Clone();
                        Price = Utilities.GetFormatedDecimalPrice(OldItemData.Price);
                        IsTrackingInventory = ItemData.TrackInventory && ItemData.VariantsList.IsNullOrEmpty();
                        IsItemTaxable = ItemData.Taxable;
                        SelectedBrandName = GetBrandName(ItemData.BrandId, ItemData.BrandName);
                        SelectedCategoryName = GetCategoryName(ItemData.CategoryId, ItemData.CategoryName);
                        SelectedUnitName = GetUnitName(ItemData.UnitId, ItemData.UnitName, ItemData.UnitAbbreviation);
                        SelectedMerchantName = GetMerchantName(ItemData.MerchantKey, ItemData.MerchantName);
                        SelectedTaxClass = GetTaxClassName(ItemData.TaxClassId, ItemData.Taxable);
                        IsShowAttributeDialog = true;
                        IsBarcodeFieldReadyOnly = !ItemData.Barcode.IsNullOrEmpty();
                    }
                    if (ItemData.AttributesAndValues != null)
                    {
                        OldAttributeAndValueList = ItemData.AttributesAndValues.Clone();
                    }
                    if (ItemData.VariantsList != null)
                    {
                        OldVariantsList = ItemData.VariantsList.Clone();
                    }
                    
                }
                else
                {
                    await ShowDialog(Strings.Error, responseWrapper?.Error?.Message ?? Strings.SomethingWentWrong, false, Strings.Ok, null);
                }
            });
        }

        public void OnClickOfEditButton()
        {
            try { 
            AllowEdiItemField = true;
            //InvokeAsync(StateHasChanged);
            DropContainer.Refresh();
            }catch(Exception e)
            {
                Console.WriteLine(e.Message);
            }
        }

        /// <summary>
        /// Checks if the current user has the specified permission.
        /// </summary>
        public bool HasPermission(Permission permission)
        {
            return PermissionUtils.Instance.HasPermission(permission);
        }

        /// <summary>
        /// Checks if the current user has any of the specified permissions.
        /// </summary>
        public bool HasAnyPermission(params Permission[] permissions) =>   PermissionUtils.Instance.HasAnyPermission(permissions);

        /// <summary>
        /// Checks if the current user has permission to create items.
        /// </summary>
        public bool HasItemCreatePermission { get; private set; }
        /// <summary>
        /// Checks if the current user has permission to edit items.
        /// </summary>
        public bool HasItemEditPermission { get; private set; }
        /// <summary>
        /// Checks if the current user has permission to delete items.
        /// </summary>
        public bool HasItemDeletePermission { get; private set; }
        /// <summary>
        /// Checks if the current user has permission to view items.
        /// </summary>
        public bool HasItemViewPermission { get; private set; }


        public bool HasItemEditOrDeletePermission { get; private set; }
        public bool HasItemEditOrDeleteOrViewPermission { get; private set; }

        public bool HasItemCreateOrEditPermission { get; private set; }

        /// <summary>
        /// Caches all permission evaluations once to avoid repeated dataset iteration.
        /// Re-evaluated only on full page refresh (component re-creation).
        /// </summary>
        private void InitializePermissionFlags()
        {
            Task.Run(() => {
                var utils = PermissionUtils.Instance;
                HasItemCreatePermission = utils.HasPermission(Permission.ItemCreate);
                HasItemEditPermission = utils.HasPermission(Permission.ItemEdit);
                HasItemDeletePermission = utils.HasPermission(Permission.ItemDelete);
                HasItemViewPermission = utils.HasPermission(Permission.ItemView);

                HasItemCreateOrEditPermission = HasItemCreatePermission || HasItemEditPermission;
                HasItemEditOrDeletePermission = HasItemEditPermission || HasItemDeletePermission;
                HasItemEditOrDeleteOrViewPermission =
                    HasItemEditPermission || HasItemDeletePermission || HasItemViewPermission;

                var addFlag = (IsItemIdAdd() && HasItemCreatePermission);
                var actionEditFlag = (IsActionEdit() && HasItemEditPermission);

                AllowEdiItemField = addFlag || actionEditFlag;
            });
            
        }


        /// <summary>
        /// This method is used to fetch the Brand name.
        ///
        /// In API for some cases, Brand name comes and in some item
        /// details, Brand Name do not come in API.
        ///
        /// However, every item do get the BrandId regardless of Name
        /// being coming or not. Hence, Added this method to obtain the Brand
        /// Name.
        ///
        /// This is being returned as string to the calling method.
        /// </summary>
        ///
        /// <param name="id">
        /// id is of type string, containing Id of the Brand.
        /// </param>
        ///
        /// <param name="name">
        /// name is of type string, containing name of the Brand.
        /// </param>
        ///
        /// <returns>
        /// This method returns the string data containing the Brand name.
        /// </returns>
        private string GetBrandName(string id, string name)
        {
            if (!id.IsNullOrEmpty())
            {
                var brand = BrandList.FirstOrDefault(brand => brand.BrandId.Equals(id));
                return brand != null ? brand.Name : string.Empty;
            }
            return (!name.IsNullOrEmpty()) ? name : string.Empty;
        }

        /// <summary>
        /// This method is used to fetch the Category name.
        ///
        /// In API for some cases, Category name comes and in some item
        /// details, Category Name do not come in API.
        ///
        /// However, every item do get the CategoryId regardless of Name
        /// being coming or not. Hence, Added this method to obtain the Category
        /// Name.
        ///
        /// This is being returned as string to the calling method.
        /// </summary>
        ///
        /// <param name="id">
        /// id is of type string, containing Keu of the Category.
        /// </param>
        ///
        /// <param name="name">
        /// name is of type string, containing name of the Category.
        /// </param>
        ///
        /// <returns>
        /// This method returns the string data containing the Category name.
        /// </returns>
        private string GetCategoryName(string id, string name)
        {
            if (!id.IsNullOrEmpty())
            {
                var category = CategoryList.FirstOrDefault(category => category.CategoryId.Equals(id));
                if(category != null)
                {
                    return category.Name;
                }
                else
                {
                    var defaultCategory = CategoryList.FirstOrDefault(category => category.Default == true) ?? new();
                    return defaultCategory.Name;
                }
            }
            return name.IsNullOrEmpty() ? string.Empty : name;
        }

        /// <summary>
        /// This method is used to fetch the Unit name.
        ///
        /// In API for some cases, Unit name comes and in some item
        /// details, Unit Name do not come in API.
        ///
        /// However, every item do get the UnitId regardless of Name
        /// being coming or not. Hence, Added this method to obtain the Unit
        /// Name.
        ///
        /// This is being returned as string to the calling method.
        /// </summary>
        ///
        /// <param name="id">
        /// id is of type string, containing Keu of the Unit.
        /// </param>
        ///
        /// <param name="name">
        /// name is of type string, containing name of the Unit.
        /// </param>
        ///
        /// <param name="abbriviation">
        /// abbriviation is of type string, containing abbriviation of the Unit.
        /// </param>
        ///
        /// <returns>
        /// This method returns the string data containing the Unit name and abbriviation.
        /// </returns>
        private string GetUnitName(string id, string name, string abbreviation)
        {
            if (!id.IsNullOrEmpty())
            {
                var unit = UnitList.FirstOrDefault(unit => unit.UnitId.Equals(id));
                if(unit != null)
                {
                    return unit.Name != null && unit.Abbreviation != null ? $"{unit.Name} - {unit.Abbreviation}" : string.Empty;
                }
                else
                {
                    var defaultUnit = UnitList.FirstOrDefault(unit => unit.Default) ?? new();
                    return defaultUnit.Name != null && defaultUnit.Abbreviation != null ? $"{defaultUnit.Name} - {defaultUnit.Abbreviation}" : string.Empty;
                }
            }
            return (name.IsNullOrEmpty() && abbreviation.IsNullOrEmpty()) ? string.Empty : $"{name} - {abbreviation}";
        }

        /// <summary>
        /// <para><b>What is use of this method.</b></para>
        /// This method retrieves the hierarchical list of locations from the backend API (LocationTree),
        /// updates the local in-memory `LocationList` and `NonUpdatingLocationList`, reorders the list
        /// alphabetically and triggers a UI refresh. In case of API error it shows an error dialog.
        /// <para><b>From where it is being called.</b></para>
        /// Called during component initialization (for example in `OnAuthenticatedInitializedAsync`) and any
        /// other flows that require loading or refreshing the application's location tree.
        /// </summary>
        /// <returns>
        /// <para><b>What is the return type of the method</b></para>
        /// A Task representing the asynchronous operation. When the Task completes the `LocationList` and
        /// `NonUpdatingLocationList` will be populated (if the API returned data) and the UI will have been
        /// requested to update via `StateHasChanged`. If the API call fails a message dialog is displayed.
        /// </returns>
        private async Task GetLocationsList()
        {
            try
            {
                ResponseWrapper<List<LocationModel>> responseWrapper = await TerminalData.DataApi.LocationTree(new LocationTreeRequest()
                {
                    IncludeInactive = false,
                });

                if (responseWrapper.IsSuccess)
                {
                  
                    LocationList.Clear();
                    if (responseWrapper.Data?.Any() == true)
                    {
                        LocationList = responseWrapper.Data;
                        NonUpdatingLocationList = responseWrapper.Data.Clone();
                        ReorderLocationList();
                        await InvokeAsync(StateHasChanged);
                    }
                }
                else
                {
                    await DialogService.ShowMessageBox(Strings.Error, responseWrapper.Error.Errors.First().Message, Strings.Ok);
                }
            }
            catch (Exception ex)
            {
                Console.WriteLine(ex.ToString());
            }

        }

        /// <summary>
        /// This method is used to fetch the Merchant name.
        ///
        /// In API for some cases, Merchant name comes and in some item
        /// details, Merchant Name do not come in API.
        ///
        /// However, every item do get the MerchantKey regardless of Name
        /// being coming or not. Hence, Added this method to obtain the Merchant
        /// Name.
        ///
        /// This is being returned as string to the calling method.
        /// </summary>
        ///
        /// <param name="merchantKey">
        /// merchantKey is of type string, containing Keu of the Merchant.
        /// </param>
        ///
        /// <param name="merchantName">
        /// merchantName is of type string, containing name of the Merchant.
        /// </param>
        ///
        /// <returns>
        /// This method returns the string data containing the Merchant name.
        /// </returns>
        private string GetMerchantName(string merchantKey, string merchantName)
        {
            if (!merchantKey.IsNullOrEmpty())
            {
                var merchant = MerchantList.FirstOrDefault(merchant => merchant.MerchantKey.Equals(merchantKey));
                return merchant != null ? merchant.MerchantName : string.Empty;
            } else
            {
                var selectedCategory = CategoryList
          .FirstOrDefault(c => string.Equals(c?.CategoryId, ItemData.CategoryId?.Trim()));

                if (selectedCategory is not null)
                {

                    if (!selectedCategory.MerchantKey.IsNullOrEmpty())
                    {
                        var categoryMerchant = MerchantList.FirstOrDefault(merchant => string.Equals(merchant?.MerchantKey, selectedCategory?.MerchantKey.Trim()));
                        if (categoryMerchant != null)
                        {
                            return AddCategoryDefaultMerchant(categoryMerchant);
                        }
                        else
                        {
                            return AddTenantDefaultMerchant();
                        }
                    }
                    else
                    {
                        return AddTenantDefaultMerchant();
                    }
                }
            }
                return merchantName.IsNullOrEmpty() ? string.Empty : merchantName;
        }

        private string GetTaxClassName(string taxClassId, bool isItemTaxable)=>
            isItemTaxable 
                ? TaxClassList.FirstOrDefault(tax => tax.TaxClassId == taxClassId)?.Name ?? GetDefaultTaxClass() 
                : string.Empty;

        /// <summary>
        /// This method adds the tenant default merchant to the merchant list.
        /// </summary>
        private string AddTenantDefaultMerchant()
        {
            var defaultMerchant = MerchantList.FirstOrDefault(merchant => merchant.Default);

            if (defaultMerchant is not null)
            {
                var tenantdefaultMerchant = defaultMerchant.Clone();
                tenantdefaultMerchant.MerchantName = $"{tenantdefaultMerchant.MerchantName}{Strings.TenantDefault}";
                tenantdefaultMerchant.Default = false;
                tenantdefaultMerchant.MerchantKey = string.Empty;
                MerchantList.RemoveAll(merchant => merchant.MerchantKey == string.Empty);
                MerchantList.Insert(0, tenantdefaultMerchant);
                return tenantdefaultMerchant.MerchantName;
            }
            return  string.Empty;
        }

        /// <summary>
        /// This method adds the category default merchant to the merchant list.
        /// </summary>
        private string AddCategoryDefaultMerchant(TenantMerchantModel categoryMerchant)
        {
            var categoryDefaultMerchant = categoryMerchant.Clone();
            categoryDefaultMerchant.MerchantName = $"{categoryDefaultMerchant.MerchantName}{Strings.CategoryDefault}";
            categoryDefaultMerchant.Default = false;
            categoryDefaultMerchant.MerchantKey = string.Empty;
            MerchantList.RemoveAll(merchant => merchant.MerchantKey == string.Empty);
            MerchantList.Insert(MerchantList.IndexOf(categoryMerchant), categoryDefaultMerchant);
            return categoryDefaultMerchant.MerchantName;
        }

        /// <summary>
        /// Loads the data of an item into the UI for editing.
        /// </summary>
        /// 
        /// <param name="itemModel">
        /// The item model containing the data to be loaded.
        /// </param>
        /// 
        /// <returns>
        /// A task representing the asynchronous operation.
        /// </returns>
        private async Task LoadItemData(ItemModel itemModel)
        {
            OldItemData.ItemId = itemModel.ItemId;
            OldItemData.Name = itemModel.Name;
            OldItemData.Description = itemModel.Description;
            OldItemData.AdditionalInfo = itemModel.AdditionalInfo;
            OldItemData.Price = itemModel.Price;
            OldItemData.Active = itemModel.Active;
            OldItemData.AreAnyItemAttributesAndValues = !(itemModel.Attributes.IsNullOrEmpty());
            OldItemData.VariablePrice = itemModel.VariablePrice;
            OldItemData.TrackInventory = itemModel.TrackInventory;
            OldItemData.Sku = itemModel.Sku;
            OldItemData.Taxable = itemModel.Taxable;
            OldItemData.TaxClassId = itemModel.TaxClassId;
            OldItemData.Quantity = itemModel.TrackInventory ? itemModel.Quantity : null;
            OldItemData.ReorderPoint = itemModel.TrackInventory ? itemModel.ReorderPoint : null;
            OldItemData.Barcode = itemModel.Barcode;
            OldItemData.CategoryName = itemModel.CategoryName;
            OldItemData.CategoryId = itemModel.CategoryId;
            OldItemData.BrandName = itemModel.BrandName;
            OldItemData.BrandId = itemModel.BrandId;
            OldItemData.UnitName = itemModel.UnitName;
            OldItemData.UnitId = itemModel.UnitId;
            OldItemData.UnitAbbreviation = itemModel.UnitAbbreviation;
            OldItemData.MerchantName = itemModel.MerchantName;
            OldItemData.MerchantKey = itemModel.MerchantKey;
            OldItemData.ImageIds = itemModel.ImageIds != null ? itemModel.ImageIds.ToList() : new List<string>();
            OldItemData.AttributesAndValues = itemModel.Attributes != null ? itemModel.Attributes?.Select(kv => new AttributesAndValue { AttributeName = kv.Key, Values = kv.Value }).ToList() : null;
            OldItemData.VariantsList = await GetVariantsListFromItemModel(itemModel);
            OldItemData.UploadedItemGroupImages = await GetFileUploadsFromIds(itemModel.ImageIds ?? []);
            OldItemData.ModifierGroups = itemModel.ModifierGroups;
            OldItemData.AllowNote = itemModel.AllowNote;
            OldItemData.ManageLocations = !itemModel.Locations.IsNullOrEmpty();
            OldItemData.Locations = GetEditItemLocations(itemModel.Locations);
            ItemGroupImagesWebApp = OldItemData.UploadedItemGroupImages;
            if(OldItemData.AttributesAndValues != null)
            {
                OldItemData.AttributesAndValues.ForEach(data => data.Id = $"{IdForDrag}");
            }

        }

        /// <summary>
        /// Converts a list of API item location information into a list of item locations.
        /// 
        /// <b>What is use of this method:</b>
        /// This method is used to transform a list of `ItemLocationInfo` objects, typically retrieved from an API,
        /// into a list of `ItemLocation` objects that can be used within the application.
        /// 
        /// <b>From where it is being called:</b>
        /// This method is called during the process of loading item details in edit mode to populate the UI with location-specific data.
        /// </summary>
        /// <param name="apiItemLocationList">The list of `ItemLocationInfo` objects retrieved from the API.</param>
        /// <returns>
        /// A list of `ItemLocation` objects containing the transformed data.
        /// </returns>
        private List<ItemLocation> GetEditItemLocations(List<ItemLocationInfo>? apiItemLocationList)
        {
            if (apiItemLocationList.IsNullOrEmpty())
            {
                return [];
            }
            else
            {
                List<ItemLocation> list = [];
                foreach(var location in apiItemLocationList ?? [])
                {
                    list.Add(new ItemLocation
                    {
                        LocationId = location.LocationId,
                        Name = location.LocationName,
                        Price = location.Price,
                        TrackInventory = location.TrackInventory == true,
                        Quantity = location.Quantity,
                        ReorderPoint = location.ReorderPoint,
                    });

                }
                return list;
            }
        }

        /// <summary>
        /// Retrieves the list of variants from the given item model.
        /// </summary>
        /// 
        /// <param name="itemModel">
        /// The item model to retrieve variants from.
        /// </param>
        /// 
        /// <returns>
        /// The list of variants.
        /// </returns>
        private async Task<List<VariantsList>> GetVariantsListFromItemModel(ItemModel itemModel)
        {
            List<VariantsList> variantsList = new List<VariantsList>();
            if (!itemModel.ItemAttributes.IsNullOrEmpty())
            {
                foreach (var data in itemModel.ItemAttributes ?? [])
                {
                    var variant = new VariantsList();
                    variant.ItemId = data.ItemId;
                    variant.VariantName = itemModel.Attributes != null && itemModel.Attributes.Any()
                       ? $"{itemModel.Name} ({string.Join("-", data.Attributes.Select(item => item.Value).ToList())})"
                       : itemModel.Name;
                    variant.Price = data.Price != null ? data.Price : default;
                    variant.Sku = data.Sku;
                    variant.Quantity = data.Quantity;
                    variant.ReorderPoint = data.ReorderPoint;
                    variant.Barcode = data.Barcode;
                    variant.IsActive = data.Active;
                    variant.UploadedVariantImages = await GetFileUploadsFromIds(data.ImageIds ?? []);
                    if (variant.Attributes == null)
                    {
                        variant.Attributes = new Dictionary<string, string>();
                    }
                    data.Attributes.ForEach(attribute => variant.Attributes.Add(attribute.Key,attribute.Value));
                    variantsList.Add(variant);
                }
            }
            return variantsList;
        }

        /// <summary>
        /// This method refreshes the entire MudDropContainer which
        /// would render the latest update.
        /// 
        /// MudDropContainer do not refreshes the state especially in
        /// the APK or IPA. Hence updating the container manually is
        /// essential for it.
        /// </summary>
        /// <returns></returns>
        private async Task RefreshDropContainer()
        {
            if(DropContainer != null)
            {
                DropContainer.Refresh();
            }
            await InvokeAsync(StateHasChanged);
        }

        private async Task OnPriceFieldFocusChanged()
        {
            //Kept this blur as need to update the status when focus left to fix the issue of lost focus.
            await InvokeAsync(StateHasChanged);
        }

        /// <summary>
        /// Retrieves file uploads from a list of image IDs.
        /// </summary>
        /// 
        /// <param name="imageIds">
        /// The list of image IDs
        /// </param>
        /// 
        /// <returns>
        /// The list of file uploads
        /// </returns>
        private async Task<List<FileUpload>> GetFileUploadsFromIds(List<string> imageIds)
        {
            List<FileUpload> fileUploads = new List<FileUpload>();
            if (imageIds != null && imageIds.Count > 0)
            {
                foreach (var id in imageIds)
                {
                    await Task.Run(async () =>
                    {
                        FileUpload fileupload = new FileUpload();

                        ResponseWrapper<ImageInfoModel> responseInfoWrapper = await TerminalData.DataApi.ImageGet(new ImageIdRequest()
                        {
                            ImageId = id,
                        }, true);

                        if (responseInfoWrapper != null && responseInfoWrapper.IsSuccess && responseInfoWrapper.Data != null)
                        {
                            ImageInfoModel imageInfoModel = responseInfoWrapper.Data;
                            ResponseWrapper<byte[]> responseImgWrapper = await TerminalData.DataApi.ImageDownload(new ImageDownloadRequest()
                            {
                                ImageId = id,
                                Height = 48,
                                Width = 48,
                            }, true);

                            if (responseImgWrapper != null && responseImgWrapper.IsSuccess && responseImgWrapper.Data != null)
                            {
                                fileupload = new FileUpload()
                                {
                                    Id = id,
                                    FileName = imageInfoModel.Name,
                                    FileBase64 = Convert.ToBase64String(responseImgWrapper.Data),
                                    fileBytes = responseImgWrapper.Data,
                                    FileMIMEType = imageInfoModel.MimeType,
                                    FileSize =  Utilities.GetReadableFileSize(imageInfoModel.Size.ToString()),
                                };
                                fileUploads.Add(fileupload);
                            }
                        }
                    });
                }
            }
            return fileUploads;
        }

        /// <summary>
        /// Opens the sharable image library dialog and adds newly selected images to the current group,
        /// ensuring no duplicates are added based on ImageId.
        /// </summary>
        /// <returns>A task that represents the asynchronous operation.</returns>
        /// <remarks>
        /// - Opens a MudBlazor dialog with max selectable images calculated dynamically.
        /// - Filters out already-added images from the selection.
        /// - Fetches file details only for new images and updates <c>ItemGroupImagesWebApp</c>.
        /// </remarks>
        private async Task OpenImageLibrary()
        {
            var dialogParams = new DialogParameters
        {
            { "MaxSelectableImages", MaxSelectableImages - ItemGroupImagesWebApp.Count }
        };

            var options = new DialogOptions { CloseButton = false, MaxWidth = MaxWidth.Large, FullWidth = true, NoHeader = true };

            var dialog = DialogService.Show<SharableImageLibrary>("", dialogParams, options);
            var result = await dialog.Result;

            if (!result.Canceled && result.Data is List<ImageItemModel> selectedImages)
            {
                var newImageIds = selectedImages
                 .Select(img => img.ImageId)
                 .Where(id => ItemGroupImagesWebApp?.All(file => file.Id != id) == true)
                 .ToList();

                // Fetch upload details only if there are new ImageIds to add
                if (newImageIds.Any())
                {
                    IsImageLoading = true;
                    _ = InvokeAsync(StateHasChanged);
                    var fetchImageDetails = await GetFileUploadsFromIds(newImageIds);
                    if (fetchImageDetails != null)
                    {
                        ItemGroupImagesWebApp?.AddRange(fetchImageDetails);
                    }
                    IsImageLoading = false;
                    _ = InvokeAsync(StateHasChanged);
                }
            }
        }

        /// <summary>
        /// Here the uploaded image is being cleared.
        /// </summary>
        private void ClearUploadedImage(FileUpload file)
        {
            ItemGroupImagesWebApp.Remove(file);
            InvokeAsync(StateHasChanged);
        }

        /// <summary>
        /// Loads the initial data required for the item layout, i.e. 
        /// Category, Brand, Unit, and Merchant lists.
        /// </summary>
        /// 
        /// <returns>
        /// A task representing the asynchronous operation.
        /// </returns>
        private async Task LoadInitialData()
        {
            await Task.WhenAll(GetCategoryList(), GetBrandsList(), GetUnitsList(), GetSalesTaxClassList());
        }

        /// <summary>
        /// This method obtains the list of categories from the API.
        /// </summary>
        /// 
        /// <returns>
        /// A task representing the asynchronous operation.
        /// </returns>
        private async Task GetCategoryList()
        {
            var response = await TerminalData.DataApi.CategorySearch(new CategorySearchRequest()
            {
                Limit = int.MaxValue,
                Order = 1,
                Offset = 0,
                IncludeInactive = false,
            });
            CategoryList = response?.Data ?? new();
            if (CategoryList.Count > 0)
            {
                var defaultCategory = CategoryList.FirstOrDefault(Item => Item.Default == true);
                selectedCategoryName = defaultCategory.Name;
                if (!defaultCategory.MerchantKey.IsNullOrEmpty())
                {
                    var categoryMerchant = MerchantList.FirstOrDefault(merchant => string.Equals(merchant?.MerchantKey, defaultCategory?.MerchantKey.Trim()));

                    if (categoryMerchant is not null)
                    {
                      
                        SelectedMerchantName = AddCategoryDefaultMerchant(categoryMerchant);
                    } else
                    {
                        SelectedMerchantName = AddTenantDefaultMerchant() ?? string.Empty;
                    }

                } else
                {
                    SelectedMerchantName = AddTenantDefaultMerchant() ?? string.Empty;
                }

            }
            await InvokeAsync(StateHasChanged);
        }

        /// <summary>
        /// This method obtains the list of brands from the API.
        /// </summary>
        /// 
        /// <returns>
        /// A task representing the asynchronous operation.
        /// </returns>
        private async Task GetBrandsList()
        {
            var response = await TerminalData.DataApi.BrandSearch(new BrandSearchRequest()
            {
                Limit = int.MaxValue,
                Order = 1,
                Offset = 0,
                IncludeInactive = false,
            });
            BrandList = response?.Data ?? new();
            await InvokeAsync(StateHasChanged);
        }

        /// <summary>
        /// This method obtains the list of Units from the API.
        /// </summary>
        /// 
        /// <returns>
        /// A task representing the asynchronous operation.
        /// </returns>
        private async Task GetUnitsList()
        {
            var response = await TerminalData.DataApi.UnitSearch(new UnitSearchRequest()
            {
                Limit = int.MaxValue,
                Order = 1,
                Offset = 0,
                IncludeInactive = false,
            });
            UnitList = response?.Data ?? new();
            if (UnitList.Count > 0)
            {
                var defaultUnit =  UnitList.FirstOrDefault(Item => Item.Default == true);
                SelectedUnitName = $"{defaultUnit.Name} - {defaultUnit.Abbreviation}";
            }
            await InvokeAsync(StateHasChanged);
        }

        /// <summary>
        /// Loads the list of sales tax classes from the API and updates the component state.
        /// 
        /// What is use of this method:
        /// — Retrieves sales tax class definitions(name, id, defaults, active flags) and populates the local<c>TaxClassList</c>.
        /// — After successful fetch the method sets the component's selected tax class to the configured default by calling <c>GetDefaultTaxClass()</c>
        /// — and triggers a UI refresh via <c>InvokeAsync(StateHasChanged)</c>.
        /// 
        /// From where it is being called:
        ///   — During component initialization flow (for example<c> LoadInitialData()</c> called from <c>OnAuthenticatedInitializedAsync()</c>).
        ///   — Any other flows that need to refresh available tax classes(explicit calls where tax class list needs reloading).
        /// 
        /// What are the parameters that are accepted:
        ///   — This method accepts no parameters.
        /// 
        /// What is the return type of the method:
        ///   — Returns a<c>Task</c> representing the asynchronous operation.When the Task completes the<c> TaxClassList</c> has been updated
        ///     or an error dialog has been shown when the API call fails.
        /// </summary>
        /// <returns>Task representing the asynchronous operation which updates <c>TaxClassList</c> and may show an error dialog on failure.</returns>
        private async Task GetSalesTaxClassList()
        {
            var request = new StandardPagedRequest()
            {
                Limit = int.MaxValue,
                Order = 1,
                IncludeInactive = false,
            };
            ResponseWrapper<List<TaxClassModel>> responseWrapper = await TerminalData.DataApi.TaxClassSearch(request);
            if (responseWrapper != null && responseWrapper.IsSuccess)
            {
                TaxClassList.Clear();
                if (responseWrapper.Data?.Any() == true)
                {
                    TaxClassList = responseWrapper.Data.Select(item => new TaxClassModel
                    {
                        TaxClassId = item.TaxClassId,
                        Name = item.Name,
                        Active = item.Active,
                        Default = item.Default,
                        Description = item.Description,
                    }).ToList();

                    await InvokeAsync(StateHasChanged);
                }
                SelectedTaxClass = GetDefaultTaxClass();
            }
            else
            {
                await ShowDialog(Strings.Error, responseWrapper?.Error?.Message ?? Strings.SomethingWentWrong, false, Strings.Ok, null);
            }
        }

        private async Task GetMerchantsList()
        {
            var response = await TerminalData.DataApi.TenantMerchantSearch(new StoreInterface.Models.Tenant.TenantMerchantSearchRequest()
            {
                Limit = int.MaxValue,
                Order = 1,
                Offset = 0,
                IncludeInactive = false,
                TenantId = TerminalData.LocalTerminalConfig.TenantId,
            });
            MerchantList.Clear();
            MerchantListForNewCategory.Clear();
            MerchantList = response?.Data ?? new();

            AddTenantDefaultMerchant();

            MerchantListForNewCategory = MerchantList.Clone();

        }

        /// <summary>
        /// Ensures the component has a valid selected tax class after the tax-class input loses focus.
        /// 
        /// What is use of this method:
        /// This method verifies whether the component-level <c>SelectedTaxClass</c> is empty when the
        /// tax class field loses focus. If it is empty, it sets <c>SelectedTaxClass</c> to the configured
        /// default tax class obtained from <c>GetDefaultTaxClass()</c>. This prevents leaving the UI in a
        /// state with an unset tax-class value after focus leaves the field.
        /// 
        /// From where it is being called:
        /// This is intended to be called by the UI focus-lost (blur) event handler tied to the tax-class
        /// input/autocomplete component in the Razor markup. It may also be invoked programmatically from
        /// other component logic that needs to enforce a default when the tax-class field is finalized.
        /// </summary>
        private void OnFocusLostFromTaxClassField()
        {
            if (SelectedTaxClass.IsNullOrEmpty())
            {
                SelectedTaxClass = GetDefaultTaxClass();
            }
        }

        /// <summary>
        /// Handles the scanned barcode result and updates the 
        /// item data accordingly.
        /// 
        /// If the barcode is a valid UPCA barcode, it sets the
        /// barcode value and clears the barcode image.
        /// 
        /// If the barcode is invalid or unsupported, it shows 
        /// a dialog with an error message.
        /// </summary>
        /// 
        /// <param name="sender">
        /// The object that triggered the event.
        /// </param>
        /// 
        /// <param name="e">
        /// The barcode scanning result.
        /// </param>
        private async void BarcodeHelper_ScannedBarcodeResultHandler(object? sender, Common.Utility.Models.BarcodeResult e)
        {
            if (e.IsSuccess)
            {
                if (Utilities.IsValidUPCA(e.Data))
                {
                    ItemData.Barcode = e.Data;
                    ItemData.BarcodeImageBase64 = null;
                    IsBarcodeFieldReadyOnly = true;
                    await InvokeAsync(StateHasChanged);
                }
                else
                {
                    if (!e.Data.IsNullOrEmpty())
                    {
                        await ShowDialog(Strings.InvalidBarcode, Strings.BarcodeFormatUnsupported, false, Strings.Ok, null);
                    }
                }
            }
            else
            {
                await ShowDialog(Strings.InvalidBarcode, Strings.UnableToReadBarcode, false, Strings.Ok, null);
            }
        }


        /// <summary>
        /// This method is bound with the UI of the screen.
        /// 
        /// Based on the flow this method will return the text indicating the 
        /// title of the screen.
        /// 
        /// For the Add Item it will be "Add Item"
        /// For the Edit flow it will be "Edit Item"
        /// </summary>
        /// <returns>
        /// If User came through Add Item button -> returns = "Add Item"
        /// If User came through Edit button -> returns = "Edit Item"
        /// </returns>
        private string GetScreenTitle()
        {
            return OldItemData.ItemId.IsNullOrEmpty() ? Strings.AddItem : ((IsShowSave()?Strings.EditItem:Strings.ViewItem));
        }

        /// <summary>
        /// Clears the barcode field and associated data.
        /// </summary>
        private async void OnClearOfBarcode()
        {
            var isConfirmedByUser = await ShowDialog(Strings.DeleteBarcode, Strings.DeleteBarcodeMsg, true, Strings.Delete, Strings.Cancel);
            if (isConfirmedByUser)
            {
                IsBarcodeFieldReadyOnly = false;
                ItemData.Barcode = null;
                ItemData.BarcodeImageBase64 = null;
                await InvokeAsync(StateHasChanged);
            }
        }

        /// <summary>
        /// Gets the default tax class name from the <c>TaxClassList</c>.
        /// 
        /// What is use of this method:
        /// - Returns the name of the default tax class if one is set in the <c>TaxClassList</c>.
        /// - If no default is found, returns a fallback string from <c>Strings.SelectTaxClass</c>.
        /// 
        /// From where it is being called:
        /// - This method is called when initializing or validating the selected tax class in the item add/edit flow.
        /// - Used in property setters and event handlers to ensure a valid default tax class is always selected.
        /// </summary>
        /// <returns>
        /// The name of the default tax class if available; otherwise, a fallback string indicating selection is required.
        /// </returns>
        private string GetDefaultTaxClass()
        {
            return TaxClassList.FirstOrDefault(tax => tax.Default == true)?.Name ?? Strings.SelectTaxClass;
        }

        /// <summary>
        /// Generates a SKU (Stock Keeping Unit) for the item if it does not 
        /// have any attributes and values, and if the SKU field is currently empty.
        /// 
        /// <para>
        /// <b>What is use of this method:</b> This method is used to automatically generate a SKU for an item
        /// when the user requests it, ensuring that the SKU field is populated with a unique value.
        /// </para>
        /// <para>
        /// <b>From where it is being called:</b> This method is called from the UI 
        /// when the user clicks the "Generate SKU" button.
        /// </para>
        /// <para>
        /// <b>Parameters accepted:</b> This method does not accept any parameters.
        /// </para>
        /// <para>
        /// <b>Return type:</b> This method does not return any value (void).
        /// </para>
        /// </summary>
        private void OnClickOfGenerateSKU()
        {
            if (!ItemData.AreAnyItemAttributesAndValues)
            {
                if (ItemData.Sku.IsNullOrEmpty())
                {
                    ItemData.Sku = Utilities.GenerateSku();
                }
            }
            InvokeAsync(StateHasChanged);
        }

        /// <summary>
        /// This method is bound with the Cancel button.
        /// 
        /// This method will also check for the unsaved chagnes. If there are any found, 
        /// then it will show the dialog of unsaved changes. otherwise it will navigate 
        /// user back to the item listing screen.
        /// </summary>
        private async void OnClickOfCancelButton()
        {
            if (!OldItemData.Equals(ItemData) && IsShowSave())
            {
                var parameters = new DialogParameters<StoreGeneralDialog>
                {
                     { dialog => dialog.ContentText, AppStrings.ChangesNotSavedMsg },
                     { dialog => dialog.PositiveBtnTxt, AppStrings.KeepEditing },
                     { dialog => dialog.NegativeBtnTxt, AppStrings.DiscardChanges},
                     { dialog => dialog.Color, Color.Error },
                     { dialog => dialog.IsShowNegativeButton, true},
                     { dialog => dialog.DialogTitle, AppStrings.ChangesNotSavedTitle},
                };
                var confirmationDialog = await DialogService.ShowAsync<StoreGeneralDialog>(null, parameters, StoreGeneralDialog.GetDialogOptions());
                var result = await confirmationDialog.Result;
                if (result != null && result.Canceled)
                {
                    confirmationDialog.Close();
                    navigationManager.NavigateTo(Routes.Item.Items);
                }
                else
                {
                    confirmationDialog.Close();
                }
            }
            else
            {
                navigationManager.NavigateTo(Routes.Item.Items, false,true);
            }
        }


        /// <summary>
        /// Handles the Save button click event.
        /// 
        /// This method validates all the data entered in the fields and stored in the ItemData instance.
        /// If any validation fails, the user is prompted to correct the data.
        /// 
        /// Upon successful validation, the method proceeds to save the item data. The data is either
        /// sent to the API for creating a new item or updating an existing one.
        /// </summary>
        private async Task OnClickOfSaveButton()
        {
            await RefreshDropContainer();
            CleanIgnoredValuesFromModel();
            CheckForCommonFieldsValidations();
            if (!ItemData.AreAnyItemAttributesAndValues)
            {
                if (ItemData.TrackInventory)
                {
                    CheckForTotalQuantityFieldValidation();
                    CheckForReorderPointFieldValidation();
                }
                CheckForSKUFieldValidation();
                CheckForBarcodeDataValidation();
            }
            else
            {
                await CreateVariants();
            }
            
            IsErrorAtItemDetails = IsAnyValidationFlagTrue();
            IsErrorAtModifiers = !ItemData.ModifierGroups.IsNullOrEmpty() && await CheckForValidationsForModifiersTab();
            IsErrorAtManageByLocation = ItemData.ManageLocations && ItemData.Locations.IsNullOrEmpty();

            if (IsErrorAtItemDetails || IsErrorAtModifiers || IsErrorAtVariants || IsErrorAtManageByLocation)
            {
                await InvokeAsync(StateHasChanged);
                return;
            }
            SaveItemData();
        }

        /// <summary>
        /// Sets the flag <c>AreAnyItemAttributesAndValues</c> on the <c>ItemData</c>
        /// object to indicate whether any attributes and values are present for the item.
        ///
        /// This flag is used to determine if the item has any custom attributes and values
        /// configured.
        ///
        /// It is called from various places in the Add/Edit Item flow, such as before saving
        /// the item or when configuring variants, to ensure the flag accurately reflects the
        /// current state of the item attributes.
        /// </summary>
        private void SetFlagForCustomizationsToItem()
        {
            ItemData.AreAnyItemAttributesAndValues = ItemData.AttributesAndValues != null
                && ItemData.AttributesAndValues.Count > 0
                && (!ItemData.AttributesAndValues[0].AttributeName.IsNullOrEmpty()
                || !ItemData.AttributesAndValues[0].Values.IsNullOrEmpty());
        }

        /// <summary>
        /// Removes a modifier group from the ItemData.ModifierGroups list after user confirmation.
        /// This method is called from the UI when the user clicks the remove button for a modifier group.
        /// The parameter 'group' specifies which modifier group to remove.
        /// </summary>
        /// <param name="group">The modifier group to be removed from the list.</param>
        private async Task OnClickOfRemoveModifierGroup(ModifierGroupModel group)
        {
            var IsConfirmDelete = await ShowDialog(Strings.DeleteModifierGroup, Strings.DeleteModifierGroupText, true, Strings.Delete, Strings.Cancel);
            if (IsConfirmDelete)
            {
                if (ItemData != null && !ItemData.ModifierGroups.IsNullOrEmpty())
                {
                    ItemData.ModifierGroups.Remove(group);
                    await InvokeAsync(StateHasChanged);
                }
            }
        }

        /// <summary>
        /// Removes a modifier from a modifier group in the ItemData.ModifierGroups list after user confirmation.
        /// This method is called from the UI when the user clicks the remove button for a modifier within a group.
        /// The parameter 'groupData' specifies which modifier group and modifier to remove.
        /// </summary>
        /// <param name="groupData">
        /// A tuple containing the modifier group and the modifier to be removed.
        /// </param>
        private async Task OnClickOfRemoveModifier(Tuple<ModifierGroupModel, ModifierModel> groupData)
        {
            var IsConfirmDelete = await ShowDialog(Strings.DeleteModifier, Strings.DeleteModifierText, true, Strings.Delete, Strings.Cancel);
            if (IsConfirmDelete)
            {
                if (ItemData != null && !ItemData.ModifierGroups.IsNullOrEmpty())
                {
                    var group = groupData.Item1;
                    var modifier = groupData.Item2;
                    ItemData?.ModifierGroups?.ForEach(modifierGroup =>
                    {
                        if (modifierGroup.GroupId.Equals(group.GroupId))
                        {
                            modifierGroup.Modifiers.Remove(modifier);
                        }
                    });
                    await InvokeAsync(StateHasChanged);
                }
            }
        }

        /// <summary>
        /// Removes a modifier option from a modifier group in the ItemData.ModifierGroups list.
        /// This method is used to handle the removal of a specific modifier option from the UI.
        /// It is called from the UI when the user clicks the remove button for a modifier option.
        /// <param name="groupData">A tuple containing the modifier group, modifier, and modifier option to be removed.</param>
        /// The method does not return any value (void).
        /// If the removed option was marked as default, the first remaining option is set as default.
        /// </summary>
        private void OnClickOfRemoveModifierOption(Tuple<ModifierGroupModel, ModifierModel, ModifierOptionModel> groupData)
        {
            if (ItemData != null && !ItemData.ModifierGroups.IsNullOrEmpty())
            {
                var group = groupData.Item1;
                var modifier = groupData.Item2;
                ItemData?.ModifierGroups?.ForEach(modifierGroup =>
                {
                    if (modifierGroup.GroupId.Equals(group.GroupId))
                    {
                        modifierGroup.Modifiers.ForEach(modifierData =>
                        {
                            if (modifierData.ModifierId.Equals(modifier.ModifierId))
                            {
                                modifierData.Options.Remove(groupData.Item3);
                            }
                        });
                    }
                });

                InvokeAsync(StateHasChanged);
            }
        }

        /// <summary>
        /// Adds a new modifier group to the ItemData.ModifierGroups list.
        /// This method is used to allow users to dynamically add modifier groups to an item.
        /// It is called from the UI when the user clicks the "Add Modifier Group" button.
        /// </summary>
        /// <returns>A task representing the asynchronous operation.</returns>
        private async Task OnClickOfAddModifierGroup()
        {
            if (ItemData != null && !ItemData.ModifierGroups.IsNullOrEmpty())
            {
                ItemData?.ModifierGroups?.Add(GetNewModifierGroupModel());
                InvokeAsync(StateHasChanged);
            }
            else
            {
                if (ItemData != null && ItemData?.ModifierGroups == null)
                {
                    ItemData!.ModifierGroups = new List<ModifierGroupModel>() { GetNewModifierGroupModel() };
                }
                else
                {
                    ItemData?.ModifierGroups?.Add(GetNewModifierGroupModel());
                }
                await InvokeAsync(StateHasChanged);
            }
            await JSRuntime.InvokeVoidAsync("scrollReverseOnAdd");
        }

        /// <summary>
        /// Adds a new modifier to the specified modifier group.
        /// This method is used to allow users to dynamically add a modifier (with a default option) to a modifier group in the UI.
        /// It is called from the UI when the user clicks the "Add Modifier" button within a modifier group.
        /// <para>
        /// <b>Use of this param:</b> The <paramref name="group"/> parameter specifies the modifier group to which a new modifier will be added.
        /// <b>From where it is being called:</b> This method is called from the UI event handler when the user interacts with the "Add Modifier" button in a modifier group.
        /// <b>Parameters accepted:</b> <paramref name="group"/>: The modifier group to which the new modifier will be added.
        /// </para>
        /// </summary>
        /// <param name="group">The modifier group to which a new modifier will be added.</param>
        private async Task OnClickOfCreateModifier(ModifierGroupModel group)
        {
            if (group.Modifiers != null)
            {
                group.Modifiers.Add
                (
                    new ModifierModel()
                    {
                        ModifierId = Ulid.NewUlid().ToString().Substring(0, 8),
                        Options = new List<ModifierOptionModel>()
                        {
                            new ModifierOptionModel()
                            {
                                OptionId = Ulid.NewUlid().ToString().Substring(0, 8),
                            }
                        }
                    }
                );
            }
            await JSRuntime.InvokeVoidAsync("scrollReverseOnAdd");
        }

        /// <summary>
        /// Adds a new modifier option to the specified modifier within a modifier group.
        /// This method is used to allow users to dynamically add options to a modifier in the UI.
        /// It is called from the UI event handler when the user clicks the "Add Option" button for a modifier.
        /// </summary>
        /// <param name="optionData">A tuple containing the modifier group and the modifier to which a new option will be added.</param>
        private void OnClickOfAddModifierOption(Tuple<ModifierGroupModel, ModifierModel> optionData)
        {
            if (ItemData != null && !ItemData.ModifierGroups.IsNullOrEmpty())
            {
                var group = optionData.Item1;
                var modifier = optionData.Item2;
                ItemData?.ModifierGroups?.ForEach(modifierGroup =>
                {
                    if (modifierGroup.GroupId.Equals(group.GroupId))
                    {
                        modifierGroup.Modifiers.ForEach(modifierData =>
                        {
                            if (modifierData.ModifierId.Equals(modifier.ModifierId))
                            {
                                modifierData.Options.Add(new ModifierOptionModel() { OptionId = Ulid.NewUlid().ToString().Substring(0, 8), });
                            }
                        });
                    }
                });
                InvokeAsync(StateHasChanged);
            }
        }

        /// <summary>
        /// Creates and returns a new instance of <see cref="ModifierGroupModel"/> with a unique GroupId,
        /// containing a single <see cref="ModifierModel"/> (with a unique ModifierId) and a single default <see cref="ModifierOptionModel"/>.
        /// This method is used to initialize a new modifier group with default values for use in the item modifier UI.
        /// It is called from the UI event handler when the user clicks the "Add Modifier Group" button, specifically from the <c>OnClickOfAddModifierGroup</c> method.
        /// </summary>
        /// <returns>
        /// A new <see cref="ModifierGroupModel"/> instance with default-initialized modifier and option.
        /// </returns>
        private ModifierGroupModel GetNewModifierGroupModel()
        {
            return new ModifierGroupModel()
            {
                GroupId = Ulid.NewUlid().ToString().Substring(0, 8),
                Modifiers = new List<ModifierModel>
                {
                    new ModifierModel()
                    {
                        ModifierId = Ulid.NewUlid().ToString().Substring(0, 8),
                        Options = new List<ModifierOptionModel>()
                        {
                            new ModifierOptionModel()
                        }
                    }
                }
            };
        }

        /// <summary>
        /// This method is used to check the common validations present
        /// at both single item and variants of item flow.
        /// 
        /// This method resets all the flag initially to check again for
        /// all the validations field present at common fields in above flow.
        /// 
        /// This method checks for Item name and Price validations.
        /// </summary>
        private void CheckForCommonFieldsValidations()
        {
            ResetErrorFlags();
            CheckForNameFieldValidation();
            CheckForPriceFieldValidation();
        }

        /// <summary>
        /// This method is used to reset all the flags of fields for validations.
        /// 
        /// This flags are used in text fields used to indicate any issue with the input.
        /// </summary>
        private void ResetErrorFlags()
        {
            IsErrorForProperName = false;
            IsErrorForProperDescription = false;
            IsErrorForProperAdditionalInfo = false;
            IsErrorForProperCategory = false;
            IsErrorForProperUnit = false;
            IsErrorForProperBrand = false;
            IsErrorForPrice = false;
            IsErrorForTotalQuantity = false;
            IsErrorForReorderPoint = false;
            IsErrorForProperSKU = false;
            IsErrorForProperBarcode = false;
            IsErrorAtItemDetails = false;
            IsErrorAtModifiers = false;
            IsErrorAtVariants = false;
        }

        /// <summary>
        /// This method is used at Save operation for verification of the Name
        /// field.
        /// 
        /// It checks for Empty and only allows alphanumeric characters, space 
        /// and - _ : ; &apos; “ . ( ) in the name field.
        /// </summary>
        private void CheckForNameFieldValidation()
        {
            var name = (ItemData.Name ?? string.Empty).Trim();
            if (name.Equals(string.Empty))
            {
                IsErrorForProperName = true;
                NameFieldValidationMessage = string.Format(Strings.PleaseEnter, Strings.Name);
            }
        }

        /// <summary>
        /// This method checks for the validations of the barcode.
        /// 
        /// In Validations, the value provided to the field is checked 
        /// for 12 digits and will trigger validation flag if 12 digits 
        /// are not there or contains non numeric characters in the field.
        /// </summary>
        private void CheckForBarcodeDataValidation()
        {
            if (!ItemData.Barcode.IsNullOrEmpty())
            {
                if (ItemData.Barcode.Length != 12)
                {
                    IsErrorForProperBarcode = true;
                    IsErrorForProperBarcodeMsg = Strings.PleaseEnterProperBarcode;
                }
                else if(!Regex.IsMatch(ItemData.Barcode.ToString() ?? string.Empty, AppStrings.AllowedNumericPattern))
                {
                    IsErrorForProperBarcode = true;
                    IsErrorForProperBarcodeMsg = Strings.OnlyNumberAllowed;
                }
                InvokeAsync(StateHasChanged);
            }
        }

        /// <summary>
        /// This method is used at Save operation for verification of the Price
        /// field.
        /// 
        /// It checks for Empty and only allows Numeric values to be inserted,
        /// and it shall be between 1 - 99999.99.
        /// </summary>
        private void CheckForPriceFieldValidation()
        {
            if (Price == null || (Price.ToString() ?? string.Empty).Equals(string.Empty))
            {
                IsErrorForPrice = true;
                PriceFieldValidationMsg = string.Format(Strings.PleaseEnter, Strings.Price);
            }
            else if(Price > 99999.99m || Price < 0)
            {
                IsErrorForPrice = true;
                PriceFieldValidationMsg = Strings.PriceRangeValidationMessage;
            }
        }

        /// <summary>
        /// This method is used at Save operation for verification of the Total Quantity
        /// field.
        /// 
        /// It checks for Empty and only allows Numeric values to be inserted,
        /// and it shall be between 1 - 99999.
        /// </summary>
        private void CheckForTotalQuantityFieldValidation()
        {
            if (ItemData.Quantity == null || (ItemData.Quantity.ToString() ?? string.Empty).Equals(string.Empty))
            {
                IsErrorForTotalQuantity = true;
                TotalQuantityFieldValidationMsg = string.Format(Strings.PleaseEnter, Strings.TotalQuantity);
            }
            else if (ItemData.Quantity < 0 || ItemData.Quantity > 99999)
            {
                IsErrorForTotalQuantity = true;
                TotalQuantityFieldValidationMsg = Strings.TotalQuantityRangeValidationMsg;
            }
        }

        /// <summary>
        /// This method is used at Save operation for verification of the Reorder Point
        /// field.
        /// 
        /// It checks for text and allows Numeric values to be inserted,
        /// and it shall be between 1 - 99999.
        /// </summary>
        private void CheckForReorderPointFieldValidation()
        {
            if (ItemData.ReorderPoint < 0 || ItemData.ReorderPoint > 99999)
            {
                IsErrorForReorderPoint = true;
                ReorderPointFieldValidationMsg = Strings.ReorderPointRangeValidationMsg;
            }
        }

        /// <summary>
        /// This method is used at Save operation for verification of the SKU
        /// field.
        /// 
        /// It checks for text and allows only 50 characters and alphanumeric values
        /// with "-" Only.
        /// </summary>
        private void CheckForSKUFieldValidation()
        {
            if(ItemData.Sku.IsNullOrEmpty() == true)
            {
                IsErrorForProperSKU = true;
                IsErrorForProperSKUMsg = string.Format(Strings.PleaseEnter, Strings.SKU);
            }
        }

        /// <summary>
        /// This method checks for the Attribute and values validations.
        /// 
        /// Empty Attribute, Duplicate Attribute, Empty Values section, Duplicate
        /// Values in same attribute will have the validation flag triggered for 
        /// respective UI Component in list.
        /// </summary>
        /// 
        /// <returns>
        /// True : If any of the flag is triggered for the improper value.
        /// False : If none of the flag is triggered for the improper value.
        /// </returns>
        private bool CheckForAttributeAndValuesValidation()
        {
            bool isAnyValidationTriggered = false;
            if (ItemData.ManageLocations && SelectedLocation.IsNullOrEmpty())
            {
                ErrorMsgForLocationsInVariant = Strings.PleaseSelect.FormatWith(Strings.Locations);
                isAnyValidationTriggered = true;
            }
            else
            {
                ErrorMsgForLocationsInVariant = string.Empty;
            }
            foreach (var attributeValue in ItemData.AttributesAndValues)
            {
                if (attributeValue.AttributeName.IsNullOrEmpty())
                {
                    attributeValue.ErrorForAttribute = true;
                    attributeValue.ErrorForAttributeMsg = string.Format(Strings.PleaseEnter, Strings.Attribute);
                    isAnyValidationTriggered = true;
                }
                else
                {
                    attributeValue.ErrorForAttribute = false;
                }

                if (attributeValue.Values.IsNullOrEmpty())
                {
                    attributeValue.ErrorForValue = true;
                    attributeValue.ErrorForValueMsg = string.Format(Strings.PleaseEnter, Strings.Values);
                    isAnyValidationTriggered = true;
                }
            }
            var list = ItemData.AttributesAndValues;
            var duplicateAttributes = list
                .GroupBy(x => (x.AttributeName ?? string.Empty).ToLower())
                .Where(g => g.Count() > 1)
                .SelectMany(g => g)
                .ToList();
            if (duplicateAttributes != null && duplicateAttributes.Any())
            {
                foreach (var attribute in duplicateAttributes) 
                {
                    if(attribute != null)
                    {
                        attribute.ErrorForAttribute = true;
                        attribute.ErrorForAttributeMsg = attribute.AttributeName.IsNullOrEmpty() 
                            ? Strings.PleaseEnterAttribute 
                            : string.Format(Strings.DataAlreadyExist, attribute.AttributeName);
                        isAnyValidationTriggered = true;
                    }
                }
            }
            else
            {
                if (!isAnyValidationTriggered)
                {
                    foreach (var attribute in ItemData.AttributesAndValues)
                    {
                        attribute.ErrorForAttribute = false;
                        attribute.ErrorForAttributeMsg = string.Empty;
                    }
                }
            }
            return isAnyValidationTriggered;
        }

        /// <summary>
        /// Validates all modifier groups, modifiers, and modifier options for the current item.
        /// This method is used to check for any validation errors in the modifiers tab before saving or proceeding.
        /// It is called from the save operation and when switching tabs to ensure all modifier-related data is valid.
        /// The method updates the ItemData.ModifierGroupsValidation list with detailed validation flags for each group, modifier, and option.
        /// </summary>
        /// <returns>
        /// Returns true if any validation errors are found in the modifier groups, modifiers, or options; otherwise, false.
        /// </returns>
        private async Task<bool> CheckForValidationsForModifiersTab()
        {
            bool isAnyValidationTriggered = false;

            var validator = new ModifierGroupListValidator();
            var groupValidator = new ModifierGroupValidator();
            var modifierValidator = new ModifierValidator();
            var optionValidator = new ModifierOptionValidator();

            var result = await validator.ValidateAsync(ItemData.ModifierGroups ?? []);
            if (ItemData.ModifierGroupsValidation != null)
            {
                ItemData.ModifierGroupsValidation.Clear();
            }
            if (!result.IsNull() && result.Errors.Any())
            {
                isAnyValidationTriggered = true;
                ItemData.ModifierGroups.ForEach(async (group) =>
                {
                    var groupValidationResult = await groupValidator.ValidateAsync(group);

                    if (groupValidationResult != null && groupValidationResult.Errors.Any())
                    {
                        var modifierValidationDetail = new ModifiersGroupValidationFlag();

                        modifierValidationDetail.GroupId = group.GroupId;

                        modifierValidationDetail.ErrorForModifierGroupDescMsg = groupValidationResult.GetErrorForProperty(nameof(ModifierGroupModel.Description));
                        modifierValidationDetail.IsErrorForModifierGroupDesc = !modifierValidationDetail.ErrorForModifierGroupDescMsg.IsNullOrEmpty();

                        group.Modifiers.ForEach(async (modifier) =>
                        {
                            var modifierValidationResult = await modifierValidator.ValidateAsync(modifier);
                            if (modifierValidationResult != null && modifierValidationResult.Errors.Any())
                            {
                                var modifierFlag = new ModifiersValidationFlag()
                                {
                                    ModifierId = modifier.ModifierId,
                                    IsErrorForModifierNameMsg = modifierValidationResult.GetErrorForProperty(nameof(ModifierModel.Name)),
                                    IsErrorForModifierName = !modifierValidationResult.GetErrorForProperty(nameof(ModifierModel.Name)).IsNullOrEmpty(),
                                    // VALIDATION : this checks the multi select value with option count and validates the field
                                    /*IsErrorForMultiLimitValueMsg = modifierValidationResult.GetErrorForProperty(nameof(ModifierModel.MultiSelectLimit)),
                                    IsErrorForMultiLimitValue = !modifierValidationResult.GetErrorForProperty(nameof(ModifierModel.MultiSelectLimit)).IsNullOrEmpty(),*/
                                };

                                modifier.Options.ForEach(async (option) =>
                                {
                                    var optionValidationResult = await optionValidator.ValidateAsync(option);
                                    if (optionValidationResult != null && optionValidationResult.Errors.Any())
                                    {
                                        var optionFlag = new OptionsValidationFlag()
                                        {
                                            OptionId = option.OptionId,
                                            IsErrorForOptionName = !optionValidationResult.GetErrorForProperty(nameof(ModifierOptionModel.Name)).IsNullOrEmpty(),
                                            ErrorForOptionNameMsg = optionValidationResult.GetErrorForProperty(nameof(ModifierOptionModel.Name)),
                                        };
                                        if(modifier.Type == StoreInterface.Enums.ModifierType.Text)
                                        {
                                            optionFlag.IsErrorForOptionMaxLength = !optionValidationResult.GetErrorForProperty(nameof(ModifierOptionModel.MaxLength)).IsNullOrEmpty();
                                            optionFlag.ErrorForOptionMaxLength = optionValidationResult.GetErrorForProperty(nameof(ModifierOptionModel.MaxLength));
                                        }
                                        if (modifierFlag.optionsValidationFlags == null)
                                        {
                                            modifierFlag.optionsValidationFlags = new List<OptionsValidationFlag>();
                                        }
                                        modifierFlag.optionsValidationFlags.Add(optionFlag);
                                    }
                                });

                                modifierValidationDetail.modifiersValidationFlags.Add(modifierFlag);
                            }
                        });
                        if (ItemData.ModifierGroupsValidation == null)
                        {
                            ItemData.ModifierGroupsValidation = new List<ModifiersGroupValidationFlag>();
                        }
                        ItemData.ModifierGroupsValidation.Add(modifierValidationDetail);
                    }
                });
            }
            await InvokeAsync(StateHasChanged);
            return isAnyValidationTriggered;
        }

        /// <summary>
        /// This method returns value based on any of the validation flag active
        /// among the text fields with validations.
        /// 
        /// This method will be updated based on any other validations values arrive
        /// for Attributes and values.
        /// </summary>
        /// <returns>
        /// True  : If any of the text field validation flag is true.
        /// False : If none of the text field validation flag is true. (All field with proper data)
        /// </returns>
        private bool IsAnyValidationFlagTrue()
        {
            return IsErrorForProperName ||
                   IsErrorForProperDescription ||
                   IsErrorForProperAdditionalInfo ||
                   IsErrorForProperCategory ||
                   IsErrorForProperUnit ||
                   IsErrorForProperBrand ||
                   IsErrorForPrice ||
                   IsErrorForTotalQuantity ||
                   IsErrorForReorderPoint ||
                   IsErrorForProperBarcode ||
                   IsErrorForProperSKU;
        }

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
            var categoryNameList = categoryList.Select(item => item.Name ?? string.Empty).ToList();
            if (string.IsNullOrEmpty(value))
            {
                return categoryNameList;
            }
            if (categoryNameList.Contains(value))
            {
                categoryNameList.Remove(value);
                categoryNameList.Insert(0, value);
                return categoryNameList;
            }
            var filteredCategories = categoryList.Select(item => item.Name ?? string.Empty).ToList().Where(x => x.Contains(value, StringComparison.InvariantCultureIgnoreCase)).ToList();
            if (CategoryAutoCompleteField != null)
            {
                bool isTypedValueAlreadyExist = categoryList.Select(item => item.Name ?? string.Empty).ToList().FirstOrDefault(item => item.ToLower() == value.ToLower()) != null;
                if (!isTypedValueAlreadyExist) 
                {
                    filteredCategories.Add($"{Strings.AddNew} \"{CategoryAutoCompleteField.Text}\"");
                }
            }
            else
            {
                filteredCategories.Add(Strings.AddNew);
            }
            return filteredCategories;
        }

        /// <summary>
        /// 
        /// This method provides the suggestions for the auto complete textfield.
        /// 
        /// This method is used in the UI under Merchant section. If the text is 
        /// either empty or contains text which is already existing in the list then,
        /// the entire list will be shown.
        /// 
        /// </summary>
        private async Task<IEnumerable<string>> SearchMerchant(string value, CancellationToken token)
        {
            var merchantNameList = MerchantList.Select(item => item.MerchantName ?? string.Empty).ToList();
            if (string.IsNullOrEmpty(value))
            {
                return merchantNameList;
            }
            if (merchantNameList.Contains(value)) 
            {
                merchantNameList.Remove(value);
                merchantNameList.Insert(0, value);
                return merchantNameList;
            }
            var filteredMerchant = MerchantList.Select(item => item.MerchantName ?? string.Empty).ToList().Where(x => x.Contains(value, StringComparison.InvariantCultureIgnoreCase)).ToList();
            return filteredMerchant;
        }

        /// <summary>
        /// Provides suggestions for the tax class autocomplete text field.
        /// 
        /// What is use of this method:
        /// — Returns a filtered list of tax class names based on the user's input for use in an autocomplete dropdown.
        /// 
        /// From where it is being called:
        /// — This method is called from the UI component bound to the tax class autocomplete field to provide dynamic suggestions as the user types.
        /// 
        /// <param name="value">The current text input by the user in the autocomplete field.</param>
        /// <param name="token">A cancellation token for async operation control.</param>
        /// <returns>
        /// A task that returns an enumerable list of string suggestions for the tax class autocomplete.
        /// </returns>
        private async Task<IEnumerable<string>> SearchTaxClass(string value, CancellationToken token)
        {
            var taxNameList = TaxClassList.Select(item => item.Name ?? string.Empty).ToList();
            if (string.IsNullOrEmpty(value)) 
            {
                return taxNameList;
            }
            if (taxNameList.Contains(value))
            {
                taxNameList.Remove(value);
                taxNameList.Insert(0, value);
                return taxNameList;
            }
            var filteredTaxClass = TaxClassList.Select(item => item.Name ?? string.Empty).ToList().Where(x => x.Contains(value, StringComparison.InvariantCultureIgnoreCase)).ToList();
            return filteredTaxClass;
        }

        /// <summary>
        /// 
        /// This method provides the suggestions for the auto complete textfield.
        /// 
        /// This method is used in the UI under Unit section. If the text is 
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
        private async Task<IEnumerable<string>> SearchUnit(string value, CancellationToken token)
        {
            var unitList = UnitList;
            var unitNameList = unitList.Select(item => $"{item.Name} - {item.Abbreviation}" ?? string.Empty).ToList();
            if (string.IsNullOrEmpty(value))
            {
                return unitNameList;
            }
            if (unitNameList.Contains(value))
            {
                unitNameList.Remove(value);
                unitNameList.Insert(0, value);
                return unitNameList;
            }
            var filteredUnits = unitList.Select(item => $"{item.Name} - {item.Abbreviation}" ?? string.Empty).ToList().Where(x => x.Contains(value, StringComparison.InvariantCultureIgnoreCase)).ToList();
            if (UnitAutoCompleteField != null)
            {
                bool isTypedValueAlreadyExist = unitList.Select(item => $"{item.Name} - {item.Abbreviation}" ?? string.Empty).ToList().FirstOrDefault(item => item.ToLower() == value.ToLower()) != null;
                if (!isTypedValueAlreadyExist)
                {
                    filteredUnits.Add($"{Strings.AddNew} \"{UnitAutoCompleteField.Text}\"");
                }
            }
            else
            {
                filteredUnits.Add(Strings.AddNew);
            }
            return filteredUnits;
            
        }

        /// <summary>
        /// 
        /// This method provides the suggestions for the auto complete textfield.
        /// 
        /// This method is used in the UI under Brand section. If the text is 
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
        private async Task<IEnumerable<string>> SearchBrand(string value, CancellationToken token)
        {
            //var BrandList = Utilities.GetBrandList();
            var brandNameList = BrandList.Select(item => item.Name ?? string.Empty).ToList();
            if (string.IsNullOrEmpty(value))
            {
                return brandNameList;
            }
            if (brandNameList.Contains(value))
            {
                brandNameList.Remove(value);
                brandNameList.Insert(0, value);
                return brandNameList;
            }
            var filteredBrand = BrandList.Select(item => item.Name ?? string.Empty).ToList().Where(x => x.Contains(value, StringComparison.InvariantCultureIgnoreCase)).ToList();
            if (BrandAutoCompleteField != null)
            {
                bool isTypedValueAlreadyExist = BrandList.Select(item => item.Name ?? string.Empty).ToList().FirstOrDefault(item => item.ToLower() == value.ToLower()) != null;
                if (!isTypedValueAlreadyExist)
                {
                    filteredBrand.Add($"{Strings.AddNew} \"{BrandAutoCompleteField.Text}\"");
                }
            }
            else
            {
                filteredBrand.Add(Strings.AddNew);
            }
            return filteredBrand;
        }

        /// <summary>
        /// This method is being called after rendering of UI.
        /// </summary>
        /// <param name="firstRender"></param>
        /// <returns></returns>
        protected override Task OnAfterRenderAsync(bool firstRender)
        {
            if (firstRender)
            {
                if(OldItemData.ItemId.IsNullOrEmpty())
                {
                    SetPreFilledValuesInField();
                }
                OldItemData = Utilities.Clone<ItemInventory>(ItemData) ?? new ItemInventory();
            }
            return base.OnAfterRenderAsync(firstRender);
        }

        /// <summary>
        /// This method prefills the default values in the fields.
        /// 
        /// This Method temporarily assigns the values, however, the default values of
        /// the field will change based on the incoming values of fields from API.
        /// </summary>
        private void SetPreFilledValuesInField()
        {
            //Commented here as its set after loading values from api
            //SelectedCategoryName = CategoryList.FirstOrDefault(Item => Item.Default == true)?.Name ?? string.Empty;
            //SelectedUnitName = Utilities.GetUnitList().FirstOrDefault(item => item.Id == "3")?.Abbreviation ?? string.Empty;

            //Below method sets up the Attribute field hence need to keep it.
            InitializeAttributeAndValues();
        }

        /// <summary>
        /// This method is bound with the general component of file upload.
        /// 
        /// Upon any changes in the component i.e. either upload of files or
        /// removal of files, this method will be called and provides the 
        /// updated list of documents.
        /// </summary>
        /// <param name="fileUpload"></param>
        private void OnInputFileChanges(List<FileUpload> fileUpload)
        {
            if (ItemData.UploadedItemGroupImages == null)
            { 
                ItemData.UploadedItemGroupImages = new List<FileUpload>();
            }
            ItemData.UploadedItemGroupImages.Clear();
            ItemData.UploadedItemGroupImages = fileUpload.Clone();
        }

        /// <summary>
        /// This method is bound with the general component of file upload.
        /// 
        /// This method will be called upon removal of any uploaded files.
        /// </summary>
        /// <param name="fileUpload"></param>
        private void OnFileRemove((List<FileUpload> fileUpload, string deletedImageId) data)
        {
            if (!data.deletedImageId.IsNullOrEmpty())
            {
                deletedImageId.Add(data.deletedImageId);
            }
            OnInputFileChanges(data.fileUpload);
        }

        /// <summary>
        /// This function will trigger the dialog to user for adding any of the 
        /// data of Category, Unit or Brand.
        /// 
        /// This method is being called when tapped on +Add "..." option of 
        /// Category, unit or brand field. 
        /// 
        /// For User, it will be carrying the data inserted in the above 3 fields
        /// which do not already exist.
        /// </summary>
        /// 
        /// <param name="dialogTitle">
        /// This param contains the title of the dialog which needs to be shown on 
        /// Top
        /// </param>
        /// 
        /// <param name="namePlaceHolder">
        /// This param contains the data to shown in the name field placeholder.</param>
        /// <param name="descPlaceHolder">
        /// This param contains the data to shown in the description field placeholder
        /// </param>
        /// 
        /// <param name="newFieldName">
        /// This param contains the data to pass for prefilled field of Name. This is 
        /// useful for passing the data newly inserted in the field of Category, brand 
        /// or unit.
        /// </param>
        /// 
        /// <returns>
        /// This Method returns Tuple<string, string> here First string contains the name 
        /// and second string contains the description inserted by the user in dialog. 
        /// </returns>
        private async Task<Tuple<string, string, string?>?> ShowAddItemDataDialog(string dialogTitle, string namePlaceHolder, string descPlaceHolder, string newFieldName)
        {
            var parameters = new DialogParameters<AddEntityDialog>
            {
                { dialog => dialog.Title, dialogTitle },
                { dialog => dialog.NamePlaceholder, namePlaceHolder },
                { dialog => dialog.DescriptionPlaceholder, descPlaceHolder},
                { dialog => dialog.NameText, newFieldName},
                { dialog => dialog.MerchantList, MerchantListForNewCategory},
                { dialog => dialog.MerchantKey, string.Empty},
                { dialog => dialog.IsFromCategories, true},
            };
            var options = new DialogOptions
            {
                NoHeader = false,
                FullWidth = true,
                CloseButton = false,
                BackdropClick = false,
                CloseOnEscapeKey = false,
                MaxWidth = MaxWidth.Small,
                BackgroundClass = "background-blur-class"
            };
            var dialog = await DialogService.ShowAsync<AddEntityDialog>(null, parameters, options);
            var result = await dialog.Result;
            if (result != null && !result.Canceled)
            {

                var returnData = result.Data as Tuple<string, string, string?>;
                return returnData;
            }
            else
            {
                return null;
            }
        }

        /// <summary>
        /// Shows a dialog to add a new unit with the specified title, 
        /// placeholders, and pre-filled values.
        /// </summary>
        /// 
        /// <param name="dialogTitle">
        /// The title of the dialog.
        /// </param>
        /// 
        /// <param name="namePlaceHolder">
        /// The placeholder for the name field.
        /// </param>
        /// 
        /// <param name="descPlaceHolder">
        /// The placeholder for the description field.
        /// </param>
        /// 
        /// <param name="newFieldName">
        /// The pre-filled value for the name field.
        /// </param>
        /// 
        /// <param name="descriptiontext">
        /// The pre-filled value for the description field.
        /// </param>
        /// 
        /// <param name="abbreviationPlaceholder">
        /// The placeholder for the abbreviation field.
        /// </param>
        /// 
        /// <param name="abbreviationText">
        /// The pre-filled value for the abbreviation field.
        /// </param>
        /// 
        /// <returns>
        /// A tuple containing the name, description, and abbreviation 
        /// entered in the dialog, or null if the dialog was canceled.
        /// </returns>
        private async Task<Tuple<string, string, string>?> ShowAddUnitDialog(string dialogTitle, string namePlaceHolder, string descPlaceHolder, string newFieldName, string descriptiontext, string abbreviationPlaceholder, string abbreviationText)
        {
            var parameters = new DialogParameters<AddEntityDialog>
            {
                { dialog => dialog.Title, dialogTitle },
                { dialog => dialog.NamePlaceholder, namePlaceHolder },
                { dialog => dialog.DescriptionPlaceholder, descPlaceHolder },
                { dialog => dialog.NameText, newFieldName },
                { dialog => dialog.DescriptionText, descriptiontext },
                { dialog => dialog.AbbreviationPlaceholder, abbreviationPlaceholder },
                { dialog => dialog.AbbreviationText, abbreviationText }
            };
            var options = new DialogOptions
            {
                NoHeader = false,
                FullWidth = true,
                CloseButton = false,
                BackdropClick = false,
                CloseOnEscapeKey = false,
                MaxWidth = MaxWidth.Small,
                BackgroundClass = "background-blur-class"
            };
            var dialog = await DialogService.ShowAsync<AddEntityDialog>(null, parameters, options);
            var result = await dialog.Result;
            if (result != null && !result.Canceled)
            {
                var returnData = result.Data as Tuple<string, string, string>;
                return returnData;
            }
            else
            {
                return null;
            }
        }

        /// <summary>
        /// Verifies if a category name exists.
        /// </summary>
        /// 
        /// <param name="name">
        /// The name of the category to verify.
        /// </param>
        /// 
        /// <returns>
        /// True if the category name exists, false otherwise.
        /// </returns>
        private async Task<bool> VerifyCategoryNameExist(string name)
        {
            var categorySearch = await TerminalData.DataApi.CategorySearch(new CategorySearchRequest()
            {
                SearchBy = $"\"{name}\"",
                IncludeInactive = true
            });
            return categorySearch.Data.Any();
        }

        /// <summary>
        /// Verifies if a unit name exists.
        /// </summary>
        /// 
        /// <param name="name">
        /// The name of the unit to verify.
        /// </param>
        /// 
        /// <returns>
        /// True if the unit name exists, false otherwise.
        /// </returns>
        private async Task<bool> VerifyUnitNameExist(string name)
        {
            var unitSearch = await TerminalData.DataApi.UnitSearch(new UnitSearchRequest()
            {
                SearchBy = $"\"{name}\"",
                IncludeInactive = true
            });
            return unitSearch.Data.Any();
        }

        /// <summary>
        /// Verifies if a brand name exists.
        /// </summary>
        /// 
        /// <param name="name">
        /// The name of the brand to verify.
        /// </param>
        /// 
        /// <returns>
        /// True if the brand name exists, false otherwise.
        /// </returns>
        private async Task<bool> VerifyBrandNameExist(string name)
        {
            var brandSearch = await TerminalData.DataApi.BrandSearch(new BrandSearchRequest()
            {
                SearchBy = $"\"{name}\"",
                IncludeInactive = true
            });
            return brandSearch.Data.Any();
        }

        /// <summary>
        /// 
        /// This method will be called upon click of +Add button from the list.
        /// 
        /// Here, the dialog will shown to the user asking for details of newly instered Category.
        /// 
        /// Upon successfully adding new data, the list will be updated with user entered
        /// data and will show the same in the suggestion.
        /// 
        /// </summary>
        /// <param name="newCategory"></param>
        private async void OnClickOfAddNewCategory(string categoryName)
        {
            var newCategory = categoryName.Length > 50 ? categoryName.Substring(0, 50) : categoryName;
            await CategoryAutoCompleteField.CloseMenuAsync();

            /*if (!Regex.IsMatch(newCategory ?? string.Empty, AppStrings.AllowedSpecialCharacterPattern))
            {
                IsErrorForProperCategory = true;
                return;
            }*/
            Tuple<string, string, string?>? dialogResult = await ShowAddItemDataDialog(Strings.AddCategory, Strings.EnterCategoryName, Strings.AboutCategory, newCategory);
            if (dialogResult != null)
            {
                if (CategoryList.Any(x => x.Name == dialogResult.Item1) || await VerifyCategoryNameExist(dialogResult.Item1))
                {
                    await ShowDialog($"Duplicate {Strings.Category}", $"{Strings.Category} name already exists", false, Strings.Ok, null);
                    return;
                }

                SetLoading();

                ResponseWrapper<CategoryModel> addCategoryResult = await TerminalData.DataApi.CategoryCreate(new CategoryModelRequest()
                {
                    Active = true,
                    Default = false,
                    Name = dialogResult.Item1,
                    Description = dialogResult.Item2,
                    MerchantKey = dialogResult.Item3 ?? string.Empty,
                });
                if (addCategoryResult != null && addCategoryResult.IsSuccess)
                {
                    CategoryList.Add(new CategoryModel()
                    {
                        Name = dialogResult.Item1,
                        Description = dialogResult.Item2,
                        CategoryId = addCategoryResult.Data.CategoryId,
                        MerchantKey = addCategoryResult.Data.MerchantKey,
                    });

                    SelectedCategoryName = dialogResult.Item1;
                    await CategoryAutoCompleteField.CloseMenuAsync();
                }
                else
                {
                    await ShowDialog("Error", "Something went wrong adding new category", false, Strings.Ok, null);
                }

            }
            SetLoading(false);
            await InvokeAsync(StateHasChanged);
        }

        /// <summary>
        /// 
        /// This method will be called upon click of +Add button from the list.
        /// 
        /// Here, the dialog will shown to the user asking for details of newly instered Unit.
        /// 
        /// Upon successfully adding new data, the list will be updated with user entered
        /// data and will show the same in the suggestion.
        /// 
        /// </summary>
        /// <param name="newCategory"></param>
        private async void OnClickOfAddNewUnit(string unitName)
        {
            var newUnit = unitName.Length > 50 ? unitName.Substring(0, 50) : unitName;
            await UnitAutoCompleteField.CloseMenuAsync();
            
            Tuple<string, string,string>? dialogResult = await ShowAddUnitDialog(Strings.AddUnit, Strings.EnterUnitName, Strings.AboutUnit, newUnit, string.Empty, Strings.AbbreviationPlaceholder, string.Empty);
            if (dialogResult != null)
            {
                
                if (UnitList.Any(x => x.Name == dialogResult.Item1) || await VerifyUnitNameExist(dialogResult.Item1))
                {
                    await ShowDialog($"Duplicate {Strings.Unit}", $"{Strings.Unit} name already exists", false, Strings.Ok, null);
                    return;
                }
                SetLoading();
                ResponseWrapper<UnitModel> addUnitResult = await TerminalData.DataApi.UnitCreate(new UnitModelRequest()
                {
                    Active = true,
                    Default = false,
                    Name = dialogResult.Item1,
                    Abbreviation = dialogResult.Item2,
                    Description = dialogResult.Item3,
                });
                if (addUnitResult != null && addUnitResult.IsSuccess)
                {
                    UnitList.Add(new UnitModel()
                    {
                        Default = addUnitResult.Data.Default,
                        Name = dialogResult.Item1,
                        Abbreviation = dialogResult.Item2,
                        Description = dialogResult.Item3,
                        UnitId = addUnitResult.Data.UnitId
                    });

                    SelectedUnitName = $"{dialogResult.Item1} - {dialogResult.Item2}" ;
                    await UnitAutoCompleteField.CloseMenuAsync();
                }
                else
                {
                    await ShowDialog("Error", "Something went wrong adding new unit", false, Strings.Ok, null);
                }
                
            }
            SetLoading(false);
            await InvokeAsync(StateHasChanged);
        }

        /// <summary>
        /// 
        /// This method will be called upon click of +Add button from the list.
        /// 
        /// Here, the dialog will shown to the user asking for details of newly instered Brand.
        /// 
        /// Upon successfully adding new data, the list will be updated with user entered
        /// data and will show the same in the suggestion.
        /// 
        /// </summary>
        /// <param name="newCategory"></param>
        private async void OnClickOfAddNewBrand(string brandName)
        {
            var newBrand = brandName.Length > 50 ? brandName.Substring(0, 50) : brandName;
            await BrandAutoCompleteField.CloseMenuAsync();

            /*if (!Regex.IsMatch(newBrand ?? string.Empty, AppStrings.AllowedSpecialCharacterPattern))
            {
                IsErrorForProperUnit = true;
                return;
            }*/
            Tuple<string, string, string?>? dialogResult = await ShowAddItemDataDialog(Strings.AddBrand, Strings.EnterBrandName, Strings.AboutBrand, newBrand);
            if(dialogResult != null)
            {
                if (BrandList.Any(x => x.Name == dialogResult.Item1) || await VerifyBrandNameExist(dialogResult.Item1))
                {
                    await ShowDialog($"Duplicate {Strings.Brand}", $"{Strings.Brand} name already exists", false, Strings.Ok, null);
                    return;
                }
                SetLoading();
                ResponseWrapper<BrandModel> addBrandResult = await TerminalData.DataApi.BrandCreate(new BrandModelRequest()
                {
                    Active = true,
                    Name = dialogResult.Item1,
                    Description = dialogResult.Item2,
                   
                });
                if (addBrandResult != null && addBrandResult.IsSuccess)
                {
                    BrandList.Add(new BrandModel()
                    {
                        Name = dialogResult.Item1,
                        Description = dialogResult.Item2,
                        BrandId = addBrandResult.Data.BrandId
                    });

                    SelectedBrandName = dialogResult.Item1;
                    await BrandAutoCompleteField.CloseMenuAsync();
                }
                else
                {
                    await ShowDialog("Error", "Something went wrong adding new brand", false, Strings.Ok, null);
                }
            }
            SetLoading(false);
            await InvokeAsync(StateHasChanged);
        }

        /// <summary>
        /// This method is used to remove the +add data from the string to 
        /// obtain the entered string.
        /// 
        /// This is useful for matching the data whether is already exist in 
        /// the list or not.
        /// </summary>
        /// <param name="value"></param>
        /// <returns></returns>
        private string GetUserNewlyTypedData(string value)
        {
            string pattern = "\"([^\"]*)\"";
            Match match = Regex.Match(value, pattern);

            if (match.Success)
            {
                return match.Groups[1].Value;
            }
            return string.Empty;
        }

        /// <summary>
        /// This param is bound with the UI components to return the 
        /// error string for allowed characters.
        /// </summary>
        /// <param name="field"></param>
        /// <returns></returns>
        private string GetInvalidCharacterErrorText(string field)
        {
            return string.Format(Strings.FieldCharValidationMsg, field);
        }

        /// <summary>
        /// This method will be called when tapped on the scan button of the 
        /// Barcode component.
        /// </summary>
        private void OnClickOfScanBarcode()
        {
            var policy = BarcodeScanPolicies.UpcAWithEan13Normalization()
                .WithMessage(Strings.BarcodeFormatUnsupported);

            BarcodeHelper.OpenBarCodeScanner(
                showFilePicker: false,
                onScanOfBarcode: EventCallback.Factory.Create<string>(this, OnScanOfBarcode),
                policy: policy);
        }

        /// <summary>
        /// Handles the event when a barcode is scanned.
        /// </summary>
        /// <param name="barcode">The scanned barcode.</param>
        private void OnScanOfBarcode(string barcode)
        {
            ItemData.Barcode = barcode;
            ItemData.BarcodeImageBase64 = null;
            IsBarcodeFieldReadyOnly = true;
        }

        /// <summary>
        /// This method will be called when tapped on the generate
        /// button of the Barcode component.
        /// </summary>
        private async void OnClickOfGenerateBarcode()
        {
            SetLoading();
            IsErrorForProperBarcode = false;
            string getGeneratedBarcodeData = string.Empty;

            ResponseWrapper<UpcResponse> response = await TerminalData.DataApi.ItemGetUpc();
            if(response !=null && response.IsSuccess && response.Data != null)
            {
                getGeneratedBarcodeData = response.Data.Code;
                var result = await BarcodeHelper.GenerateBarcode(getGeneratedBarcodeData);
                if (result.IsSuccess)
                {
                    ItemData.BarcodeImageBase64 = result.Data;
                    ItemData.Barcode = getGeneratedBarcodeData;
                    IsBarcodeFieldReadyOnly = true;
                    await InvokeAsync(StateHasChanged);
                    await JSRuntime.InvokeVoidAsync("scrollToBottom");
                }
                else
                {
                    await ShowDialog("Error", result.Message ?? string.Empty, false, Strings.Ok, null);
                }
            }
            else
            {
                await ShowDialog("Error", response?.Error?.Errors.FirstOrDefault()?.Message ?? string.Empty, false, Strings.Ok, null);
            }
            SetLoading(false);
            
        }

        /// <summary>
        /// This method is bound with the Key Up attribute to identify the
        /// action performed by the user.
        /// 
        /// Kept in a way that when user presses the Enter Key, the respective value
        /// entered in the MudTextField will be fetched to create the Chip.
        /// 
        /// Here, the validation will trigger if already containg value is re-inserted.
        /// if data is empty, it will not create the chip.
        /// 
        /// Here, ValueInsertField and ValueInsertFieldMobile is used to clear the field
        /// as in Tablet and mobile - APK, the field was not getting cleared.
        ///
        /// Two different params are there due to different possible screen size and @ref
        /// can hold only one value at a time.
        /// 
        /// </summary>
        /// 
        /// <param name="value">
        /// This param contains the respective Attribute section where the new value is 
        /// inserted by the user it will be present in AddedValue param of value.
        /// </param>
        /// 
        /// <param name="eventArg">
        /// This param is passed by the system which contains the information about the key
        /// pressed by the user.
        /// </param>
        private async void OnInsertOfAttributeValue(AttributesAndValue value, KeyboardEventArgs eventArg)
        {
            if(eventArg.Key == Strings.Enter && !string.IsNullOrWhiteSpace(value.AddedValue))
            {
                if(value.Values == null)
                {
                    value.Values = new List<string>();
                }
                if(value.Values?.FirstOrDefault(item => item.ToLower() == value.AddedValue.ToLower()) != null)
                {
                    value.ErrorForValue = true;
                    value.ErrorForValueMsg = string.Format(Strings.DataAlreadyExist, value.AddedValue);
                    await RefreshDropContainer();
                    return;
                }
                else
                {
                    value.ErrorForValue = false;
                    value.ErrorForValueMsg = string.Empty;
                }
                value.Values?.Add(value.AddedValue);
                if (ValueInsertField != null)
                {
                    ValueInsertField.Clear();   
                }
                if(ValueInsertFieldMobile != null)
                {
                    ValueInsertFieldMobile.Clear();
                }
                await IsBusyFor(async () =>
                {
                    showInputValueField = false;
                    value.AddedValue = string.Empty;
                    await InvokeAsync(StateHasChanged);

                    await Task.Delay(250);
                    showInputValueField = true;
                    await InvokeAsync(StateHasChanged);
                    if(ValueInsertFieldMobile != null)
                    {
                        await ValueInsertFieldMobile.FocusAsync();
                    }
                });
                await RefreshDropContainer();
            }
        }
        
        /// <summary>
        /// This method is bound with the Delete button present in the Attribute section 
        /// on each attribute.
        /// 
        /// For the edit flow, user will be prompted with the warning dialog that deleting the
        /// attribute will have variants reconfigured.
        /// 
        /// However, this warning dialog will stop if user has deleted all the attributes in 
        /// Edit flow and have added new attributes.
        /// </summary>
        /// 
        /// <param name="attribute">
        /// This param passed in method contains the attribute which needs to be deleted.
        /// </param>
        private async void RemoveAttribute(AttributesAndValue attribute)
        {
            if (!ItemData.VariantsList.IsNullOrEmpty())
            {
                if (IsShowAttributeDialog)
                {
                    bool isConfirmedByUser = await ShowDialog(Strings.DeleteAttribute, Strings.DeleteAttributeDialogMsg, true, Strings.Delete, Strings.Cancel);
                    if (!isConfirmedByUser) return;
                }
            }
            ItemData.AttributesAndValues?.Remove(attribute);
            if (ItemData.AttributesAndValues?.Count == 0)
            {
                IsShowAttributeDialog = false;
                ItemData.AreAnyItemAttributesAndValues = false;
                InitializeAttributeAndValues();
            }
            await RefreshDropContainer();
        }

        /// <summary>
        /// This method is used to initialize the attribute and values with empty
        /// ones.
        /// 
        /// Form will persist atleast one empty attribute upon checking the checkbox 
        /// in add item flow or when user deletes all the attributes.
        /// </summary>
        private void InitializeAttributeAndValues()
        {
            if(ItemData.AttributesAndValues == null || ItemData.AttributesAndValues.Count == 0) 
            { 
                ItemData.AttributesAndValues = new List<AttributesAndValue>();
                ItemData.AttributesAndValues.Add(new AttributesAndValue() { Id = $"{IdForDrag}"});
            }
        }

        /// <summary>
        /// This method will be called when user taps on the +Add Attribute button
        /// on the UI.
        /// 
        /// For the Edit flow, User will be prompted with warning that adding new 
        /// attribute will required user to reconfigure the items variants.
        /// 
        /// However, this warning in edit flow will stop showing when all the attributes 
        /// previously added are removed and user tries to add new attribute.
        /// </summary>
        private async void OnClickOfAddAttribute()
        {
            if (!ItemData.VariantsList.IsNullOrEmpty())
            {
                if (IsShowAttributeDialog)
                {
                    bool isConfirmedByUser = await ShowDialog(Strings.AddAttribute, Strings.AddAttributeDialogMsg, true, Strings.Add, Strings.Cancel);
                    if (!isConfirmedByUser) return;
                }
            }
            ItemData.AttributesAndValues?.Add(new AttributesAndValue() { Id = $"{IdForDrag}"});
            await RefreshDropContainer();
            await configureVariantsButton.FocusAsync();
            if (!bottomComponent.IsNull())
            {
                await Task.Delay(200);
                await bottomComponent.FocusAsync();
            }
            await JSRuntime.InvokeVoidAsync("scrollToBottom");
        }


        public string GetItemVariantsButtonText()
        {
            return (!IsShowSave())?Strings.ViewVariants: (!OldItemData.ItemId.Equals(string.Empty) ? Strings.ReConfigureItemVariants : Strings.ConfigureItemVariants);
        }

        /// <summary>
        /// This method is bound with the Configure Item Variants button in 
        /// UI.
        /// 
        /// This method will check for the basic fields validations i.e. Item Name
        /// and Price.
        /// 
        /// This method will have all the variants created and transferred to the 
        /// Configure Item Variant dialog.
        /// </summary>
        private async void OnClickOfConfigureItemVariants()
        {
            CleanIgnoredValuesFromModel();
            CheckForCommonFieldsValidations();
            IsErrorAtItemDetails = IsAnyValidationFlagTrue();
            var isAllValidationsSatisfied = await CreateVariants();
            if (!isAllValidationsSatisfied)
            {
                await RefreshDropContainer();
                return;
            }
            await ShowVariantsDialog();
        }

        /// <summary>
        /// Updates the list of locations associated with the item by adding new locations and removing already added ones.
        /// 
        /// <b>What is use of this method:</b>
        /// This method is used to manage the locations associated with an item. It adds new locations to the item's location list
        /// and removes locations that are already added, ensuring the location list remains up-to-date.
        /// 
        /// <b>From where it is being called:</b>
        /// This method is called whenever there is a need to update the locations for an item, such as when the user selects or modifies locations in the UI.
        /// </summary>
        /// 
        /// <param name="locations">The list of locations to be added or updated for the item.</param>
        private void OnChangeOfLocation(List<ItemLocation> locations)
        {
            if (ItemData.Locations.IsNullOrEmpty())
            {
                ItemData.Locations = [];
            }
            foreach (var location in locations)
            {
                var locExist = ItemData.Locations?.FirstOrDefault(loc => loc.LocationId.Equals(location.LocationId)) != null;
                if (!locExist)
                {
                    ItemData.Locations?.Add(new ItemLocation()
                    {
                        LocationId = location.LocationId,
                        Name = location.Name,
                        Price = location.Price,
                        TrackInventory = location.TrackInventory,
                        Quantity = location.Quantity,
                        ReorderPoint = location.ReorderPoint,
                        IsEditModeActive = location.IsEditModeActive,
                    });
                }
            }
            RemoveAddedLocationsFromLocationList(locations);
            InvokeAsync(StateHasChanged);
        }

        /// <summary>
        /// Removes the specified location from the list of selected locations after user confirmation.
        /// 
        /// What is use of this method:
        /// This method is used to handle the deletion of a location from the list of selected locations.
        /// It prompts the user for confirmation before removing the location and updates the location list accordingly.
        /// 
        /// From where it is being called:
        /// This method is called when the user clicks the delete button for a specific location in the UI.
        /// </summary>
        /// 
        /// <param name="itemLocation">The location to be removed from the list.</param>
        /// 
        /// <returns>
        /// A task that represents the asynchronous operation. The task result is a boolean value indicating whether the 
        /// user confirmed the deletion.
        /// </returns>
        private async Task<bool> OnClickOfDeleteLocation(ItemLocation itemLocation)
        {
            var deleteConfirmResult = await ShowDialog(Strings.DeleteLocation, Strings.DeleteItemLocationMsg, true, Strings.Delete, Strings.Cancel);
            if (deleteConfirmResult)
            {
                AddRemovedLocationsFromLocationList(itemLocation);
            }
            return deleteConfirmResult;
        }

        /// <summary>
        /// Removes the locations that are already added to the selected locations list from the available locations list.
        /// 
        /// What is use of this method:
        /// This method ensures that the available locations list does not contain any locations that are already selected.
        /// It updates the available locations list by removing the selected locations and reorders the list alphabetically.
        /// 
        /// From where it is being called:
        /// This method is called whenever the selected locations list is updated, such as when a location is added or removed.
        /// </summary>
        /// 
        /// <param name="locations">The list of locations to be removed from the available locations list.</param>
        private void RemoveAddedLocationsFromLocationList(List<ItemLocation> locations)
        {
            if (locations.IsNullOrEmpty() || LocationList == null || LocationList.Count == 0)
            {
                ReorderLocationList();
                InvokeAsync(StateHasChanged);
                return;
            }

            foreach (var itemLoc in locations)
            {
                if (itemLoc == null || string.IsNullOrEmpty(itemLoc.LocationId))
                    continue;

                RemoveLocationById(LocationList, itemLoc.LocationId);
            }

            ReorderLocationList();
            InvokeAsync(StateHasChanged);
        }

        /// <summary>
        /// Recursively searches the provided list of LocationModel and removes the first occurrence
        /// of a node whose LocationId matches the targetId. Returns true if a removal occurred.
        /// </summary>
        private bool RemoveLocationById(List<LocationModel> list, string targetId)
        {
            if (list == null || string.IsNullOrEmpty(targetId))
                return false;

            for (int i = list.Count - 1; i >= 0; i--)
            {
                var loc = list[i];
                if (loc == null)
                    continue;

                if (!string.IsNullOrEmpty(loc.LocationId) && string.Equals(loc.LocationId, targetId, StringComparison.OrdinalIgnoreCase))
                {
                    list.RemoveAt(i);
                    return true;
                }

                try
                {
                    var childrenProp = loc.GetType().GetProperty("Children");
                    if (childrenProp != null)
                    {
                        var childrenObj = childrenProp.GetValue(loc) as IEnumerable<LocationModel>;
                        if (childrenObj != null)
                        {
                            var childrenList = childrenObj as List<LocationModel> ?? childrenObj.ToList();
                            var removed = RemoveLocationById(childrenList, targetId);
                            if (removed)
                            {
                                if (!(childrenObj is List<LocationModel>))
                                {
                                    var setter = childrenProp.SetMethod;
                                    if (setter != null)
                                    {
                                        childrenProp.SetValue(loc, childrenList);
                                    }
                                }
                                return true;
                            }
                        }
                    }
                    else
                    {
                        var childrenPropAlt = loc.GetType().GetProperty("Children");
                        if (childrenPropAlt != null)
                        {
                            var childrenObj = childrenPropAlt.GetValue(loc) as IEnumerable<LocationModel>;
                            if (childrenObj != null)
                            {
                                var childrenList = childrenObj as List<LocationModel> ?? childrenObj.ToList();
                                var removed = RemoveLocationById(childrenList, targetId);
                                if (removed)
                                {
                                    if (!(childrenObj is List<LocationModel>))
                                    {
                                        var setter = childrenPropAlt.SetMethod;
                                        if (setter != null)
                                        {
                                            childrenPropAlt.SetValue(loc, childrenList);
                                        }
                                    }
                                    return true;
                                }
                            }
                        }
                    }
                }
                catch (Exception e)
                {
                    Console.WriteLine("Exception => "+e.StackTrace);
                }
            }

            return false;
        }

        /// <summary>
        /// Restores the original list of locations by clearing the current location list and cloning the non-updating location list.
        /// 
        /// What is use of this method:
        /// This method is used to reset the `LocationList` to its original state by cloning the `NonUpdatingLocationList`.
        /// It ensures that any modifications made to the `LocationList` are reverted, restoring the initial state of the locations.
        /// 
        /// From where it is being called:
        /// This method is called when a location is removed from the selected locations list, ensuring the available locations list is updated accordingly.
        /// </summary>
        /// <param name="itemLocation">The location that was removed from the selected locations list.</param>
        private void AddRemovedLocationsFromLocationList(ItemLocation itemLocation)
        {
            LocationList.Clear();
            NonUpdatingLocationList.ForEach(location => 
            {
                LocationList.Add(location.Clone());
            });

            InvokeAsync(StateHasChanged);
        }

        /// <summary>
        /// Reorders the `LocationList` alphabetically based on the location names.
        /// 
        /// What is use of this method:
        /// This method ensures that the `LocationList` is sorted in ascending order by the `Name` property of each location.
        /// It is used to maintain a consistent and user-friendly order of locations in the UI.
        /// 
        /// From where it is being called:
        /// This method is called whenever the `LocationList` needs to be reordered, such as after adding or removing locations.
        /// </summary>
        private void ReorderLocationList()
        {
            LocationList = LocationList
            .OrderBy(loc => loc.Name ?? string.Empty, StringComparer.OrdinalIgnoreCase)
            .ToList();
        }

        /// <summary>
        /// This method will check for the attribute and values validations and
        /// other common validations triggered flags.
        /// 
        /// If All validations good, then will proceed with vairants creation in 
        /// case if user is going through Add Item flow.
        /// 
        /// For Edit Item flow, Variants will be mapped and created.
        /// </summary>
        /// <returns></returns>
        private async Task<bool> CreateVariants()
        {
            if (CheckForAttributeAndValuesValidation() || IsAnyValidationFlagTrue())
            {
                IsErrorAtVariants = true;
                return false;
            }
            else
            {
                IsErrorAtVariants = false;
            }
            if (ItemData.VariantsList.IsNullOrEmpty())
            {
                var result = await PrepareVariantsFromAttributeAndValues();
                PreFillSKUWithVariantName();
                return result;
            }
            else if (!(OldAttributeAndValueList ?? []).SequenceEqual(ItemData.AttributesAndValues))
            {
                var is500ItemVariantLimitReached = await IdentifyChangedAttributeAndValues();
                PreFillSKUWithVariantName();
                return is500ItemVariantLimitReached;
            }
            return true;
        }

        /// <summary>
        /// This method checks for the attributes and values inserted by the 
        /// user.
        /// 
        /// This method will be called in Edit flow only, and if there are any 
        /// mismatch in the attributes count compared to older attributes, All
        /// the variants will be reset. and created as new.
        /// 
        /// If attributes count matches then checks for any changes in the values 
        /// section and identifies new and removed values. Based on new or removed 
        /// values, it adds new variants.
        /// </summary>
        /// <returns></returns>
        private async Task<bool> IdentifyChangedAttributeAndValues()
        {
            var changedAttributesAndValues = new List<AttributesAndValue>();

            List<string> newValues = new List<string>();
            List<string> removedValues = new List<string>();

            List<VariantsList> result = Utilities.GenerateVariantsList(ItemData.AttributesAndValues.Clone());
            if (result.Count > 500)
            {
                await ShowDialog(Strings.VariantLimitDialogTitle, Strings.VariantLimitDialogMsg, false, Strings.VariantLimitDialogBtnTxt, null);
                return false;
            }
            var mismatches = ItemData.AttributesAndValues.Where(model1 => !OldAttributeAndValueList.Any(model2 => model2.AttributeName == model1.AttributeName)).ToList();
            if (mismatches.Any())
            {
                ItemData.VariantsList.Clear();
                return await PrepareVariantsFromAttributeAndValues();
            }
            if (OldAttributeAndValueList.Count == ItemData.AttributesAndValues.Count)
            {
                foreach (var attribute in ItemData.AttributesAndValues)
                { 
                    var OldAttribute = OldAttributeAndValueList.FirstOrDefault(item => item.AttributeName == attribute.AttributeName);
                    if(OldAttribute != null)
                    {
                        if(attribute.Values.Count > OldAttribute.Values.Count)
                        {
                            foreach(var value in attribute.Values)
                            {
                                var isValueExist = OldAttribute.Values.FirstOrDefault(item => item == value) != null;
                                if (!isValueExist)
                                {
                                    newValues.Add(value);
                                }
                            }
                        }
                        else if(attribute.Values.Count < OldAttribute.Values.Count)
                        {
                            foreach (var value in OldAttribute.Values)
                            {
                                var isValueExist = attribute.Values.FirstOrDefault(item => item == value) != null;
                                if (!isValueExist)
                                {
                                    removedValues.Add(value);
                                }
                            }
                        }
                        else
                        {
                            foreach (var value in attribute.Values)
                            {
                                var isValueExist = OldAttribute.Values.FirstOrDefault(item => item == value) != null;
                                if (!isValueExist)
                                {
                                    newValues.Add(value);
                                }
                            }
                            foreach (var value in OldAttribute.Values)
                            {
                                var isValueExist = attribute.Values.FirstOrDefault(item => item == value) != null;
                                if (!isValueExist)
                                {
                                    removedValues.Add(value);
                                }
                            }
                        }
                    }
                }

                foreach (var variants in result)
                {
                    if (!variants.Attributes.IsNullOrEmpty())
                    {
                        variants.VariantName = $"{ItemData.Name} ({string.Join("-", variants.Attributes.Select(v => v.Value))})";
                    }
                }

                foreach(var variant in result)
                {
                    bool hasNewValue = variant.Attributes != null && variant.Attributes.Values.Any(val => newValues.Contains(val));
                    var matchedVariant = ItemData.VariantsList.FirstOrDefault(item => CheckForVariantMatch(item.Attributes, variant.Attributes));

                    if (hasNewValue || matchedVariant == null)
                    {
                        ItemData.VariantsList?.Add(variant);
                    }
                }

                List<VariantsList> tempVariants = ItemData.VariantsList?.Clone();
                foreach (var variant in tempVariants)
                {
                    if (variant.Attributes.Any(item => removedValues.Contains(item.Value)))
                    {
                        var index = ItemData.VariantsList.IndexOf(ItemData.VariantsList.FirstOrDefault(item => item.VariantName == variant.VariantName));
                        ItemData.VariantsList?.RemoveAt(index);
                    }
                }

                foreach (var variants in ItemData.VariantsList)
                {
                    if (!variants.Attributes.IsNullOrEmpty())
                    {
                        variants.VariantName = $"{ItemData.Name} ({string.Join("-", variants.Attributes.Select(v => v.Value))})";
                    }
                }
            }
            else
            {
                ItemData.VariantsList.Clear();
                return await PrepareVariantsFromAttributeAndValues();
            }
            return true;
        }

        /// <summary>
        ///
        /// This method checks for the two list contains same values or not.
        ///
        /// If both list contains same values regardless of sequence, it will
        /// give true as return else false.
        ///
        /// This method is useful for checking generated variants are already
        /// configured or not despite have the reorder performed by drag and
        /// drop of attribute and values.
        ///
        /// </summary>
        ///
        /// <param name="firstVariant">
        /// firstVariant is list of variants which contains the combination list
        /// of attribute and values, variant name, price etc. From this list,
        /// secondVariants list values will be matched.
        /// </param>
        ///
        /// <param name="secondVariants">
        /// secondVariants is list of variants which contains the combination list
        /// of attribute and values, variant name, price etc. From this list,
        /// firstVariant list values will be matched.
        /// </param>
        ///
        /// <returns>
        /// True: if all the values of one list matches with other regardless of order.
        /// False: if single or all the values of one list do not match with other regardless
        /// of order.
        /// </returns>
        private bool CheckForVariantMatch(Dictionary<string, string> firstVariant, Dictionary<string, string> secondVariants)
        {
            var set1 = new HashSet<(string? Attribute, string? Value)>(firstVariant.Select(v => (v.Key, v.Value)));
            var set2 = new HashSet<(string? Attribute, string? Value)>(secondVariants.Select(v => (v.Key, v.Value)));

            return set1.SetEquals(set2);
        }

        /// <summary>
        /// This method is responsible for creating the variants from 
        /// provided attributes and values.
        /// 
        /// This method will be called in the Add Item flow or in case
        /// if user has either added or removed any attribute, then this
        /// method will be called to create the new variants from provided
        /// attribute and values.
        /// </summary>
        /// <returns>Awaitable Task</returns>
        private async Task<bool> PrepareVariantsFromAttributeAndValues()
        {
            bool isAnyErrorWhileProcessing = false;
            await Task.Run(async () => 
            {
                //ItemData.AttributesAndValues?.ForEach(item => item.Id = item.Id.IsNullOrEmpty() ? Guid.NewGuid().ToString("N") : item.Id);
                List<VariantsList> result = Utilities.GenerateVariantsList((ItemData.AttributesAndValues ?? []).Clone());

                if (result.Count > 500) 
                {
                    await ShowDialog(Strings.VariantLimitDialogTitle, Strings.VariantLimitDialogMsg, false, Strings.VariantLimitDialogBtnTxt, null);
                    isAnyErrorWhileProcessing = true;
                }

                foreach (var variants in result)
                {
                    if (!variants.Attributes.IsNullOrEmpty())
                    {
                        variants.VariantName = $"{ItemData.Name} ({string.Join("-", variants.Attributes.Select(v => v.Value))})";
                    }
                }

                if (ItemData.VariantsList.IsNullOrEmpty())
                {
                    ItemData.VariantsList = new List<VariantsList>();
                    ItemData.VariantsList = result.Clone();
                    //ItemData.VariantsList.ForEach(item => item.VariantId = Guid.NewGuid().ToString("N"));
                }
            });
            return !isAnyErrorWhileProcessing;
        }

        /// <summary>
        /// This method obtains the string and fetches the text present
        /// between ( and ) in the Item Variant Name.
        /// 
        /// This method is used to fetch the variants missing in the Older
        /// variatns list.
        /// </summary>
        /// 
        /// <param name="name">
        /// This param contains the name of the Variant.
        /// </param>
        /// 
        /// <returns>
        /// As a result of process, this method returns the content between
        /// ( and ).
        /// </returns>
        private string GetVariantValuesFromName(string name)
        {
            int startIndex = name.IndexOf('(') + 1;
            int endIndex = name.IndexOf(')');
            string result = name.Substring(startIndex, endIndex - startIndex);
            return result;
        }

        /// <summary>
        /// This method contains the general implementation of the dialog 
        /// which is used in multiple places.
        /// 
        /// This dialog shows the informative dialog to the user. As StoreGeneralDialog
        /// this method is userful for showing any warning, updates or any information to
        /// the user.
        /// </summary>
        /// 
        /// <param name="title">
        /// This param contains the title of the dialog to be visible when dialog is open.
        /// </param>
        /// 
        /// <param name="contentText">
        /// This param contains the dialog text to be shown in the dialog.
        /// </param>
        /// 
        /// <param name="showNegativeButton">
        /// This param asks whether there shall be the negative button or not.
        /// </param>
        /// 
        /// <param name="positiveBtnText">
        /// This param asks for the text to be shown on the positive button.
        /// </param>
        /// 
        /// <param name="negativeBtnText">
        /// This param asks for the text to be shown on the negative button.
        /// </param>
        /// 
        /// <returns>
        /// True : If user has given positive response.
        /// False : If user has given negative response.
        /// </returns>
        private async Task<bool> ShowDialog(string title, string contentText, bool showNegativeButton, string positiveBtnText, string? negativeBtnText) 
        {
            var parameters = new DialogParameters<StoreGeneralDialog>
            {
                { dialog => dialog.ContentText, contentText },
                { dialog => dialog.PositiveBtnTxt, positiveBtnText },
                { dialog => dialog.NegativeBtnTxt, negativeBtnText ?? Strings.Cancel},
                { dialog => dialog.IsShowNegativeButton, showNegativeButton},
                { dialog => dialog.DialogTitle, title},
                { dialog => dialog.VariantData, MudBlazor.Variant.Text}
            };

            var confirmationDialog = await DialogService.ShowAsync<StoreGeneralDialog>(null, parameters, StoreGeneralDialog.GetDialogOptions());

            var result = await confirmationDialog.Result;

            return result != null && !result.Canceled;
        }

        /// <summary>
        /// method is an asynchronous function that opens a dialog for configuring 
        /// item variants, processes any changes made within the dialog, and 
        /// updates the item data accordingly.
        /// </summary>
        /// 
        /// <returns></returns>
        private async Task ShowVariantsDialog()
        {
            BarcodeHelper.BarcodeResultHandler -= BarcodeHelper_ScannedBarcodeResultHandler;

            var parameters = new DialogParameters<ConfigureVariantDialog>
            {
                { dialog => dialog.Variants, ItemData.VariantsList.Clone() },
                { dialog => dialog.Disable, GetNotAllowEdiItemField() },
               

            };

            var options = new DialogOptions()
            {
                NoHeader = true,
                FullWidth = true,
                CloseButton = false,
                BackdropClick = false,
                CloseOnEscapeKey = false,
                MaxWidth = MaxWidth.ExtraLarge,
                BackgroundClass = "background-blur-class"
            };
            var dialog = await DialogService.ShowAsync<ConfigureVariantDialog>(string.Empty, parameters, options);
            var result = await dialog.Result;

            if (result != null && !result.Canceled) 
            {
                var returnData = result.Data as Tuple<bool, List<VariantsList>, List<string>>;
                if (returnData != null) 
                {
                    //SetFlagForCustomizationsToItem();
                    ItemData.VariantsList = returnData.Item2.Clone();
                    deletedImageId.AddRange(returnData.Item3.Clone());
                    ItemData.TrackInventory = returnData.Item1;
                    IsShowAttributeDialog = true;
                    OldAttributeAndValueList = ItemData.AttributesAndValues.Clone();
                    OldVariantsList = ItemData.VariantsList.Clone();
                    //SaveItemData();
                }
                await InvokeAsync(StateHasChanged);
            }
            else
            {
                ItemData.VariantsList.Clear();
                if(OldVariantsList.Count > 0)
                {
                    ItemData.VariantsList = OldVariantsList.Clone();
                }
            }
            BarcodeHelper.BarcodeResultHandler += BarcodeHelper_ScannedBarcodeResultHandler;
        }

        /// <summary>
        /// This method takes the variant name and fills out the SKU field 
        /// present in each variant.
        /// 
        /// As per the discussed flow, by default the SKU will be filled with
        /// the Variant name, user can edit the same if wished.
        /// </summary>
        private void PreFillSKUWithVariantName()
        {
            ItemData.VariantsList?.ForEach(variant =>
            {
                if (variant.Sku.IsNullOrEmpty())
                {
                    variant.Sku = Utilities.GenerateSku();
                }
            });
        }

        /// <summary>
        /// This method is bound with the UI component of info icon on Price.
        /// 
        /// Upon click it will show the informative dialog to the user that
        /// if price field is left blank in the variats dialog, the default
        /// price entered in the form will be considered for the particular 
        /// variant.
        /// </summary>
        private async void OnClickOfInfoButton(string title, string msg)
        {
            await ShowDialog(title, msg, false, Strings.Ok, null);
        }

        /// <summary>
        /// this method resets the variables which are not in use for the UI.
        /// 
        /// This is essential as other params of model used for validation 
        /// might persist and show the validation upon loading the edit flow.
        /// </summary>
        private void CleanIgnoredValuesFromModel()
        {
            if(ItemData.AttributesAndValues != null)
            {
                ItemData.AttributesAndValues.ForEach(item => item.ResetIgnoredValues());
            }
            if(ItemData.VariantsList != null)
            {
                ItemData.VariantsList.ForEach(item => item.ResetIgnoredValues());
            }
            if (!ItemData.ModifierGroups.IsNullOrEmpty() && ItemData.ModifierGroupsValidation != null)
            {
                ItemData.ModifierGroupsValidation.Clear();
            }
        }

        /// <summary>
        /// Retrieves the attributes for the item model.
        /// </summary>
        /// 
        /// <returns>
        /// A dictionary containing the attributes and their 
        /// corresponding values.
        /// </returns>
        private Dictionary<string, List<string>> GetAttributesForItemModel()
        {
            Dictionary<string, List<string>> attributes = new Dictionary<string, List<string>>();
            if (!ItemData.AttributesAndValues.IsNullOrEmpty())
            {
                foreach (var item in ItemData.AttributesAndValues)
                {
                    attributes.Add(item.AttributeName ?? string.Empty, item.Values ?? new List<string>());
                }
            }
            return attributes;
        }

        /// <summary>
        /// Retrieves the list of item attributes for the item model.
        /// </summary>
        /// 
        /// <returns>
        /// The list of item attributes.
        /// </returns>
        private async Task<List<ItemAttributeModel>> GetVariantsForItemModel()
        {
            List<ItemAttributeModel> itemAttributes = new List<ItemAttributeModel>();
            foreach (var variant in ItemData.VariantsList ?? [])
            {
                List<string> varientImageIds = await UploadImagesToServer(variant.UploadedVariantImages ?? []);
                ItemAttributeModel itemAttribute = new ItemAttributeModel
                {
                    Attributes = variant.Attributes,
                    ItemId = variant.ItemId ?? string.Empty,
                    Sku = variant.Sku ?? string.Empty,
                    Barcode = variant.Barcode ?? string.Empty,
                    Price = Utilities.GetFormatedDecimalPrice(variant.Price),
                    ReorderPoint = variant.ReorderPoint,                 
                    ImageIds = varientImageIds,
                    Active = variant.IsActive,
                };
                if (variant.ItemId.IsNullOrEmpty())
                {
                    itemAttribute.Quantity = variant.Quantity;
                }
                itemAttributes.Add(itemAttribute);
            }
            return itemAttributes;
        }

        /// <summary>
        /// Uploads the total quantity of a variant for an item.
        /// </summary>
        /// 
        /// <param name="id">
        /// The ID of the variant.
        /// </param>
        /// 
        /// <param name="quantity">
        /// The new quantity to be uploaded.
        /// </param>
        /// 
        /// <param name="oldQuantity">
        /// The old quantity of the variant.
        /// </param>
        private async Task<Tuple<bool, string>> CallApiToUploadQuantity(string id, int quantity)
        {
            bool isDataUpdatedSuccessfully = true;
            if (quantity == 0 || id.IsNullOrEmpty())
            {
                return new Tuple<bool, string>(true, string.Empty);
            }
            ItemQuantityUpdateRequest updateRequest = new ItemQuantityUpdateRequest()
            {
                ItemId = id,
                Adjustment = quantity,
            };
            ResponseWrapper<ItemQuantityInfo> quantityResponse = await TerminalData.DataApi.ItemQuantityUpdate(updateRequest);
            if (!(quantityResponse != null && quantityResponse.IsSuccess && quantityResponse.Data != null))
            {
                isDataUpdatedSuccessfully = false;
            }
            return new Tuple<bool, string>(isDataUpdatedSuccessfully, quantityResponse?.Error?.Message ?? string.Empty);
        }

        /// <summary>
        /// This method saves the data produced and updated by the user.
        /// If User is through the Add Item flow, new id will be generated or
        /// else same will be used to update the item.
        /// 
        /// Post this method execution user will be navigated to the listing screen
        /// of the items.
        /// 
        /// While add or edit item, Total quantity will not be added through
        /// this model of ItemCreateUpdateRequest.
        /// 
        /// For Updating the total quantity, there is seperate API for Quantity.
        /// </summary>
        private async void SaveItemData()
        {
            bool isItemSavedSuccessfully = true;
            List<string> imageIds = new();
            SetLoading();
            CleanIgnoredValuesFromModel();
            CleanTemporaryIdsFromModifiers();
            await Task.Run(async () =>
            {
                if (CurrentBreakpoint >= Breakpoint.Sm)
                {
                  imageIds = ItemGroupImagesWebApp
                 .Select(img => img.Id)
                 .ToList();
                } else
                {
                    imageIds = await UploadImagesToServer(ItemData.UploadedItemGroupImages ?? []);
                }

                ItemCreateUpdateRequest request = await GetItemCreateUpdateRequest(ItemData, imageIds);
                if (ItemData.ItemId.IsNullOrEmpty())
                {
                    if (request.ItemAttributes.IsNullOrEmpty())
                    {
                        request.Quantity = ItemData.Quantity;
                    }
                    ResponseWrapper<ItemModel> responseWrapper = await TerminalData.DataApi.ItemCreate(request);
                    if (!(responseWrapper != null && responseWrapper.IsSuccess && responseWrapper.Data != null))
                    {
                        isItemSavedSuccessfully = false;
                        await ShowDialog("Error", responseWrapper?.Error?.Errors.First().Message ?? string.Empty, false, Strings.Ok, null);
                    }
                }
                else
                {
                    if(request.TrackInventory && request.Locations.IsNullOrEmpty())
                    {
                        //Reset previous quantity if item just got turned to variant one...
                        if (OldItemData.AreAnyItemAttributesAndValues != ItemData.AreAnyItemAttributesAndValues && ItemData.AreAnyItemAttributesAndValues == true)
                        {
                            await ResetSingleItemQuantityToZero(request.ItemId);
                        }
                        var itemUpdateResult = await CallApiToUpdateItem(request);
                        if (!itemUpdateResult.Item1)
                        {
                            isItemSavedSuccessfully = false;
                            await ShowDialog("Error", itemUpdateResult.Item2, false, Strings.Ok, null);
                        }
                        else
                        {
                            if (request.ItemAttributes.IsNullOrEmpty())
                            {
                                var finalQuantity = (ItemData.Quantity ?? 0) - (OldItemData.Quantity ?? 0);
                                var quantityResult = await CallApiToUploadQuantity(request.ItemId, finalQuantity);
                                if (!quantityResult.Item1)
                                {
                                    isItemSavedSuccessfully = false;
                                    await ShowDialog("Error", quantityResult.Item2, false, Strings.Ok, null);
                                }
                            }
                            else
                            {
                                var itemModel = await TerminalData.DataApi.ItemGet(new ItemIdRequest() { ItemId = request.ItemId });
                                var itemAttributes = itemModel.Data?.ItemAttributes ?? [];
                                for (int i = 0; i < itemAttributes.Count; i++)
                                {
                                    var variantFromServer = itemAttributes?[i];
                                    var variant = ItemData.VariantsList?[i];
                                    var oldVariant = OldItemData.VariantsList?.FirstOrDefault(item => item.ItemId == (variant.ItemId ?? string.Empty)) ?? new VariantsList();
                                    var finalQuantity = (variant?.Quantity ?? 0) - (oldVariant.Quantity ?? 0); //await GetUploadableQuantity(variant?.VariantId ?? string.Empty, variant?.TotalQuantity ?? 0);
                                    var quantityResult = await CallApiToUploadQuantity(variantFromServer?.ItemId ?? string.Empty, finalQuantity);
                                    if (!quantityResult.Item1)
                                    {
                                        isItemSavedSuccessfully = false;
                                        await ShowDialog("Error", quantityResult.Item2, false, Strings.Ok, null);
                                    }
                                }
                            }
                        }
                    }
                    else
                    {
                        await CheckPreviousTrackStatusAndUpdateQuantity(request);
                        var itemUpdateResult = await CallApiToUpdateItem(request);
                        if (!itemUpdateResult.Item1)
                        {
                            isItemSavedSuccessfully = false;
                            await ShowDialog("Error", itemUpdateResult.Item2, false, Strings.Ok, null);
                        }
                    }
                }
            });
            SetLoading(false);
            await InvokeAsync(StateHasChanged);
            if (isItemSavedSuccessfully)
            {
                navigationManager.NavigateTo(Routes.Item.Items, false, true);
            }
        }

        /// <summary>
        /// Checks the previous track status and updates the quantity if necessary.
        /// </summary>
        /// <param name="request">The item create/update request.</param>
        private async Task CheckPreviousTrackStatusAndUpdateQuantity(ItemCreateUpdateRequest request)
        {
            if (request.ItemAttributes.IsNullOrEmpty())
            {
                //Single item, updating the quantity, this will only update if Track inventory was checked but recently unchecked.
                if (request.TrackInventory == !OldItemData.TrackInventory && request.TrackInventory == false && OldItemData.Quantity != null)
                {
                    await ResetSingleItemQuantityToZero(request.ItemId);
                }
                var anyOldVariantQuantityIsNotNull = OldItemData.VariantsList?.Any(variant => variant.Quantity != null) ?? false;
                if (OldItemData.AreAnyItemAttributesAndValues == !ItemData.AreAnyItemAttributesAndValues && ItemData.AreAnyItemAttributesAndValues == false && anyOldVariantQuantityIsNotNull)
                {
                    ResetVariantQuantityToZero();
                }
            }
            else
            {
                //Variant item, update variant quantity, this will only update if Track inventory was checked but recently unchecked.
                bool anyOfQuantityIsNull = OldItemData?.VariantsList?.Any(attribute => attribute.Quantity == null) == true;
                string errorText = string.Empty;
                if (request.TrackInventory == !OldItemData?.TrackInventory && request.TrackInventory == false && !anyOfQuantityIsNull)
                {
                    ResetVariantQuantityToZero();
                }
            }
        }

        /// <summary>
        /// Resets the tracked inventory quantity of a single item to zero by submitting
        /// an inventory adjustment equal to the negative of the previously stored quantity.
        /// 
        /// What is the use of it:
        /// - This method is used when an item's tracking state changes (for example,
        ///   when turning off inventory tracking for a single item), or when the
        ///   item transitions from being tracked on the server to requiring a reset
        ///   of previously recorded quantity values.
        /// - It computes the required negative adjustment from <see cref="OldItemData.Quantity"/>
        ///   and calls <see cref="CallApiToUploadQuantity(string,int)"/> to apply the change
        ///   via the API.
        /// - Shows an error dialog if the API call fails.
        /// </summary>
        /// <param name="itemId">
        /// The identifier of the item whose quantity must be adjusted to zero.
        /// </param>
        private async Task ResetSingleItemQuantityToZero(string itemId)
        {
            var quantityAdjustmentValue = 0 - OldItemData.Quantity;
            var quantityResult = await CallApiToUploadQuantity(itemId, quantityAdjustmentValue ?? 0);
            if (!quantityResult.Item1)
            {
                await ShowDialog("Error", quantityResult.Item2, false, Strings.Ok, null);
            }
        }

        /// <summary>
        /// Resets the tracked inventory quantities of all variants in <see cref="OldItemData.VariantsList"/>
        /// by submitting negative adjustments for each variant's previously stored quantity.
        /// 
        /// What is the use of it:
        /// - This method is used when variant-level inventory needs to be cleared (for example,
        ///   when disabling tracking across variants or transitioning item configuration)
        ///   to ensure previously recorded variant quantities are removed on the server.
        /// - Iterates the old variants and applies a negative adjustment for each variant's
        ///   <c>Quantity</c> by calling <see cref="CallApiToUploadQuantity(string,int)"/> for each.
        /// - Displays an error dialog if any variant adjustment fails.
        /// </summary>
        private void ResetVariantQuantityToZero()
        {
            OldItemData?.VariantsList?.ForEach(async (attribute) =>
            {
                var quantityAdjustmentValue = 0 - attribute.Quantity;
                var quantityResult = await CallApiToUploadQuantity(attribute.ItemId, quantityAdjustmentValue ?? 0);
                if (!quantityResult.Item1)
                {
                    await ShowDialog("Error", quantityResult.Item2, false, Strings.Ok, null);
                    return;
                }
            });
        }

        private void CleanTemporaryIdsFromModifiers()
        {
            ItemData?.ModifierGroups?.ForEach(group =>
            {
                if(group.GroupId.Length == 8)
                {
                    group.GroupId = string.Empty;
                }
                group?.Modifiers?.ForEach(modifier =>
                {
                    if (modifier.ModifierId.Length == 8)
                    {
                        modifier.ModifierId = string.Empty;
                    }
                    modifier?.Options?.ForEach(option =>
                    {
                        if (option.OptionId.Length == 8)
                        {
                            option.OptionId = string.Empty;
                        }
                    });
                });
            });
        }

        /// <summary>
        /// Calls the API to update an item with the provided request.
        /// </summary>
        /// 
        /// <param name="request">
        /// The item update request.
        /// </param>
        /// 
        /// <returns>
        /// A tuple indicating whether the item was saved successfully 
        /// and the error message, if any.
        /// </returns>
        private async Task<Tuple<bool, string>> CallApiToUpdateItem(ItemCreateUpdateRequest request)
        {
            bool isItemSavedSuccessfully = true;
            ResponseWrapper<ItemModel> updateItemResponse = await TerminalData.DataApi.ItemUpdate(request, true);
            if (!(updateItemResponse != null && updateItemResponse.IsSuccess && updateItemResponse.Data != null))
            {
                isItemSavedSuccessfully = false;
            } else
            {
                SyncQueue.EnqueueItemSync(request.ItemId);
            }
                return new Tuple<bool, string>(isItemSavedSuccessfully, updateItemResponse?.Error?.Errors.FirstOrDefault()?.Message ?? string.Empty);
        }

        /// <summary>
        /// Get the ItemCreateUpdateRequest object based on the 
        /// provided ItemData and imageIds.
        /// </summary>
        /// 
        /// <param name="ItemData">
        /// The ItemInventory object containing the item data.
        /// </param>
        /// 
        /// <param name="imageIds">
        /// The list of image IDs associated with the item.
        /// </param>
        /// 
        /// <returns>
        /// The ItemCreateUpdateRequest object.
        /// </returns>
        private async Task<ItemCreateUpdateRequest> GetItemCreateUpdateRequest(ItemInventory ItemData, List<string> imageIds)
        {

            return new ItemCreateUpdateRequest()
            {
                ItemId = ItemData.ItemId,
                Name = ItemData.Name.Trim() ?? string.Empty,
                Description = ItemData.Description ?? string.Empty,
                AdditionalInfo = ItemData.AdditionalInfo ?? string.Empty,
                Locations = GetItemLocationsForRequest(),
                CategoryId = (ItemData.CategoryId.IsNullOrEmpty() ? CategoryList.FirstOrDefault(category => category.Default)?.CategoryId : ItemData.CategoryId) ?? string.Empty,
                UnitId = (ItemData.UnitId.IsNullOrEmpty() ? UnitList.FirstOrDefault(unit => unit.Default)?.UnitId : ItemData.UnitId) ?? string.Empty,
                BrandId = ItemData.BrandId ?? string.Empty,
                Price = Utilities.GetFormatedDecimalPrice(ItemData.Price) ?? default,
                ReorderPoint = ItemData.AreAnyItemAttributesAndValues ? null : ItemData.ReorderPoint,
                Sku = ItemData.AreAnyItemAttributesAndValues ? string.Empty : (ItemData.Sku.IsNullOrEmpty() ? string.Empty : ItemData.Sku.Trim()),
                Barcode = ItemData.AreAnyItemAttributesAndValues ? string.Empty : ItemData.Barcode ?? string.Empty,
                Active = ItemData.Active,
                Taxable = ItemData.Taxable,
                TaxClassId = ItemData.TaxClassId,
                MerchantKey = ItemData.MerchantKey ?? string.Empty,
                ImageIds = imageIds,
                VariablePrice = ItemData.VariablePrice,
                TrackInventory = ItemData.AreAnyItemAttributesAndValues ? ItemData.VariantsList?.FirstOrDefault(variant => variant.Quantity != null) != null : ( ItemData.ManageLocations ? false : ItemData.TrackInventory),
                Attributes = ItemData.AreAnyItemAttributesAndValues ? GetAttributesForItemModel() : null,
                ItemAttributes = ItemData.AreAnyItemAttributesAndValues ? await GetVariantsForItemModel() : null,
                ModifierGroups = ItemData.ModifierGroups,
                AllowNote = ItemData.AllowNote
            };
        }

        /// <summary>
        /// Retrieves the list of item locations for the request.
        /// 
        /// <b>What is use of this method:</b>
        /// This method is used to convert the list of `ItemLocation` objects into a list of `ItemLocationInfo` objects
        /// that can be sent as part of the item creation or update request. It ensures that the location data is properly
        /// formatted and included only when applicable.
        /// 
        /// <b>From where it is being called:</b>
        /// This method is called during the item save operation to prepare the location data for the API request.
        /// </summary>
        /// 
        /// <returns>
        /// A list of `ItemLocationInfo` objects if locations are managed and applicable; otherwise, null.
        /// </returns>
        private List<ItemLocationInfo>? GetItemLocationsForRequest()
        {
            // TODO : There will be changes here whenever location on Item with variants arrive.
            if (ItemData.AreAnyItemAttributesAndValues || !ItemData.ManageLocations)
            {
                return null;
            }

            var list = new List<ItemLocationInfo>();
            foreach(var location in ItemData.Locations ?? [])
            {
                list.Add(location.ConvertToItemLocationInfo());
            }
            return list.IsNullOrEmpty() ? null : list;
        }

        /// <summary>
        /// Uploads the images to the server.
        /// </summary>
        /// <param name="uploadableImages">The list of images to upload.</param>
        /// <returns>The list of image IDs.</returns>
        private async Task<List<string>> UploadImagesToServer(List<FileUpload> uploadableImages)
        {
            List<string> imageIds = new List<string>();

            foreach (var uplodableImage in uploadableImages)
            {
                if (uplodableImage.Id.IsNullOrEmpty())
                {
                    using var stream = new MemoryStream(uplodableImage.fileBytes);
                    ResponseWrapper<ImageInfoModel> imageUploadResponse = await TerminalData.DataApi.ImageUploadCreate(
                        stream,
                        uplodableImage.FileMIMEType,
                        new ImageUploadCreateRequest()
                        {
                            TenantId = TerminalData.DataApi.StoreUser.TenantId,
                            Name = uplodableImage.FileName,
                            Keywords = $"{uplodableImage.FileName}, {ItemData.Name}",
                            FileName = uplodableImage.FileName,
                            Description = string.Empty,
                            Body = uplodableImage.fileBytes
                        },
                        true
                    );
                    if (imageUploadResponse != null && imageUploadResponse.IsSuccess && imageUploadResponse.Data != null)
                    {
                        imageIds.Add(imageUploadResponse.Data.ImageId);
                    }
                    stream.Close();
                }
                else
                {
                    imageIds.Add(uplodableImage.Id);
                }
            }

            return imageIds;
        }

        /// <summary>
        /// Disposes the resources used by the component.
        /// </summary>
        public void Dispose()
        {
            BarcodeHelper.BarcodeResultHandler -= BarcodeHelper_ScannedBarcodeResultHandler;
        }

        /// <summary>
        /// This method is being called from the UI mark up.
        ///
        /// This method will remove the item from respective position,
        /// and will be inserted at the new index in the list.
        ///
        /// This will result in the reorder of the list.
        /// </summary>
        ///
        /// <param name="dropItem">
        /// This param is passed internally from the MuDropContainer to
        /// identify which item was dragged at which location.
        ///
        /// location/index is present inside of this dropItem.
        /// </param>
        private async void ItemUpdated(MudItemDropInfo<AttributesAndValue> dropItem)
        {
            ItemData.AttributesAndValues.Remove(dropItem.Item);
            ItemData.AttributesAndValues.Insert(dropItem.IndexInZone, dropItem.Item);
            await RefreshDropContainer();
        }

        /// <summary>
        /// This method is being called from the Mark up UI.
        ///
        /// This method will set whether item can be dragged and dropped or
        /// not at any position.
        ///
        /// Here, we are restricting the user to reorder in case if nothing is
        /// inserted in any of the field i.e. Attribute or Values.
        ///
        /// If any single field is filled, then reorder will work.
        /// </summary>
        /// <param name="item"></param>
        /// <returns></returns>
        private bool GetWhetherFieldCanBeDragged(AttributesAndValue item)
        {
            return !item.AttributeName.IsNullOrEmpty() || !item.Values.IsNullOrEmpty();
        }

        /// <summary>
        /// Handles the image capture button click event.
        /// Launches camera capture, validates the file type,
        /// uploads the image to the server, fetches uploaded image details,
        /// and updates the item group image list.
        /// </summary>
        private async Task OnCaptureImageClicked()
        {
            // Capture a photo using the camera service
            var capturedImage = await CameraService.CapturePhotoAsync();

            if (capturedImage == null)
                return;

            // Allowed MIME types for image upload
            var allowedTypes = new[] { "image/jpeg", "image/jpg", "image/png" };

            // Validate MIME type (case-insensitive)
            if (!allowedTypes.Contains(capturedImage.FileMIMEType.ToLower()))
                return;

            IsImageLoading = true;
            _ = InvokeAsync(StateHasChanged);

            // Upload the captured image to the server
            var uploadedImageIds = await UploadImagesToServer([capturedImage]);
            if (uploadedImageIds != null)
            {
                // Fetch uploaded image details using their IDs
                var uploadedImages = await GetFileUploadsFromIds(uploadedImageIds);
                if (uploadedImages != null)
                {
                    ItemGroupImagesWebApp.AddRange(uploadedImages);
                    _ = InvokeAsync(StateHasChanged);
                }
            }

            IsImageLoading = false;
        }

    }
}
