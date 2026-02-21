using Common.Utility.Barcode.Policy;
using Common.Utility.Extensions;
using Common.Utility.Models;
using Common.Utility.Models.ScreenLayoutModels;
using Microsoft.AspNetCore.Components;
using Microsoft.AspNetCore.Components.Web;
using Microsoft.JSInterop;
using MudBlazor;
using Nextended.Core.DeepClone;
using Nextended.Core.Extensions;
using StoreApi;
using StoreData.Data.Trans;
using StoreInterface.Models.Item;
using StoreInterface.Models.Screen;
using StoreInterface.Models.Trans;
using StoresUI.Shared;
using StoresUI.Shared.Resources;
using StoresUI.Shared.Utils;
using StoreUI.Pages.Interfaces;
using StoreUI.Pages.Services;
using System.ComponentModel.DataAnnotations;
using System.Text.RegularExpressions;

namespace StoreUI.Pages.Pages.CommonComponents.DashboardLayout
{
    public enum SortBy
    {
        Default,
        Alphabetically,
        PriceAscending,
        PriceDescending,
    }

    public partial class ItemListWidgetComponent : BaseWidgetComponent
    {
        private int Rows = 1;
        private int Columns = 1;

        private double GridHeight = 0;
        private double GridWidth = 0;

        private int CustomHeight = 0;
        private int CustomWidth = 0;

        private int CustomSizeLarge = AppConstants.LargeButtonSize;
        private int CustomSizeMedium = AppConstants.MediumButtonSize;
        private int CustomSizeSmall = AppConstants.SmallButtonSize;

        public ButtonLayoutDetailModel? ButtonLayoutDetailModel { get; set; }

        public ButtonLayoutScreenConfigModel ButtonLayoutScreen { get; set; } = new();
        [Inject] ISnackbar? Snackbar { get; set; }

        [Inject] public IAppStorageService? SessionStorageService { get; set; }

        /// <summary>
        /// This parameter contains the dashboard layout id which is associated with [ScreenLayoutDetailsModel]
        /// </summary>
        [Parameter, Required]
        public string DashboardLayoutIdWithDeviceType { get; set; } = string.Empty;

        private string GridStyle => SetGridStyle(ScreenLayoutData.ItemListObj?.ViewButtonLayoutAs);

        private bool _openFilters = false;
        private bool _openSortMenu = false;
        private bool _includeOutOfStock = true;
        private string? currentLayoutId;
        private ElementReference quickFilterScrollRef;
        private bool canScrollLeft;
        private bool canScrollRight;
        private string Minimum { get; set; } = "";
        private string Maximum { get; set; } = "";
        private List<Category> _allCategories = new();
        private List<Category> categories = new List<Category>();
        private bool IsFilterMode { get; set; } = false;
        private List<ButtonConfigModel> FilteredResults = new();
        private RangeInputComponent rangeInput;
        private double height;
        [Parameter, Required]
        public double Height
        {
            get
            {
                return height;
            }
            set
            {
                height = value;
                InvokeAsync(StateHasChanged);
            }
        }

        private bool _isLoading;

        /// <summary>
        /// Indicates whether the page is currently loading data or performing operations.
        /// Setting this value triggers a Loader into UI.
        /// </summary>
        protected bool IsLoading
        {
            get => _isLoading;
            set
            {
                _isLoading = value;
                _ = InvokeAsync(StateHasChanged);
            }
        }

        private double width;
        [Parameter, Required]
        public double Width
        {
            get
            {
                return width;
            }
            set
            {
                width = value;
                InvokeAsync(StateHasChanged);
            }
        }

        private string _showLayoutName = "";
        public string ShowLayoutName
        {
            get
            {
                return _showLayoutName;
            }
            set
            {
                _showLayoutName = value;
                InvokeAsync(StateHasChanged);
            }
        }
        [Parameter]
        public EventCallback<CartModel> OnItemAddedToCart { get; set; }

        [Parameter]
        public EventCallback<bool> ShowLoader { get; set; }

        [Parameter]
        public CartComponent CartComponent { get; set; }

        [Inject]
        public IDialogService DialogService { get; set; }

        [Parameter]
        public bool ShowScannerForMobile { get; set; }

        [Parameter]
        public EventCallback ScannerClicked { get; set; }

        protected override async Task OnParametersSetAsync()
        {
            await LoadItemListStateAsync();
            if (currentLayoutId != ScreenLayoutData.ItemListObj?.ButtonLayoutId)
            {   currentLayoutId = ScreenLayoutData.ItemListObj?.ButtonLayoutId;
                await RefreshButtonLayout();
            } 
            else
            {
                SetCustomButtonSize();
            }
            _ = base.OnParametersSetAsync();
        }

        protected override async Task OnInitializedAsync()
        {
            GetCategoryList();
            _ = base.OnInitializedAsync();
        }

        private void ScanBarCodeClicked()
        {
            ScannerClicked.InvokeAsync();
        }

        /// <summary>
        /// Sets the button layout screens based on the provided button layout ID.
        /// </summary>
        /// <param name="buttonLayoutId">The ID of the button layout to be set. If null or invalid, a default layout is used.</param>
        private async Task FetchButtonLayoutConfig(string? buttonLayoutId)
        {
            if (string.IsNullOrEmpty(buttonLayoutId))
            {
                return;
            }

            if (ButtonLayoutDetailModel?.ButtonLayoutId != buttonLayoutId)
            {
                IsLoading = true;
                var responseWrapper = await TerminalData.DataApi.ButtonLayoutGet<ButtonLayoutConfigModel>(
                    new ButtonLayoutIdRequest { ButtonLayoutId = buttonLayoutId });

                if (responseWrapper is { IsSuccess: true, Data: not null })
                {
                    ButtonLayoutDetailModel = responseWrapper.Data?.ToButtonLayoutDetailModel() ?? new ButtonLayoutDetailModel();
                    AllButtons = ButtonLayoutDetailModel?.LayoutData?.ScreenConfigs
                    .SelectMany(s => s.Buttons)
                    .ToList() ?? new();
                    RebuildVisibleCategoriesFromLayout();
                    foreach (var screen in ButtonLayoutDetailModel?.LayoutData?.ScreenConfigs ?? new())
                    {
                        screen.OriginalButtons = screen.Buttons
                            .Select(b => b.CloneDeep()) 
                            .ToList();
                    }
                    await SetButtonLayoutScreen(Strings.Main);
                }
                IsLoading = false;
            }
        }

        private async Task SetButtonLayoutScreen(string screenName)
        {
            ButtonLayoutScreen = ButtonLayoutDetailModel?.LayoutData?.ScreenConfigs
                .FirstOrDefault(screenConfig => screenConfig.Id == screenName) ?? new ButtonLayoutScreenConfigModel();

            OriginalButtons = ButtonLayoutScreen.OriginalButtons
                   ?.Select(b => b.CloneDeep())
                   .ToList() ?? new();

            Rows = ButtonLayoutScreen.Rows != 0 ? ButtonLayoutScreen.Rows : 1;
            Columns = ButtonLayoutScreen.Columns != 0 ? ButtonLayoutScreen.Columns : 1;

            SortButtons(_selectedSortBy);
            await InvokeAsync(StateHasChanged);
        }

        /// <summary>
        /// Refreshes the button layout by updating various UI properties based on the current screen layout data.
        /// </summary>
        private async Task RefreshButtonLayout()
        {
            //Reset Search, Sort and Filter states
            Minimum = string.Empty;
            Maximum = string.Empty;
            _includeOutOfStock = true;
            FilterApplied = false;
            IsFilterMode = false;
            FilteredResults.Clear();
            _selectedSortBy = SortBy.Default;
            IsSearchMode = false;
            SearchText = string.Empty;
            SearchResults.Clear();
            FilteredResults.Clear();
            foreach (var category in categories)
                category.IsChecked = false;

            //Mocking the item listing.
            //Update the method with the "SetButtonLayoutScreen" to fetch layout from the server.
            await FetchButtonLayoutConfig(ScreenLayoutData.ItemListObj?.ButtonLayoutId);

            //Set LayoutNameVisibility
            ShowLayoutName = ScreenLayoutData.ItemListObj?.ShowButtonLayoutName == true ? "display:inline; color: #4E6379; font-weight: normal;" : "display:none; color: #4E6379; font-weight: normal;";

            //Set Height Width
            GridHeight = GetHeightBasedOnComponentsAvailable(Height);
            GridWidth = Width;

            //Set Rows and Columns for Grid
            Rows = ButtonLayoutScreen.Rows != 0 ? ButtonLayoutScreen.Rows : 1;
            Columns = ButtonLayoutScreen.Columns != 0 ? ButtonLayoutScreen.Columns : 1;

            SetCustomButtonSize();
            if (ScreenLayoutData?.ItemListObj?.ShowQuickFilters == true)
            {
                await RefreshQuickFilterArrowsAsync();
            }
        }

        private double GetHeightBasedOnComponentsAvailable(double height)
        {
            var subtractorValue = 70; // removing the widget header size (one which contains item name and sort button) by default.
            if (ScreenLayoutData?.ItemListObj?.ShowQuickFilters == true)
            {
                subtractorValue += 40;
            }
            if (ScreenLayoutData?.ItemListObj?.ShowSearchBar == true)
            {
                subtractorValue += 30;
            }
            return height - subtractorValue;
        }

        private void SetCustomButtonSize()
        {
            switch (ScreenLayoutData.ItemListObj?.CustomButtonSize.ToLower())
            {
                case "large":
                    CustomHeight = CustomWidth = CustomSizeLarge;
                    break;
                case "medium":
                    CustomHeight = CustomWidth = CustomSizeMedium;
                    break;
                case "small":
                    CustomHeight = CustomWidth = CustomSizeSmall;
                    break;
            }
            InvokeAsync(StateHasChanged);
        }

        private string SetGridStyle(int? data)
        {
            return data switch
            {
                0 => $"display: grid; grid-template-columns: repeat({Columns}, 152px); grid-template-rows: repeat({Rows}, 152px); gap: 5px; padding:10px; overflow: auto;",
                1 => $"display: grid; grid-template-columns: repeat({Columns}, {GetWidthForGridItem()}px); grid-template-rows: repeat({Rows}, {GetHeightForGridItem()}px); gap: 5px; height:{GetHeightBasedOnComponentsAvailable(Height)}px; width: {GridWidth}px;padding:10px; overflow: hidden;",
                2 => $"display: grid; grid-template-columns: repeat({Columns}, {CustomHeight}px); grid-template-rows: repeat({Rows}, {CustomWidth}px); gap: 5px;padding:10px; overflow: auto;",
                _ => $"display: grid; grid-template-columns: repeat({Columns}, {152}px); grid-template-rows: repeat({Rows}, {152}px); gap: 5px;padding:10px;",
            };
        }

        private double GetHeightForGridItem()
        {
            var availableHeight = GetHeightBasedOnComponentsAvailable(Height) - 30; 
            return availableHeight / Rows;
        }

        private double GetWidthForGridItem()
        {
            var availableWidth = GridWidth - 20 - (5 * (Columns - 1));
            return availableWidth / Columns;
        }

        private string GetCustomFontSize()
        {
            return ScreenLayoutData.ItemListObj?.ViewButtonLayoutAs == 2 ? ScreenLayoutData.ItemListObj.CustomTextSize : string.Empty;
        }

        private string GetCustomHeight()
        {
            return ScreenLayoutData.ItemListObj?.ViewButtonLayoutAs switch
            {
                0 => "TrueFit",
                1 => "ScreenFit",
                2 => ScreenLayoutData.ItemListObj.CustomButtonSize,
                _ => string.Empty,
            };

        }

        private string ShouldShowLayoutName()
        {
            return ScreenLayoutData.ItemListObj?.ShowButtonLayoutName == true ? "inline" : "none";
        }

        private string ShouldShowSearchBar()
        {
            return ScreenLayoutData.ItemListObj?.ShowSearchBar == true ? "display:block;height:50px" : "display:none;height:50px";
        }

        private string SetPageStyle()
        {
            return IsLoading
                ? $"background-color: {AppColors.ScreenBackgroundGray}; height: 100%; width: 100%; overflow:hidden;"
                : $"background-color: {AppColors.ScreenBackgroundGray}; height: 100%; width: 100%;";
        }

        private async void OnButtonClick(ButtonClickContext data)
        {
            // Handle operation for the Navigation Type of button
            if (data.Button.Type == (int)ButtonTypeEnum.Navigation && !string.IsNullOrEmpty(data.Button.NavigationTarget))
            {
                IsLoading = true;
                await SetButtonLayoutScreen(data.Button.NavigationTarget);
                IsLoading = false;
            }
            else if (data.Button.Type == (int)ButtonTypeEnum.Item)
            {
                // Handle operation for the Item Type of button
                await OnItemSelected(data);
            }
            else
            {
                //Handle Any other operation
            }
        }

        private void OnAdditionalInfoButtonClicked(ButtonClickContext data)
        {
            var item = data.Item;
            if (item != null)
            {
                ShowDialog("Additional Information", !string.IsNullOrEmpty(item.AdditionalInfo) ? item.AdditionalInfo : "No Additional Information found");
            }
            else
            {
                ShowDialog("Error", "Item not found");
                return;
            }
        }
        private  void TriggerItemUpdate(ButtonConfigModel data)
        {
          
        }
        private async void OnAddButonClicked(ButtonClickContext data)
        {
            var item = data.Item;
            if (item != null)
            {
                if ((item.Attributes != null && item.Attributes.Any()) || item.ModifierGroups != null && item.ModifierGroups.Any() || item.VariablePrice)
                {
                    await HandleItemSelected(item);
                }
                else
                {
                    // Add item directly to the cart
                    item.Quantity = 1;
                    await AddorUpdateItem(item);
                }
            }
            else
            {
                ShowDialog("Error", "Item not found");
                return;
            }
        }
        /// <summary>
        /// Handles the selection of an item. If the item has attributes, it opens a selection dialog.
        /// Otherwise, the item is added to the cart directly.
        /// </summary>
        /// <param name="data">The button configuration model representing the selected item.</param>
        /// <returns>A task representing the asynchronous operation.</returns>
        private async Task OnItemSelected(ButtonClickContext data)
        {
            try
            {
                // Validate input
                if (data == null || (data.Button.Type == (int)ButtonTypeEnum.Item && data.Button.ShowAddButtonTextOnButton))
                    return;

                if (data.Button.Type != (int)ButtonTypeEnum.Item)
                    return;

                if (data.Item == null)
                {
                    ShowDialog("Error", "Item not found");
                    return;
                }

                if(data.Item.Active == false)
                {
                    return;
                }

                // Handle item with attributes
                if ((data.Item.Attributes != null && data.Item.Attributes.Any()) || data.Item.ModifierGroups != null && data.Item.ModifierGroups.Any() || data.Item.VariablePrice)
                    await HandleItemSelected(data.Item);
                else
                {
                    // Add item directly to the cart
                    data.Item.Quantity = 1;
                    await AddorUpdateItem(data.Item);
                }
            }
            catch (Exception ex)
            {
                // Log exception and show error message
                Console.WriteLine($"Exception in OnItemSelected: {ex.Message}");
            }
        }

        private async void ShowDialog(string title, string message)
        {
            var parameters = new DialogParameters<StoreGeneralDialog>
            {
                { dialog => dialog.DialogTitle, title },
                { dialog => dialog.PositiveBtnTxt, Strings.Ok },
                { dialog => dialog.ContentText, message},
                { dialog => dialog.VariantData, MudBlazor.Variant.Text}
            };
            var confirmationDialog = await DialogService.ShowAsync<StoreGeneralDialog>(null, parameters, StoreGeneralDialog.GetDialogOptions());
        }

        private async Task HandleItemSelected(ItemModel data, bool showInfoOnly = false)
        {
            if (data == null)
                return;

            var parameters = new DialogParameters
    {
        { nameof(AddToCartItemSelectionPopup.Title), data.Name },
        { nameof(AddToCartItemSelectionPopup.Quantity), 1 },
        { nameof(AddToCartItemSelectionPopup.Varients), data.Attributes },
        { nameof(AddToCartItemSelectionPopup.Description), data.Description },
        { nameof(AddToCartItemSelectionPopup.Price), Convert.ToDouble(data.Price) },
        { nameof(AddToCartItemSelectionPopup.Item), data },
        { nameof(AddToCartItemSelectionPopup.ShowInfoOnly), showInfoOnly }
    };

            if (data.Quantity != null)
                parameters.Add(nameof(AddToCartItemSelectionPopup.MaxQuantity), data.Quantity);

            var options = new DialogOptions
            {
                MaxWidth = MaxWidth.Medium,
                FullWidth = true,
                CloseOnEscapeKey = true
            };

            var dialog = await DialogService.ShowAsync<AddToCartItemSelectionPopup>("", parameters, options);
            var response = await dialog.Result;

            if (response == null || response.Canceled)
                return;

            if (response.Data is not CartItemsUpdatesRequest cartReq)
                return;

            var newLine = cartReq.Items?.FirstOrDefault();
            if (newLine == null) return;

            // ----- Merge logic (IGNORE NOTE for matching; edited/new note wins) -----
            var isVariablePrice = data.VariablePrice;

            string requestedSig = BuildModifierSignature(newLine.ModifierOptions);

            decimal Round2(decimal v) => Math.Round(v, 2, MidpointRounding.AwayFromZero);
            bool PriceSame(decimal a, decimal b) => Math.Abs(a - b) < 0.005m;

            IEnumerable<decimal> PerUnitCandidates(CustomCartItemModel ci)
            {
                var qty = Math.Max(1, ci.CartItem.Quantity);
                var raw = Convert.ToDecimal(ci.CartItem.Price);
                yield return Round2(raw);        // per-unit stored
                yield return Round2(raw / qty);  // line-total stored -> per-unit
            }

            // Find merge candidate (same item+modifiers [+ per-unit for variable price]); ignore note
            CustomCartItemModel? match;
            if (isVariablePrice && newLine.Price.HasValue)
            {
                var targetUnit = Round2(newLine.Price.Value);
                match = CartComponent.CartItems.FirstOrDefault(ci =>
                    ci.CartItem.ItemId == newLine.ItemId &&
                    string.Equals(BuildModifierSignature(ci.CartItem.Options), requestedSig, StringComparison.Ordinal) &&
                    PerUnitCandidates(ci).Any(c => PriceSame(c, targetUnit))
                );
            }
            else
            {
                match = CartComponent.CartItems.FirstOrDefault(ci =>
                    ci.CartItem.ItemId == newLine.ItemId &&
                    string.Equals(BuildModifierSignature(ci.CartItem.Options), requestedSig, StringComparison.Ordinal)
                );
            }

            // Helper to map existing cart item's options to API options
            static List<CartItemModifierOption>? MapOptionsFromCart(IList<TransactionItemOptionModel>? opts)
            {
                if (opts is not { Count: > 0 }) return null;
                var list = opts
                    .Where(o => !string.IsNullOrWhiteSpace(o.OptionId))
                    .Select(o => new CartItemModifierOption
                    {
                        OptionId = o.OptionId!.Trim(),
                        TextValue = (o.TextValue ?? string.Empty).Trim()
                    })
                    .ToList();
                return list.Count == 0 ? null : list;
            }

            if (match != null)
            {
                if (match.HasAnyError)
                {
                    Snackbar.Configuration.PositionClass = Defaults.Classes.Position.BottomLeft;
                    Snackbar.Add(Strings.ClearCartError, Severity.Error);
                    return;
                }

                var originalQtyFromPopup = Math.Max(1, newLine.Quantity);
                var proposedQty = match.CartItem.Quantity + originalQtyFromPopup;

                var maxAvail = match.CartItem.AvailableQuantity ?? 999;
                if (proposedQty > maxAvail)
                {
                    ShowDialog(Strings.Alert, Strings.MaximumQuantityValidation);
                    return;
                }

                // Build a two-update request:
                // 1) remove existing matched line (qty=0, using its own exact modifiers + note to target precisely)
                // 2) add merged line with proposedQty, using NEW/edited note; keep per-unit override if variable price
                var removeOld = new CartItemUpdate
                {
                    ItemId = match.CartItem.ItemId,
                    Quantity = 0,
                    ModifierOptions = MapOptionsFromCart(match.CartItem.Options),
                    Note = match.CartItem.Note // use original note to precisely remove that line
                };

                var addMerged = new CartItemUpdate
                {
                    ItemId = newLine.ItemId,
                    Quantity = proposedQty,
                    ModifierOptions = newLine.ModifierOptions,
                    Note = newLine.Note ?? string.Empty
                };

                if (isVariablePrice && newLine.Price.HasValue)
                {
                    // Keep per-unit semantics from popup
                    addMerged.Price = newLine.Price.Value;
                }

                cartReq = new CartItemsUpdatesRequest
                {
                    Items = new List<CartItemUpdate> { removeOld, addMerged },
                    DiscountCode = string.Empty
                };
            }
            // else: no match -> use original single-line add request (cartReq/newLine as-is)

            try
            {
                await CartComponent.AddorUpdateItem(cartReq);
            }
            catch (Exception ex)
            {
                Console.WriteLine($"Exception while adding item with modifiers: {ex}");
                ShowDialog(Strings.CartError, Strings.ItemNotAvailable);
            }
            finally
            {
                await ShowLoader.InvokeAsync(false);
            }
        }

        private static readonly Regex _multiSpace = new Regex(@"\s+", RegexOptions.Compiled);

        private static string BuildModifierSignature(IEnumerable<CartItemModifierOption>? mods)
        {
            if (mods == null) return string.Empty;

            var parts = mods
                .Select(m => (
                    OptionId: (m.OptionId ?? string.Empty).Trim(),
                    // normalize text: trim, collapse spaces, and uppercase (case-insensitive match)
                    ValNorm: _multiSpace.Replace((m.TextValue ?? string.Empty).Trim(), " ").ToUpperInvariant()
                ))
                .Where(p => p.OptionId.Length > 0)
                .OrderBy(p => p.OptionId, StringComparer.Ordinal)  // keep OptionId case-sensitive
                .ThenBy(p => p.ValNorm, StringComparer.Ordinal)
                .Select(p => $"{p.OptionId}={p.ValNorm}");

            return string.Join("|", parts);
        }

        private static string BuildModifierSignature(IEnumerable<TransactionItemOptionModel>? mods)
        {
            if (mods == null) return string.Empty;

            var parts = mods
                .Select(m => (
                    OptionId: (m.OptionId ?? string.Empty).Trim(),
                    ValNorm: _multiSpace.Replace((m.TextValue ?? string.Empty).Trim(), " ").ToUpperInvariant()
                ))
                .Where(p => p.OptionId.Length > 0)
                .OrderBy(p => p.OptionId, StringComparer.Ordinal)
                .ThenBy(p => p.ValNorm, StringComparer.Ordinal)
                .Select(p => $"{p.OptionId}={p.ValNorm}");

            return string.Join("|", parts);
        }


        /// <summary>
        /// Adds or updates an item in the cart. If the item already exists, its quantity is updated.
        /// Otherwise, the item is added to the cart. The cart is refreshed after the operation.
        /// </summary>
        /// <param name="item">The item to add or update in the cart.</param>
        /// <returns>A task representing the asynchronous operation.</returns>
        private async Task AddorUpdateItem(ItemModel item)
        {
            try
            {
                // Check if the item already exists in the cart
                var existingItem = CartComponent.CartItems.FirstOrDefault(x => x.CartItem.ItemId == item.ItemId);

                // If the same item with error exists in the cart, show error and return
                if (existingItem!=null && existingItem.HasAnyError)
                {
                    Snackbar.Configuration.PositionClass = Defaults.Classes.Position.BottomLeft;
                    Snackbar.Add(Strings.ClearCartError, Severity.Error);
                    return;
                }

                //check for maximum quantity available or 999 limit
                if (existingItem != null && existingItem.CartItem.Quantity + Convert.ToInt16(item.Quantity) > (existingItem.CartItem.AvailableQuantity !=null ? existingItem.CartItem.AvailableQuantity :  999))
                {
                    ShowDialog(Strings.Alert, Strings.MaximumQuantityValidation);
                    return;
                }

                // Prepare the item to be added or updated
                var itemToBeAdded = new CartItemUpdate
                {
                    ItemId = item.ItemId,
                    Quantity = existingItem != null
                        ? existingItem.CartItem.Quantity + Convert.ToInt16(item.Quantity)
                        : Convert.ToInt16(item.Quantity)
                };


                await CartComponent.AddorUpdateItem(new CartItemsUpdatesRequest
                {
                    Items = new List<CartItemUpdate> { itemToBeAdded }
                });
            }
            catch (Exception ex)
            {
                // Log exception
                Console.WriteLine($"Exception while adding item to cart: {ex.StackTrace}");
            }
            finally
            {
                
                await ShowLoader.InvokeAsync(false);
            }
        }

        private async Task AddorUpdateItem(CartItemsUpdatesRequest req)
        {
            try
            {
                await ShowLoader.InvokeAsync(true);

                var updateResult = await TerminalData.DataApi.CartItemUpdate(req, true);

                if (updateResult.IsSuccess)
                {
                    CartComponent.UpdateCartDetails(updateResult.Data);
                    await OnItemAddedToCart.InvokeAsync(updateResult.Data);
                }
                else
                {
                    ShowDialog(Strings.CartError, Strings.ItemNotAvailable);
                }
            }
            catch (Exception ex)
            {
                Console.WriteLine($"Exception while adding item to cart: {ex}");
            }
            finally
            {
                await ShowLoader.InvokeAsync(false);
            }
        }

        /// <summary>
        /// Loads the cart state for the widget from session storage if available; 
        /// otherwise, uses the current server-side cart state. Updates the component state accordingly.
        /// </summary>
        private async Task LoadItemListStateAsync()
        {
            try
            {
                var serverItemListState = ScreenLayoutData.ItemListObj;
                if (serverItemListState == null)
                    return;

                var cacheKey = $"{DashboardLayoutIdWithDeviceType}-{ScreenLayoutData.Identifier}";
                var cachedCartState = await SessionStorageService!.GetItemAsync<ItemList>(cacheKey);

                ScreenLayoutData.ItemListObj = cachedCartState ?? serverItemListState;

                if (ScreenLayoutData?.ItemListObj?.ShowQuickFilters == true)
                {
                    await RefreshQuickFilterArrowsAsync();
                }
            }
            catch (Exception ex)
            {
                Console.WriteLine($"Error loading cart state: {ex.Message}");
                if(ScreenLayoutData != null)
                {
                    ScreenLayoutData.ItemListObj = null;
                }
            }
            finally
            {
                await InvokeAsync(StateHasChanged);
            }
        }

        private SortBy _selectedSortBy = SortBy.Default;

        private List<ButtonConfigModel> OriginalButtons = new();

        private string SearchText = string.Empty;
        private List<ButtonConfigModel> AllButtons = new(); // All items from all screens
        private List<ButtonConfigModel> SearchResults = new();
        private bool IsSearchMode = false;

        private async Task OnSearchTextChanged(string value)
        {
            SearchText = value;
            await ApplySearchAndSort();
        }

        private async Task OnSearchKeyDown(KeyboardEventArgs e)
        {
            if (e.Key == "Enter")
            {
                await ApplySearchAndSort();
            }
        }

        /// <summary>
        /// Applies both search and sort logic on AllButtons or FilteredResults based on active filters and search text.
        /// Also recalculates grid layout if "ScreenFit" or "CustomFit" layout mode is active.
        /// </summary>
        private async Task ApplySearchAndSort()
        {
            var isSearchEmpty = string.IsNullOrWhiteSpace(SearchText?.Trim());
            var search = SearchText.Trim().ToLower();

          
            var baseFiltered = IsFilterMode
                ? ApplyFilterToList(AllButtons)
                : AllButtons;
            if (isSearchEmpty && !IsFilterMode)
            {
                IsSearchMode = false;
                SearchResults.Clear(); // avoid stale display
                SortButtons(_selectedSortBy); // fallback to default layout
 
                var totalButtons = ButtonLayoutScreen?.Buttons?.Count ?? 0;
                RecalculateGrid(totalButtons);
                await InvokeAsync(StateHasChanged);
                return;
            }

            if (isSearchEmpty && IsFilterMode)
            {
                var sorted = _selectedSortBy != SortBy.Default
                    ? SortList(baseFiltered, _selectedSortBy)
                    : baseFiltered;

                SearchResults = sorted;
                IsSearchMode = true;

                RecalculateGrid(SearchResults.Count);
                await InvokeAsync(StateHasChanged);
                return;
            }

            var searchFiltered = baseFiltered
                .Where(b =>
                    !string.IsNullOrWhiteSpace(b.ItemId) &&
                    (
                        (b.Item ?? b.NavigationName ?? "").ToLower().Contains(search)
                        || (b.ItemPrice ?? "").ToLower().Contains(search)
                    ))
                .ToList();

            var sortedSearch = _selectedSortBy != SortBy.Default
                ? SortList(searchFiltered, _selectedSortBy)
                : searchFiltered;

            SearchResults = sortedSearch;
            IsSearchMode = true;

            RecalculateGrid(SearchResults.Count);
            await InvokeAsync(StateHasChanged);
        }

        /// <summary>
        /// Recalculates the grid layout (columns and rows) based on the number of items
        /// and screen layout mode (ScreenFit or CustomFit). Adjusts column count if needed,
        /// and triggers button size recalculation.
        /// </summary>
        /// <param name="itemCount">Total number of items to display in the grid.</param>
        private void RecalculateGrid(int itemCount)
        {
            var layoutMode = ScreenLayoutData?.ItemListObj?.ViewButtonLayoutAs;

            // Check if layout mode is ScreenFit (1) or CustomFit (2)
            if (layoutMode == 1 || layoutMode == 2)
            {
                if (itemCount < (ButtonLayoutScreen?.Columns ?? 1))
                {
                    Columns = itemCount;
                }
                else
                {
                    Columns = ButtonLayoutScreen?.Columns ?? 1;
                }

                Rows = (int)Math.Ceiling((double)itemCount / Columns);
                SetCustomButtonSize();
            }
        }

        /// <summary>
        /// Determines if the given price string falls within the specified minimum and maximum price range.
        /// Supports both single price values (e.g., "$15") and range values (e.g., "10 - 20").
        /// </summary>
        /// <param name="priceString">The price string to evaluate. May contain a single value or a range, and may include a "$" symbol.</param>
        /// <param name="min">The minimum price of the filter range.</param>
        /// <param name="max">The maximum price of the filter range.</param>
        /// <returns>
        /// True if the price or any part of the price range falls within the [min, max] range; otherwise, false.
        /// </returns>
        private bool IsPriceWithinRange(string? priceString, decimal min, decimal max)
        {
            if (string.IsNullOrWhiteSpace(priceString))
                return false;

            // Remove dollar sign and whitespace
            priceString = priceString.Replace("$", "").Trim();

            // Handle range (e.g., "10 - 20")
            if (priceString.Contains('-'))
            {
                var parts = priceString.Split('-');
                if (parts.Length == 2 &&
                    decimal.TryParse(parts[0].Trim(), out var low) &&
                    decimal.TryParse(parts[1].Trim(), out var high))
                {
                    // Check for any overlap between price range and user-defined filter range
                    return high >= min && low <= max;
                }
            }
            // Handle single price (e.g., "$15")
            else if (decimal.TryParse(priceString, out var price))
            {
                return price >= min && price <= max;
            }

            return false;
        }

        /// <summary>
        /// Applies active filter criteria (category selection, stock availability, and price range)
        /// to the given list of buttons and returns the filtered list.
        /// </summary>
        /// <param name="source">The list of <see cref="ButtonConfigModel"/> items to filter.</param>
        /// <returns>A filtered list of <see cref="ButtonConfigModel"/> items that match all active filter conditions.</returns>
        private List<ButtonConfigModel> ApplyFilterToList(List<ButtonConfigModel> source)
        {
            var min = decimal.TryParse(Minimum, out var minVal) ? minVal : decimal.MinValue;
            var max = decimal.TryParse(Maximum, out var maxVal) ? maxVal : decimal.MaxValue;
            var selectedCategoryIds = categories.Where(c => c.IsChecked).Select(c => c.Id).ToList();

            return source.Where(b =>
                (!selectedCategoryIds.Any() || selectedCategoryIds.Contains(b.ItemCategoryId)) &&
                (_includeOutOfStock || !b.IsOutOfStock) &&
                IsPriceWithinRange(b.ItemPrice, min, max)
            ).ToList();
        }



        private string GetSortItemClass(SortBy option)
        {
            return _selectedSortBy == option ? "selected-sort-item" : string.Empty;
        }

        /// <summary>
        /// Updates the <c>Id</c> property of each item in the sorted list based on its position
        /// in a grid defined by <c>ButtonLayoutScreen.Rows</c> and <c>ButtonLayoutScreen.Columns</c>.
        /// The new ID is a string representing its row and column position (e.g., "00", "01", etc.).
        /// </summary>
        /// <param name="sortedList">The list of <see cref="ButtonConfigModel"/> items to update.</param>
        private void UpdateItemIdsBasedOnGrid(List<ButtonConfigModel> sortedList)
        {
            int index = 0;
            for (int row = 0; row < ButtonLayoutScreen.Rows; row++)
            {
                for (int col = 0; col < ButtonLayoutScreen.Columns; col++)
                {
                    if (index >= sortedList.Count) break;
                    sortedList[index].Id = $"{row}{col}";
                    index++;
                }
            }
        }

        /// <summary>
        /// Parses the minimum price from a price string which may represent a single price
        /// or a range (e.g., "10 - 20"). If a range is detected, the lower bound is returned.
        /// If the input is a single price (e.g., "$15"), it returns that value as a decimal.
        /// </summary>
        /// <param name="price">The input price string, optionally prefixed with a dollar sign and/or containing a range.</param>
        /// <returns>
        /// The parsed minimum price as <see cref="decimal?"/>. Returns <c>null</c> if parsing fails or the input is null/empty.
        /// </returns>
        private decimal? ParseMinPrice(string? price)
        {
            if (string.IsNullOrWhiteSpace(price))
                return null;

            price = price.Replace("$", "").Trim();
            var parts = price.Split('-', StringSplitOptions.RemoveEmptyEntries);

            if (parts.Length > 0 && decimal.TryParse(parts[0].Trim(), out var minPrice))
                return minPrice;

            if (decimal.TryParse(price, out var singlePrice))
                return singlePrice;

            return null;
        }

        /// <summary>
        /// Parses the maximum price from a price string which may represent a range
        /// (e.g., "10 - 20") or a single price (e.g., "$15").
        /// If a range is detected, the upper bound is returned. If a single value is provided, it returns that value.
        /// </summary>
        /// <param name="price">The input price string, optionally prefixed with a dollar sign and/or containing a range.</param>
        /// <returns>
        /// The parsed maximum price as <see cref="decimal?"/>. Returns <c>null</c> if parsing fails or the input is null/empty.
        /// </returns>
        private decimal? ParseMaxPrice(string? price)
        {
            if (string.IsNullOrWhiteSpace(price))
                return null;

            price = price.Replace("$", "").Trim();
            var parts = price.Split('-', StringSplitOptions.RemoveEmptyEntries);

            if (parts.Length > 1 && decimal.TryParse(parts[1].Trim(), out var maxPrice))
                return maxPrice;

            if (parts.Length == 1 && decimal.TryParse(parts[0].Trim(), out var singlePrice))
                return singlePrice;

            return null;
        }

        /// <summary>
        /// Sorts the item buttons based on the specified <paramref name="option"/>.
        /// If search mode is active, defers to <see cref="ApplySearchAndSort"/> to maintain consistency.
        /// Otherwise, sorts either the filtered results or the original button layout, and updates the item grid accordingly.
        /// </summary>
        /// <param name="option">The sorting criteria to apply (Default, Alphabetically, PriceAscending, PriceDescending).</param>
        private void SortButtons(SortBy option)
        {
            _selectedSortBy = option;

         
            if (IsSearchMode)
            {
                _ = ApplySearchAndSort(); 
                return;
            }

            List<ButtonConfigModel> source;

            if (IsFilterMode)
            {
                source = FilteredResults;
            }
            else if (ButtonLayoutScreen?.Buttons != null)
            {
                source = ButtonLayoutScreen.Buttons;
            }
            else
            {
                source = new();
            }

            List<ButtonConfigModel> sortedList;

            if (option == SortBy.Default)
            {
                sortedList = OriginalButtons
                    .Select(b => new ButtonConfigModel
                    {
                        Type = b.Type,
                        Id = b.Id,
                        Item = b.Item,
                        ItemId = b.ItemId,
                        ImageId = b.ImageId,
                        ItemPrice = b.ItemPrice,
                        RowPosition = b.RowPosition,
                        ItemCategory = b.ItemCategory,
                        ItemCategoryId = b.ItemCategoryId,
                        TextColor = b.TextColor,
                        ColumnPosition = b.ColumnPosition,
                        ShowImageOnButton = b.ShowImageOnButton,
                        ButtonColor = b.ButtonColor,
                        NavigationName = b.NavigationName,
                        NavigationTarget = b.NavigationTarget,
                        ShowPriceOnButton = b.ShowPriceOnButton,
                        ShowAddButtonTextOnButton = b.ShowAddButtonTextOnButton,
                        ShowAdditionalInfoOnButton = b.ShowAdditionalInfoOnButton,
                        ShowItemNameOnButton = b.ShowItemNameOnButton,
                    })
                    .ToList();
            }
            else
            {
                sortedList = SortList(source, option);

                if (!IsFilterMode)
                {
                    UpdateItemIdsBasedOnGrid(sortedList);
                }
            }

            if (IsFilterMode)
            {
                FilteredResults = sortedList;
            }
            else
            {
                ButtonLayoutScreen.Buttons = sortedList;
            }

            InvokeAsync(StateHasChanged);
        }

        /// <summary>
        /// Sorts a given list of <see cref="ButtonConfigModel"/> based on the specified <paramref name="option"/>.
        /// Supports alphabetical and price-based sorting (ascending/descending).
        /// </summary>
        /// <param name="list">The list of buttons to be sorted.</param>
        /// <param name="option">The sort option to apply (Alphabetically, PriceAscending, PriceDescending).</param>
        /// <returns>A new sorted list of <see cref="ButtonConfigModel"/> based on the specified option.</returns>
        private List<ButtonConfigModel> SortList(List<ButtonConfigModel> list, SortBy option)
        {
            return option switch
            {
                SortBy.Alphabetically => list
                    .OrderBy(b =>
                        !string.IsNullOrWhiteSpace(b.Item) ? b.Item :
                        b.NavigationName ?? string.Empty,
                        StringComparer.OrdinalIgnoreCase)
                    .ToList(),

                SortBy.PriceAscending => list
                    .OrderBy(b => ParseMinPrice(b.ItemPrice) ?? decimal.MaxValue)
                    .ToList(),

                SortBy.PriceDescending => list
                    .OrderByDescending(b => ParseMaxPrice(b.ItemPrice) ?? decimal.MinValue)
                    .ToList(),

                _ => list
            };
        }

        /// <summary>
        /// Fetches the list of active categories from the API and populates the <c>categories</c> list,
        /// if it is currently empty. This is used to build the filter UI dynamically.
        /// </summary>
        private async void GetCategoryList()
        {
            var response = await TerminalData.DataApi.CategorySearch(new CategorySearchRequest
            {
                IncludeInactive = false,
                Limit = int.MaxValue,
                ReturnCount = true,
                Order = 1,
                Offset = 0
            });

            _allCategories.Clear();
            var list = response?.Data ?? new List<CategoryModel>();

            foreach (var item in list)
                _allCategories.Add(new Category(item.Name, false, item.CategoryId));

            RebuildVisibleCategoriesFromLayout();
        }

        /// <summary>
        /// Rebuilds the in-memory <c>categories</c> collection so that Filters and Quick Filters
        /// show only categories that actually appear in the currently loaded button layout
        /// (across all screens).
        /// </summary>
        private void RebuildVisibleCategoriesFromLayout()
        {
            // Keep track of currently selected chips so we can preserve them
            var previouslyChecked = new HashSet<string>(
                categories.Where(c => c.IsChecked).Select(c => c.Id),
                StringComparer.OrdinalIgnoreCase
            );

            // Get all category IDs that are actually present on item-buttons in this layout
            var usedCategoryIds = new HashSet<string>(
                AllButtons
                    .Where(b => !string.IsNullOrWhiteSpace(b.ItemId) && !string.IsNullOrWhiteSpace(b.ItemCategoryId))
                    .Select(b => b.ItemCategoryId!),
                StringComparer.OrdinalIgnoreCase
            );

            categories = _allCategories
                .Where(c => usedCategoryIds.Contains(c.Id))
                .GroupBy(c => c.Id, StringComparer.OrdinalIgnoreCase)
                .Select(g =>
                {
                    var first = g.First();
                    return new Category(
                        first.Name,
                        previouslyChecked.Contains(first.Id),
                        first.Id
                    );
                })
                .OrderBy(c => c.Name, StringComparer.OrdinalIgnoreCase)
                .ToList();

            // Refresh UI + arrow state for the quick-filter strip
            _ = InvokeAsync(StateHasChanged);
            _ = RefreshQuickFilterArrowsAsync();
        }


        /// <summary>
        /// Retrieves the list of category IDs that are currently selected (checked) by the user
        /// from the category filter options.
        /// </summary>
        /// <returns>List of selected category ID strings.</returns>
        private List<string> GetSelectedCategoryIds()
        {
            return categories.Where(c => c.IsChecked).Select(c => c.Id).ToList();
        }

        /// <summary>
        /// Checks whether a given price falls within a specified minimum and maximum range.
        /// </summary>
        /// <param name="price">The price to validate.</param>
        /// <param name="min">The minimum allowed price (nullable).</param>
        /// <param name="max">The maximum allowed price (nullable).</param>
        /// <returns>
        /// True if the price is within range; otherwise, false.
        /// </returns>
        private bool PriceInRange(decimal? price, decimal? min, decimal? max)
        {
            if (price == null) return false;
            if (min.HasValue && price < min.Value) return false;
            if (max.HasValue && price > max.Value) return false;
            return true;
        }
        private decimal? TryParseDecimal(string value)
        {
            return decimal.TryParse(value, out var result) ? result : (decimal?)null;
        }

        /// <summary>
        /// Applies active filters (category/price/stock) and combines with search & sort.
        /// Also computes IsFilterMode based on whether any quick/main filters are active.
        /// </summary>
        private async void ApplyFilterAndRecalculate()
        {
            decimal? minDecimal = TryParseDecimal(Minimum);
            decimal? maxDecimal = TryParseDecimal(Maximum);

            if (minDecimal.HasValue && maxDecimal.HasValue && minDecimal > maxDecimal)
            {
                (minDecimal, maxDecimal) = (maxDecimal, minDecimal);
            }

            var anyCategory = GetSelectedCategoryIds().Count > 0;
            var anyPrice = !string.IsNullOrWhiteSpace(Minimum) || !string.IsNullOrWhiteSpace(Maximum);
            var stockFilterActive = !_includeOutOfStock;

            IsFilterMode = anyCategory || anyPrice || stockFilterActive;
            FilterApplied = IsFilterMode;

            if (!IsFilterMode && string.IsNullOrWhiteSpace(SearchText))
            {
                // Nothing to filter or search — revert to layout view
                IsSearchMode = false;
                SortButtons(_selectedSortBy);
                var totalButtons = ButtonLayoutScreen?.Buttons?.Count ?? 0;
                RecalculateGrid(totalButtons);
                await RefreshQuickFilterArrowsAsync();
                await InvokeAsync(StateHasChanged);
                return;
            }

            var filtered = AllButtons
                .Where(b =>
                    !string.IsNullOrWhiteSpace(b.ItemId) &&
                    (_includeOutOfStock || !b.IsOutOfStock) &&
                    (!anyCategory || GetSelectedCategoryIds().Contains(b.ItemCategoryId ?? "")) &&
                    PriceInRange(ParseMinPrice(b.ItemPrice), minDecimal, maxDecimal)
                )
                .ToList();

            if (!string.IsNullOrWhiteSpace(SearchText))
            {
                var search = SearchText.Trim().ToLower();
                filtered = filtered
                    .Where(b =>
                        (b.Item ?? b.NavigationName ?? "").ToLower().Contains(search) ||
                        (b.ItemPrice ?? "").ToLower().Contains(search))
                    .ToList();
            }

            var sorted = SortList(filtered, _selectedSortBy);
            SearchResults = sorted;
            IsSearchMode = true;
            FilteredResults = filtered;

            RecalculateGrid(SearchResults.Count);

            await RefreshQuickFilterArrowsAsync();
            await InvokeAsync(StateHasChanged);
        }
        public bool FilterApplied { get; set; }

        private void ToggleOpenSortPopup()
        {
            _openSortMenu = !_openSortMenu;
        }

        private void OnSortBySelected(SortBy option)
        {
            _selectedSortBy = option;

            // Close menu
            _openSortMenu = false;

            SortButtons(option);
        }

        private void ToggleFilterSideSheet()
        {
            _openFilters = !_openFilters;
            if (!_openFilters && !IsFilterMode)
            {
                foreach (var category in categories)
                    category.IsChecked = false;
            }

        }

        /// <summary>
        /// Clears all active filters and updates the item list UI accordingly. Resets FilteredResults and FilterApplied flags.
        /// If search is active, re-applies search and sort; otherwise resets to original layout.
        /// </summary>
        private async Task OnClearFilterClicked()
        {
            Minimum = string.Empty;
            Maximum = string.Empty;
            _includeOutOfStock = true;

            foreach (var category in categories)
                category.IsChecked = false;

            FilterApplied = false;
            IsFilterMode = false;
            FilteredResults.Clear();

            if (!string.IsNullOrWhiteSpace(SearchText))
            {
                await ApplySearchAndSort();
            }
            else
            {
                SortButtons(_selectedSortBy);
                IsSearchMode = false;

                    var totalButtons = ButtonLayoutScreen?.Buttons?.Count ?? 0;
                    RecalculateGrid(totalButtons);
            }

            _openFilters = false;
            await RefreshQuickFilterArrowsAsync();
            await InvokeAsync(StateHasChanged);
        }


        private void OnApplyFilterClicked()
        {
            ApplyFilterAndRecalculate();
            FilterApplied = true;
            ToggleFilterSideSheet();
            InvokeAsync(StateHasChanged);
        }

        private class Category
        {
            public string Name = string.Empty;
            public bool IsChecked = false;
            public string Id = string.Empty;

            public Category(string Name, bool IsChecked, string id)
            {
                this.Name = Name;
                this.IsChecked = IsChecked;
                Id = id;
            }

            public string GetName()
            {
                return Name;
            }

            public bool GetIsChecked()
            {
                return IsChecked;
            }
            public string GetId()
            {
                return Id;
            }

            public void SetIsChecked(bool IsChecked)
            {
                this.IsChecked = IsChecked;
            }
        }

        /// <summary>
        /// Refreshes the enabled/disabled state of the quick filter scroll arrows
        /// by checking whether the scrollable container can scroll left or right.
        /// </summary>
        /// <remarks>
        /// This method queries the client-side JS interop method "qf.canScroll" 
        /// to determine if left/right scrolling is possible, and updates 
        /// <c>canScrollLeft</c> and <c>canScrollRight</c> accordingly.
        /// A UI refresh is triggered only if the state changes.
        /// </remarks>
        private async Task RefreshQuickFilterArrowsAsync()
        {
            try
            {
                var info = await jsRunTime.InvokeAsync<ScrollInfo>("qf.canScroll", quickFilterScrollRef);

                // Only trigger a render if something actually changed
                bool changed = (info.left != canScrollLeft) || (info.right != canScrollRight);
                canScrollLeft = info.left;
                canScrollRight = info.right;

                if (changed)
                    await InvokeAsync(StateHasChanged);
            }
            catch
            {
                // If the element isn't available yet, don't render-loop
                // and don't flip state. Just leave as-is.
            }
        }

        /// <summary>
        /// Represents scrollability information for the quick filter bar.
        /// </summary>
        /// <param name="left">True if the bar can scroll left.</param>
        /// <param name="right">True if the bar can scroll right.</param>
        private record ScrollInfo(bool left, bool right);

        /// <summary>
        /// Event handler called when the quick filter bar is scrolled manually.
        /// Refreshes arrow state to match the current scroll position.
        /// </summary>
        private async Task OnQuickFilterScrolled()
        {
            await RefreshQuickFilterArrowsAsync();
        }

        /// <summary>
        /// Scrolls the quick filter bar one "page" to the right and refreshes arrow state.
        /// </summary>
        private async Task ScrollQuickFilterLeft()
        {
            await jsRunTime.InvokeVoidAsync("qf.scrollBy", quickFilterScrollRef, -1);
            await RefreshQuickFilterArrowsAsync();
        }

        /// <summary>
        /// Scrolls the quick filter bar one "page" to the left and refreshes arrow state.
        /// </summary>
        private async Task ScrollQuickFilterRight()
        {
            await jsRunTime.InvokeVoidAsync("qf.scrollBy", quickFilterScrollRef, 1);
            await RefreshQuickFilterArrowsAsync();
        }

        /// <summary>
        /// Handles clicks on quick filter chips, toggling their selection state.
        /// Also applies the filter logic and recalculates the item listing.
        /// </summary>
        /// <param name="category">The category whose chip was clicked.</param>
        private async Task OnQuickFilterChipClicked(Category category)
        {
            category.IsChecked = !category.IsChecked;
            ApplyFilterAndRecalculate();
            await RefreshQuickFilterArrowsAsync();
        }
    }
}
