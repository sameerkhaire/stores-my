using EmbeddedApiInterface.Extensions;
using Microsoft.AspNetCore.Components;
using Microsoft.JSInterop;
using MudBlazor;
using Nextended.Core.Extensions;
using StoreApi;
using StoreInterface.Enums;
using StoreInterface.Models.Item;
using StoreInterface.Models.Trans;
using StoresUI.Shared.Resources;
using StoreUI.Pages.Interfaces;
using StoreUI.Pages.Pages.Payment_Plugin;
using StoreUI.Pages.Services;
using System.ComponentModel.DataAnnotations;

namespace StoreUI.Pages.Pages.CommonComponents.DashboardLayout
{
    public class CartItem
    {
        public string Name { get; set; } = string.Empty;

        public string Price { get; set; } = string.Empty;
    }


    public class CustomCartItemModel
    {
        public CartItemModel CartItem = new CartItemModel();

        public bool HasAnyError { get; set; }
        public string? ErrorQuantity { get; set; }

    }

    public partial class CartComponent : BaseWidgetComponent
    {
        // #4E6379
        // public const string Settings = "<path fill-rule=\"evenodd\" clip-rule=\"evenodd\" d=\"M8 12C8 9.49086 9.49086 8 12 8C14.5091 8 16 9.49086 16 12C16 14.5091 14.5091 16 12 16C9.49086 16 8 14.5091 8 12ZM12 10C10.8954 10 10 10.8954 10 12C10 13.1046 10.8954 14 12 14C13.1046 14 14 13.1046 14 12C14 10.8954 13.1046 10 12 10Z\" fill=\"#4E6379\"/><path fill-rule=\"evenodd\" clip-rule=\"evenodd\" d=\"M12 2C11.0477 2 10.25 2.79775 10.25 3.75V3.97414C10.2458 4.93685 9.73347 5.83107 8.99394 6.16714C8.90943 6.20336 8.82054 6.22979 8.72979 6.24354C7.84875 6.52587 6.92514 6.30852 6.40074 5.76488L6.39284 5.75715L6.33289 5.69712C6.14531 5.50932 5.89904 5.40429 5.637 5.40429C5.37496 5.40429 5.12869 5.50901 4.94111 5.69681L4.94041 5.69752C4.75282 5.88532 4.64739 6.13159 4.64739 6.39362C4.64739 6.65566 4.75282 6.90193 4.94041 7.08973L5.00992 7.15924C5.73505 7.89962 5.93971 9.02086 5.52745 9.97502C5.14345 10.9493 4.19068 11.6545 3.11338 11.6807L3.09001 11.681H3C2.04775 11.681 1.25 12.4788 1.25 13.431V13.5741C1.25381 14.5212 2.04775 15.318 3 15.318H3.18182C3.974 15.318 4.67479 15.8226 5.03302 16.5331C5.39868 17.2468 5.22113 18.0137 4.76488 18.5993L4.75715 18.6072L4.69712 18.6671C4.50932 18.8547 4.40429 19.101 4.40429 19.363C4.40429 19.625 4.50901 19.8713 4.69681 20.0589L4.69752 20.0596C4.88532 20.2472 5.13159 20.3526 5.39362 20.3526C5.65566 20.3526 5.90193 20.2472 6.08973 20.0596L6.15924 19.9901C6.89962 19.265 8.02086 19.0603 8.97502 19.4726C9.9493 19.8566 10.6545 20.8093 10.6807 21.8866L10.681 21.91V22C10.681 22.9523 11.4788 23.75 12.431 23.75H12.5741C13.5212 23.7462 14.318 22.9523 14.318 22H14.318V21.8182C14.318 21.026 14.8226 20.3252 15.5331 19.967C16.2468 19.6013 17.0137 19.7789 17.5993 20.2351L17.6072 20.2428L17.6671 20.3029C17.8547 20.4907 18.101 20.5957 18.363 20.5957C18.625 20.5957 18.8713 20.491 19.0589 20.3032L19.0596 20.3025C19.2472 20.1147 19.3526 19.8684 19.3526 19.6064C19.3526 19.3443 19.2472 19.0981 19.0596 18.9103L18.9901 18.8408C18.265 18.1004 18.0603 16.9791 18.4726 16.025C18.8566 15.0507 19.8093 14.3455 20.8866 14.3193L20.91 14.319H21C21.9523 14.319 22.75 13.5212 22.75 12.569V12.4259C22.7462 11.4788 21.9523 10.682 21 10.682H20.8182C20.026 10.682 19.3252 10.1774 18.967 9.46694C18.6013 8.75324 18.7789 7.98634 19.2351 7.40074L19.2428 7.39284L19.3029 7.33289C19.4907 7.14531 19.5957 6.89904 19.5957 6.637C19.5957 6.37496 19.491 6.12869 19.3032 5.94111L19.3025 5.94041C19.1147 5.75282 18.8684 5.64739 18.6064 5.64739C18.3443 5.64739 18.0981 5.75282 17.9103 5.94041L17.8408 6.00992C17.1004 6.73505 15.9791 6.93971 15.025 6.52745C14.0507 6.14345 13.3455 5.19068 13.3193 4.11338L13.319 4.09001V4C13.319 3.04775 12.5212 2.25 11.569 2.25H11.4259C10.4788 2.25381 9.682 3.04775 9.682 4H9.682V4.18182C9.682 4.974 9.1774 5.67479 8.46694 6.03302C7.75324 6.39868 6.98634 6.22113 6.40074 5.76488Z\" fill=\"#000\"/>";

        public const string Delete =
            "<path d=\"M9.6 10.4C10.1 10.4 10.5 10.8 10.5 11.3V18C10.5 18.5 10.1 18.9 9.6 18.9C9.1 18.9 8.7 18.5 8.7 18V11.3C8.7 10.8 9.1 10.4 9.6 10.4Z\" fill=\"#B42318\"/><path d=\"M15.3 11.3C15.3 10.8 14.9 10.4 14.4 10.4C13.9 10.4 13.5 10.8 13.5 11.3V18C13.5 18.5 13.9 18.9 14.4 18.9C14.9 18.9 15.3 18.5 15.3 18V11.3Z\" fill=\"#B42318\"/><path fill-rule=\"evenodd\" clip-rule=\"evenodd\" d=\"M6.3 5.3V4C6.3 2.4 7.6 1 9.3 1H14.7C16.4 1 17.7 2.4 17.7 4V5.3H21C21.5 5.3 22 5.7 22 6.2C22 6.7 21.5 7.1 21 7.1H20V20C20 21.6 18.7 23 17 23H6.3C4.7 23 3.3 21.6 3.3 20V7.1H2C1.5 7.1 1 6.7 1 6.2C1 5.7 1.5 5.3 2 5.3H6.3ZM8.7 4C8.7 3.5 9.1 3.1 9.6 3.1H14.4C14.9 3.1 15.3 3.5 15.3 4V5.3H8.7V4ZM18.3 7.1V20C18.3 20.5 17.9 20.9 17.4 20.9H6.3C5.8 20.9 5.4 20.5 5.4 20V7.1H18.3Z\" fill=\"#B42318\"/>";

        public const string Coupon =
            "<path d=\"M1.131 1.333C1.131 0.889 1.512 0.5 1.956 0.5H9.956C10.167 0.5 10.367 0.583 10.522 0.739L17.37 7.587C18.3 8.518 18.3 10.037 17.37 10.968L17.368 10.97L11.637 16.701C11.209 17.129 10.649 17.368 10.07 17.368C9.49 17.368 8.931 17.129 8.503 16.701L1.652 9.862C1.497 9.707 1.4 9.508 1.4 9.297V1.333H1.131ZM2.7 2V9.023L9.615 15.944L9.616 15.945C9.77 16.099 9.97 16.185 10.17 16.185C10.37 16.185 10.57 16.099 10.724 15.945L16.455 10.214L16.456 10.213C16.756 9.914 16.756 9.419 16.456 9.12L16.455 9.119L9.541 2.2H2.7Z\" fill=\"#287F74\"/><path d=\"M8.33 6.633C8.33 7.37 7.737 7.963 7 7.963C6.263 7.963 5.67 7.37 5.67 6.633C5.67 5.896 6.263 5.303 7 5.303C7.737 5.303 8.33 5.896 8.33 6.633Z\" fill=\"#287F74\"/>";

        public List<CustomCartItemModel> CartItems { get; set; } = new List<CustomCartItemModel>();

        [Parameter]
        public EventCallback OnClickOfCompressCart { get; set; }

        [Parameter, EditorRequired] public double Width { get; set; } = 0;

        [Inject] public ISnackbar? Snackbar { get; set; }
        [Inject] public IJSRuntime? JS { get; set; }

        [Inject] private IJSRuntime JSRuntime { get; set; }
        public bool IsCheckoutSummaryVisible { get; set; }

        public bool IsCartEmpty { get; set; } = true;

        // Tracks latest "request number" per cart row/item
        private readonly Dictionary<string, long> _qtyReqSeq = new();

        // (Optional but recommended) cancel in-flight calls per item to reduce load
        private readonly Dictionary<string, CancellationTokenSource> _qtyReqCts = new();

        public string QuantityNotAvailableTextStyle => string.Format("color:#916E15; flex: 1; font-size: 14px");
        public string ItemNameStyle => string.Format("color: #13181D; flex: 1; font-size: {0}", ScreenLayoutData.CartObj?.FontSize);

        public string PriceStyle => string.Format("color: #13181D; font-weight: bold; font-size: {0};margin-right:8px;", ScreenLayoutData.CartObj?.FontSize);

        public string PaymentDetailStyle => string.Format("font-weight: bold; font-size: {0}", ScreenLayoutData.CartObj?.FontSize);

        public string SmallStyle =>
            $"margin-left: 4px; font-weight: normal; font-size: {ScreenLayoutData.CartObj?.SmallFontSize}";
        public double SubTotal { get; set; } = 0;
        public double Tax { get; set; } = 0;
        public double Discount { get; set; } = 0;
        public double Total { get; set; } = 0;

        public double TotalItems { get; set; } = 0;
        public double TotalQuantity { get; set; } = 0;
        [Inject] public IDialogService DialogService { get; set; }

        [Inject] public IAppStorageService? SessionStorageService { get; set; }

        /// <summary>
        /// This parameter contains the dashboard layout id which is associated with [ScreenLayoutDetailsModel]
        /// </summary>
        [Parameter, Required]
        public string DashboardLayoutIdWithDeviceType { get; set; } = string.Empty;

        private bool _isCartLoading;
        public bool IsCartLoading
        {
            get => _isCartLoading;
            set
            {
                _isCartLoading = value;
                InvokeAsync(StateHasChanged);
            }
        }

        public bool IsInValidCart { get; set; } = true;

        public string CartNote { get; set; }
        public string DiscountCode { get; set; }
        public double DiscountAmount { get; set; }
        public bool IsDiscountCodeApplied { get; set; }
        public string DiscountSummary { get; set; }

        private bool _isMakePaymentLoading = false;

        private bool _isOpeningPaymentDialog = false;

        private bool _paymentDialogOpen = false;

        private CartModel CartData { get; set; }

        private CarryOutMode _carryOutMode = TerminalData.DataApi.StoreUser.Terminal.TerminalConfig.CarryOutMode;
        private readonly bool _isCarryOutModeSetToBoth = TerminalData.DataApi.StoreUser.Terminal.TerminalConfig.CarryOutMode == CarryOutMode.Both;

        [Inject] HomePageCallbackService? HomePageActionCallback { get; set; }
        public CartComponent()
        {

        }
        protected override async Task OnInitializedAsync()
        {
            await GetCartList();
        }
        /// <summary>
        /// Retrieves the list of items in the cart from the API, updates the cart state, 
        /// and recalculates the total price. Provides user feedback in case of errors.
        /// </summary>
        public async Task GetCartList()
        {
            try
            {
                IsCartLoading = true;
                ResetCart();

                var result = await TerminalData.DataApi.CartGet(true);
                if (result.IsSuccess && result?.Data?.Items.Count > 0)
                {
                    UpdateCartDetails(result.Data);

                }
                else
                {
                    CartItems.Clear();
                    IsCartEmpty = true;
                }
            }
            catch (Exception ex)
            {
                Console.WriteLine($"Error fetching cart list: {ex.Message}");
            }
            finally
            {
                IsCartLoading = false;
                await UpdatePrice();
            }
        }

        private static string GetCartRowKey(CustomCartItemModel item, List<CartItemModifierOption>? modifiers)
        {
            var modsKey = modifiers == null
                ? ""
                : string.Join("|", modifiers.Select(m => $"{m.OptionId}:{m.TextValue}"));

            return $"{item.CartItem.ItemId}|{item.CartItem.Price}|{(item.CartItem.Note ?? "")}|{modsKey}";
        }

        private void ResetCart()
        {
            Discount = SubTotal = 0;
            CartNote = string.Empty;
            DiscountCode = string.Empty;
            IsDiscountCodeApplied = false;
        }
        protected override async Task OnParametersSetAsync()
        {
            _ = base.OnParametersSetAsync();
            await LoadCartStateAsync();
            SetCartState();
        }

        private void SetCartState()
        {
            IsCheckoutSummaryVisible = !ScreenLayoutData.CartObj?.CollapsePaymentDetails ?? true;
        }

        /// <summary>
        /// Deletes a cart item and refreshes the cart. Provides user feedback for success or failure.
        /// </summary>
        /// <param name="itemIndex">The index of the item to be removed from the cart.</param>
        public async Task OnCartItemDeleted(int itemIndex)
        {
            var item = CartItems[itemIndex];

            List<CartItemModifierOption>? itemModifiers = null;

            if (item?.CartItem.Options is { Count: > 0 })
            {
                itemModifiers = item.CartItem.Options
                    .Where(o => !string.IsNullOrWhiteSpace(o.OptionId))
                    .Select(o => new CartItemModifierOption
                    {
                        OptionId = o.OptionId!.Trim(),
                        TextValue = (o.TextValue ?? string.Empty).Trim()
                    })
                    .ToList();

                if (itemModifiers.Count == 0)
                    itemModifiers = null;
            }

            var result = await TerminalData.DataApi.CartItemUpdate(new CartItemsUpdatesRequest
            {
                Items = new List<CartItemUpdate> { new CartItemUpdate { ItemId = item.CartItem.ItemId, Quantity = 0, ModifierOptions = itemModifiers, Price = item.CartItem.Price, Note = item.CartItem.Note } }
            }, true);

            if (result.IsSuccess)
            {
                UpdateCartDetails(result.Data);
            }
            else
            {
                await ShowDialog("Error", result.Error.Message);
            }
        }

        public void OnToggleCartHasItems()
        {
            IsCartEmpty = !IsCartEmpty;
        }

        public void OnToggleCheckoutSummaryVisibility()
        {
            IsCheckoutSummaryVisible = !IsCheckoutSummaryVisible;
        }

        /// <summary>
        /// Updates the quantity of a cart item and refreshes the cart. Provides user feedback for success or failure.
        /// </summary>
        /// <param name="index">The index of the item in the cart.</param>
        /// <param name="value">The new quantity value.</param>
        private async Task OnStepperValueChanged(int index, int value)
        {
            var item = CartItems[index];
            if (item.CartItem.Quantity == value)
                return;

            // Build modifiers exactly like you already do
            List<CartItemModifierOption>? itemModifiers = null;

            if (item?.CartItem.Options is { Count: > 0 })
            {
                itemModifiers = item.CartItem.Options
                    .Where(o => !string.IsNullOrWhiteSpace(o.OptionId))
                    .Select(o => new CartItemModifierOption
                    {
                        OptionId = o.OptionId!.Trim(),
                        TextValue = (o.TextValue ?? string.Empty).Trim()
                    })
                    .ToList();

                if (itemModifiers.Count == 0)
                    itemModifiers = null;
            }

            // Create a stable key for this cart row
            var key = GetCartRowKey(item, itemModifiers);

            // Increase sequence number for this row
            _qtyReqSeq.TryGetValue(key, out var seq);
            seq++;
            _qtyReqSeq[key] = seq;
            var mySeq = seq;

            // Cancel any in-flight request for the same row (optional but recommended)
            if (_qtyReqCts.TryGetValue(key, out var oldCts))
            {
                oldCts.Cancel();
                oldCts.Dispose();
            }

            var cts = new CancellationTokenSource();
            _qtyReqCts[key] = cts;

            // Optimistic UI update (prevents jumpy UI)
            item.CartItem.Quantity = value;
            StateHasChanged();

            try
            {
                var result = await TerminalData.DataApi.CartItemUpdate(new CartItemsUpdatesRequest
                {
                    Items = new List<CartItemUpdate>
            {
                new CartItemUpdate
                {
                    ItemId = item.CartItem.ItemId,
                    Quantity = value,
                    ModifierOptions = itemModifiers,
                    Price = item.CartItem.Price,
                    Note = item.CartItem.Note
                }
            }
                }, true /*, cts.Token */);

                // If a newer request happened, ignore this response (prevents 19 -> 18 flicker)
                if (_qtyReqSeq.TryGetValue(key, out var latest) && latest != mySeq)
                    return;

                if (result.IsSuccess)
                {
                    UpdateCartDetails(result.Data);
                }
                else
                {
                    await ShowDialog("Error", result.Error.Message);
                }
            }
            catch (OperationCanceledException)
            {
                // Expected when user clicks quickly (because we cancel older requests)
            }
            finally
            {
                // Cleanup only if the CTS is still ours
                if (_qtyReqCts.TryGetValue(key, out var current) && ReferenceEquals(current, cts))
                    _qtyReqCts.Remove(key);

                cts.Dispose();
            }
        }


        private async void OnStepperValidationChanged(bool value, string qty, CustomCartItemModel cartItem)
        {
            cartItem.HasAnyError = value;
            cartItem.ErrorQuantity = qty;

            UpdatePaymentButtonState();
            await InvokeAsync(StateHasChanged);
        }

        private void OnClickToOpenCartInMobile()
        {
            OnClickOfCompressCart.InvokeAsync();
        }

        /// <summary>
        /// Opens a dialog to edit a cart item. Updates the cart based on user input.
        /// </summary>
        /// <param name="data">The cart item to edit.</param>
        private async Task OnEditItemClick(CustomCartItemModel data)
        {
            try
            {
                var itemDetails = await GetItemData(data.CartItem.ItemId, true);
                if (itemDetails == null)
                {
                    await ShowDialog("Error", "Failed to load item details.");
                    return;
                }

                var parameters = new DialogParameters<AddToCartItemSelectionPopup>
        {
            { dialog => dialog.Title, itemDetails.Name },
            { dialog => dialog.Description, itemDetails.Description },
            { dialog => dialog.Varients, itemDetails.Attributes },
            { dialog => dialog.Quantity, data.CartItem.Quantity },
            { dialog => dialog.Price, Convert.ToDouble(itemDetails.Price) },
            { dialog => dialog.SelectedAttributes, data.CartItem.Attributes.Clone() },
            { dialog => dialog.Item, itemDetails },
            { dialog => dialog.IsEditMode, true },
            { dialog => dialog.InitialOptions, data.CartItem.Options?.ToList() },
            { dialog => dialog.ExistingCartUnitPrice, Convert.ToDecimal(data.CartItem.Price) }, // per-unit
            // NEW: seed the popup with the line total that is already in the cart
            { dialog => dialog.ExistingCartLinePrice, Convert.ToDecimal(data.CartItem.Price) },
            { dialog => dialog.Note, data.CartItem.Note }
        };

                if (data.CartItem.AvailableQuantity != null)
                {
                    parameters.Add(nameof(AddToCartItemSelectionPopup.MaxQuantity), data.CartItem.AvailableQuantity);
                }

                var options = new DialogOptions();
                var dialog = await DialogService.ShowAsync<AddToCartItemSelectionPopup>(string.Empty, parameters, options);
                var response = await dialog.Result;

                if (response != null && !response.Canceled)
                {
                    if (response.Data is CartItemsUpdatesRequest cartReq)
                    {
                        await AddItemToCart(cartReq, CartItems.IndexOf(data));

                    }
                }
            }
            catch (Exception ex)
            {
                Console.WriteLine($"Error editing item: {ex.Message}");
                await ShowDialog("Error", "An error occurred while editing the item.");
            }
        }


        // --- Add to CartComponent.razor.cs (replace the whole method) ---

        /// <summary>
        /// Adds or updates an item in the cart after editing a line.
        /// If the edited line now matches another line (same item/modifiers/note/price),
        /// we MERGE by increasing that line's quantity and removing the edited line.
        /// Otherwise, we do the original replace (remove old + add edited).
        /// </summary>
        private async Task AddItemToCart(CartItemsUpdatesRequest? cardItemUpdateRequest, int currentIndex)
        {
            var newItem = cardItemUpdateRequest?.Items?.FirstOrDefault();
            if (newItem == null) return;

            try
            {
                if (currentIndex < 0 || currentIndex >= CartItems.Count)
                    return;

                var currentItem = CartItems[currentIndex];

                // Existing (edited) line's modifiers (to remove precisely)
                List<CartItemModifierOption>? currentLineMods = null;
                if (currentItem?.CartItem.Options is { Count: > 0 })
                {
                    currentLineMods = currentItem.CartItem.Options
                        .Where(o => !string.IsNullOrWhiteSpace(o.OptionId))
                        .Select(o => new CartItemModifierOption
                        {
                            OptionId = o.OptionId!.Trim(),
                            TextValue = (o.TextValue ?? string.Empty).Trim()
                        })
                        .ToList();

                    if (currentLineMods.Count == 0) currentLineMods = null;
                }

                // Build the "remove old edited line" update
                var removeOld = new CartItemUpdate
                {
                    ItemId = currentItem.CartItem.ItemId,
                    Quantity = 0,
                    ModifierOptions = currentLineMods,
                    Note = currentItem.CartItem.Note
                };

                // Look for another line (NOT the current one) that matches item+modifiers+price, ignoring note
                CustomCartItemModel? mergeTarget = CartItems
                    .Where((ci, idx) => idx != currentIndex)
                    .FirstOrDefault(ci =>
                        ci.CartItem.ItemId == (newItem.ItemId ?? string.Empty) &&
                        SameModifiers(ci.CartItem.Options, newItem.ModifierOptions) &&
                        VariablePriceCompatible(
                            cartStoredPrice: Convert.ToDecimal(ci.CartItem.Price),
                            cartQty: ci.CartItem.Quantity,
                            reqPrice: newItem.Price,               // per-unit for variable price
                            reqQty: Convert.ToInt32(newItem.Quantity)
                        ));

                var updates = new List<CartItemUpdate> { removeOld };

                if (mergeTarget != null)
                {
                    // Remove the existing target line so we can add a single merged line
                    List<CartItemModifierOption>? targetMods = null;
                    if (mergeTarget.CartItem.Options is { Count: > 0 })
                    {
                        targetMods = mergeTarget.CartItem.Options
                            .Where(o => !string.IsNullOrWhiteSpace(o.OptionId))
                            .Select(o => new CartItemModifierOption
                            {
                                OptionId = o.OptionId!.Trim(),
                                TextValue = (o.TextValue ?? string.Empty).Trim()
                            })
                            .ToList();

                        if (targetMods.Count == 0) targetMods = null;
                    }

                    var removeTarget = new CartItemUpdate
                    {
                        ItemId = mergeTarget.CartItem.ItemId,
                        Quantity = 0,
                        ModifierOptions = targetMods,
                        Note = mergeTarget.CartItem.Note
                    };
                    updates.Add(removeTarget);

                    // Add a single merged line:
                    //  - Quantity = target + new
                    //  - Note = edited item's note (override)
                    //  - Price (if variable) = edited item's per-unit price (already per-unit in newItem.Price)
                    var mergedQty = mergeTarget.CartItem.Quantity + Convert.ToInt32(newItem.Quantity);

                    var addMerged = new CartItemUpdate
                    {
                        ItemId = newItem.ItemId,
                        Quantity = mergedQty,
                        ModifierOptions = newItem.ModifierOptions,
                        Note = newItem.Note
                    };

                    if (newItem.Price.HasValue)
                    {
                        // Keep per-unit override consistent for the merged line
                        addMerged.Price = newItem.Price.Value;
                    }

                    updates.Add(addMerged);
                }
                else
                {
                    // No merge target — just add the edited line as a replacement
                    var addEdited = new CartItemUpdate
                    {
                        ItemId = newItem.ItemId,
                        Quantity = Convert.ToInt32(newItem.Quantity),
                        ModifierOptions = newItem.ModifierOptions,
                        Note = newItem.Note
                    };

                    if (newItem.Price.HasValue)
                    {
                        addEdited.Price = newItem.Price.Value;
                    }

                    updates.Add(addEdited);
                }

                var result = await TerminalData.DataApi.CartItemUpdate(
                    new CartItemsUpdatesRequest { Items = updates },
                    true
                );

                if (result.IsSuccess)
                {

                    UpdateCartDetails(result.Data);
                }
                else
                {
                    await ShowDialog("Cart Error", result.Error.Message);
                }
            }
            catch (Exception ex)
            {
                Console.WriteLine($"Error adding item to cart: {ex.Message}");
                await ShowDialog("Cart Error", "Failed to update the cart.");
            }
        }



        // --- Helpers (add them anywhere inside CartComponent) ---

        /// <summary>Normalize and compare notes.</summary>
        private static bool NotesEqual(string? a, string? b)
        {
            string N(string? s) => (s ?? string.Empty).Trim();
            return string.Equals(N(a), N(b), StringComparison.Ordinal);
        }

        /// <summary>
        /// Compare modifiers of a cart line (TransactionItemOptionModel?) to an update payload (CartItemModifierOption?).
        /// We compare by OptionId set, and for text options also by (OptionId, TextValue) pairs.
        /// </summary>
        private static bool ModifiersEqual(IList<TransactionItemOptionModel>? cartOptions,
                                           IList<CartItemModifierOption>? reqOptions)
        {
            // Normalize to sets
            var cartIds = new HashSet<string>(StringComparer.Ordinal);
            var cartText = new Dictionary<string, string>(StringComparer.Ordinal);

            if (cartOptions != null)
            {
                foreach (var o in cartOptions)
                {
                    var id = (o.OptionId ?? string.Empty).Trim();
                    var txt = (o.TextValue ?? string.Empty).Trim();
                    if (id.Length == 0) continue;

                    if (txt.Length > 0) cartText[id] = txt;
                    else cartIds.Add(id);
                }
            }

            var reqIds = new HashSet<string>(StringComparer.Ordinal);
            var reqText = new Dictionary<string, string>(StringComparer.Ordinal);

            if (reqOptions != null)
            {
                foreach (var o in reqOptions)
                {
                    var id = (o.OptionId ?? string.Empty).Trim();
                    var txt = (o.TextValue ?? string.Empty).Trim();
                    if (id.Length == 0) continue;

                    if (txt.Length > 0) reqText[id] = txt;
                    else reqIds.Add(id);
                }
            }

            // Compare plain ids
            if (!cartIds.SetEquals(reqIds)) return false;

            // Compare text entries (same keys and values)
            if (cartText.Count != reqText.Count) return false;
            foreach (var kv in cartText)
            {
                if (!reqText.TryGetValue(kv.Key, out var v)) return false;
                if (!string.Equals(kv.Value, v, StringComparison.Ordinal)) return false;
            }

            return true;
        }

        // Compare existing cart options (TransactionItemOptionModel) with the new request (CartItemModifierOption)
        private static bool SameModifiers(
            IList<StoreInterface.Models.Trans.TransactionItemOptionModel>? existing,
            IList<CartItemModifierOption>? requested)
        {
            // Treat null/empty on both sides as equal
            var e = (existing ?? new List<StoreInterface.Models.Trans.TransactionItemOptionModel>())
                    .Where(o => !string.IsNullOrWhiteSpace(o.OptionId))
                    .Select(o => (OptionId: o.OptionId!.Trim(),
                                  Text: (o.TextValue ?? string.Empty).Trim()))
                    .OrderBy(t => t.OptionId, StringComparer.Ordinal)
                    .ThenBy(t => t.Text, StringComparer.Ordinal)
                    .ToList();

            var r = (requested ?? new List<CartItemModifierOption>())
                    .Where(o => !string.IsNullOrWhiteSpace(o.OptionId))
                    .Select(o => (OptionId: o.OptionId!.Trim(),
                                  Text: (o.TextValue ?? string.Empty).Trim()))
                    .OrderBy(t => t.OptionId, StringComparer.Ordinal)
                    .ThenBy(t => t.Text, StringComparer.Ordinal)
                    .ToList();

            if (e.Count != r.Count) return false;
            for (int i = 0; i < e.Count; i++)
                if (!string.Equals(e[i].OptionId, r[i].OptionId, StringComparison.Ordinal) ||
                    !string.Equals(e[i].Text, r[i].Text, StringComparison.Ordinal))
                    return false;

            return true;
        }

        // Variable-price match (cart may store per-unit or line-total)
        private static bool VariablePriceCompatible(decimal cartStoredPrice, int cartQty, decimal? reqPrice, int reqQty)
        {
            if (!reqPrice.HasValue) return true; // non-variable or no override sent

            decimal Round2(decimal x) => Math.Round(x, 2, MidpointRounding.AwayFromZero);

            var cartUnitCandidates = new[]
            {
        Round2(cartStoredPrice),                                     // per-unit stored
        Round2(cartQty > 0 ? cartStoredPrice / cartQty : 0m)         // line-total stored -> per-unit
    };

            var reqUnit = Round2(reqPrice.Value); // request carries per-unit
            return cartUnitCandidates.Any(c => Math.Abs(c - reqUnit) < 0.005m);
        }

        /// <summary>
        /// Convert TransactionItemOptionModel[] to CartItemModifierOption[] shape for API calls,
        /// preserving OptionId and (when present) TextValue.
        /// </summary>
        private static List<CartItemModifierOption>? MapOptionsFromTransactionModels(IList<TransactionItemOptionModel>? options)
        {
            if (options == null || options.Count == 0) return null;

            var list = options
                .Where(o => !string.IsNullOrWhiteSpace(o.OptionId))
                .Select(o => new CartItemModifierOption
                {
                    OptionId = o.OptionId!.Trim(),
                    TextValue = (o.TextValue ?? string.Empty).Trim()
                })
                .ToList();

            return list.Count == 0 ? null : list;
        }


        private async Task ShowDialog(string title, string message)
        {
            var parameters = new DialogParameters<StoreGeneralDialog>
            {
                { dialog => dialog.DialogTitle, title },
                { dialog => dialog.PositiveBtnTxt, Strings.Ok },
                { dialog => dialog.ContentText, message},
                { dialog => dialog.VariantData, MudBlazor.Variant.Text}
            };
            var confirmationDialog = await DialogService.ShowAsync<StoreGeneralDialog>(null, parameters, StoreGeneralDialog.GetDialogOptions());
            _ = await confirmationDialog.Result;
        }

        private async Task<ItemModel> GetItemData(string id, bool addVarients)
        {
            // Need to get data from api, currently adding static data
            var response = await TerminalData.DataApi.ItemGet(new ItemIdRequest()
            {
                ItemId = id,
            });
            if (response != null && response.IsSuccess && response.Data != null)
            {
                return response.Data;
            }
            else
            {
                return null;
            }
        }

        /// <summary>
        /// Click handler for "Make payment".
        /// Shows a short spinner only during preflight (CartCheckout + refresh message),
        /// then hides the spinner before the dialog appears.
        /// </summary>
        private async Task HandleMakePaymentClick()
        {
            // Force blur (trigger focus out validation)
            await JS.InvokeVoidAsync("blurActiveElement");
            await Task.Delay(50); // let blur event run

            // Now it will check, if there is no error in the cart, then only open the payment plugin
            if (!CartItems.Any(x => x.HasAnyError))
            {
                if (_isOpeningPaymentDialog || _paymentDialogOpen) return;

                _isOpeningPaymentDialog = true;
                _isMakePaymentLoading = true;
                _ = InvokeAsync(StateHasChanged);
                await Task.Yield();

                bool preflightOk = false;
                try
                {
                    preflightOk = await PreflightRefreshAsync(_carryOutMode == CarryOutMode.CarryOut); // CartCheckout + refresh postMessage
                }
                finally
                {
                    _isMakePaymentLoading = false;
                    _ = InvokeAsync(StateHasChanged);
                }
                try
                {
                    if (preflightOk)
                    {
                        await ShowPaymentPluginDialogAsync();
                    }
                    else
                    {
                        await RefreshCart();
                    }
                }
                finally
                {
                    _isOpeningPaymentDialog = false;
                }
            }
        }

        /// <summary>
        /// Calls CartCheckout to get fresh tokens and posts the plugin refresh message.
        /// Also updates the local cache for next time.
        /// Returns true if we had tokens to post; false on error (non-fatal).
        /// </summary>
        private async Task<bool> PreflightRefreshAsync(bool carryOut)
        {
            string latestUser = string.Empty, latestConfig = string.Empty, latestBaseUrl = string.Empty;

            try
            {
                var resp = await TerminalData.DataApi.CartCheckout(new() { CarryOut = carryOut });
                if (resp.IsSuccess && resp.Data != null)
                {
                    latestUser = resp.Data.UserToken ?? string.Empty;
                    latestConfig = resp.Data.PluginConfigToken ?? string.Empty;
                    latestBaseUrl = resp.Data.PluginUrl ?? string.Empty;
                }
                else
                {
                    await ShowDialog(Strings.CartError, resp?.Error?.Message ?? Strings.SomethingWentWrong);
                    return false;
                }
            }
            catch (Exception ex)
            {
                Console.WriteLine($"[Cart->Payment] CartCheckout exception: {ex.Message}");
            }

            if (string.IsNullOrWhiteSpace(latestUser) || string.IsNullOrWhiteSpace(latestConfig))
                return false;

            try
            {
                await JSRuntime.InvokeVoidAsync("paymentOverlay.refreshPaymentProcess", latestUser, latestConfig);
                Console.WriteLine("[Cart->Payment] refreshPaymentProcess posted");
            }
            catch (Exception ex)
            {
                Console.WriteLine($"[Cart->Payment] postMessage failed: {ex.Message}");
            }

            try
            {
                if (SessionStorageService != null)
                {
                    var fullUrl = $"{latestBaseUrl}#user={latestUser}&config={latestConfig}";
                    await SessionStorageService.SetItemAsync("CachedPaymentTokens", new CachedTokenData
                    {
                        UserToken = latestUser,
                        ConfigToken = latestConfig,
                        PluginUrl = fullUrl,
                        BasePluginUrl = latestBaseUrl,
                        CacheTime = DateTime.UtcNow
                    });
                }
            }
            catch { /* non-fatal */ }

            return true;
        }

        /// <summary>
        /// Opens the PaymentPlugin dialog and waits for result.
        /// </summary>
        private async Task<bool> ShowPaymentPluginDialogAsync()
        {
            if (_paymentDialogOpen) return false;
            _paymentDialogOpen = true;

            try
            {
                var parameters = new DialogParameters<PaymentPlugin>
        {
            { d => d.RefreshCallBack, EventCallback.Factory.Create(this, HandleCartRefresh) }
        };

                var options = new DialogOptions
                {
                    BackdropClick = false,
                    NoHeader = true,
                    CloseButton = false,
                    MaxWidth = MaxWidth.Small,
                    CloseOnEscapeKey = false,
                    FullWidth = true,
                    BackgroundClass = "background-blur-class"
                };

                var dlg = await DialogService.ShowAsync<PaymentPlugin>(title: null, parameters, options);
                var result = await dlg.Result;
                return result != null && !result.Canceled;
            }
            finally
            {
                _paymentDialogOpen = false;
            }
        }

        /// <summary>
        /// This will refresh the cart and called from the payment plugin.
        /// </summary>
        public void HandleCartRefresh()
        {
            RefreshCart().ForgetOrThrow();
            WidgetState?.TriggerEvent("CartRefresh");
        }

        /// <summary>
        /// Updates the subtotal and total price of items in the cart.
        /// </summary>
        public async Task UpdatePrice()
        {
            Total = (SubTotal - Discount) + Tax;
            TotalItems = CartItems.Count;
            TotalQuantity = CartItems.Sum(item => item.CartItem.Quantity);
            UpdatePaymentButtonState();
            await InvokeAsync(StateHasChanged);
        }

        public async Task RefreshCart()
        {
            await GetCartList();
        }

        /// <summary>
        /// Loads the cart state for the widget from session storage if available;
        /// otherwise, uses the current server-side cart state. Updates the component state accordingly.
        /// </summary>
        private async Task LoadCartStateAsync()
        {
            var serverCartState = ScreenLayoutData.CartObj;
            try
            {
                if (serverCartState == null)
                    return;

                var cacheKey = $"{DashboardLayoutIdWithDeviceType}-{ScreenLayoutData.Identifier}";
                var cachedCartState = await SessionStorageService!.GetItemAsync<Common.Utility.Models.ScreenLayoutModels.Cart>(cacheKey);

                ScreenLayoutData.CartObj = cachedCartState ?? serverCartState;
            }
            catch (Exception ex)
            {
                Console.WriteLine($"Error loading cart state: {ex.Message}");
                ScreenLayoutData.CartObj = null;
            }
            finally
            {
                await InvokeAsync(StateHasChanged);
            }
        }

        private void UpdatePaymentButtonState()
        {
            IsInValidCart = IsCartEmpty || CartItems.Any(item => item.CartItem.AvailableQuantity.HasValue && item.CartItem.Quantity > item.CartItem.AvailableQuantity) || CartItems.Any(item => item.HasAnyError);
        }

        private string GetCartStyle(CartItemModel item)
        {
            return item.AvailableQuantity == null ? "width:100%;justify-content:space-between;" : (item.AvailableQuantity == 0 ? "width:100%;justify-content:space-between;opacity:0.5" : "width:100%;justify-content:space-between;");
        }

        /// <summary>
        /// This method is call back from discount component and updates the UI
        /// </summary>
        /// <param name="code"></param>
        private async void ApplyCoupon(string code)
        {
            try
            {
                IsDiscountCodeApplied = true;
                await GetCartList();
            }
            catch (Exception ex)
            {
                Console.WriteLine($"Error applying coupon: {ex.Message}");
            }
            finally
            {
                IsCartLoading = false;
                await InvokeAsync(StateHasChanged);
            }
        }

        /// <summary>
        /// This method calls the remove discount code api from cart
        /// </summary>
        /// <param name="code"></param>
        private async void RemoveAppliedCoupon(string code)
        {
            try
            {
                IsCartLoading = true;
                var removeResult = await TerminalData.DataApi.CartDeleteDiscountCode();
                if (removeResult.IsSuccess)
                {
                    IsDiscountCodeApplied = false;
                    DiscountCode = string.Empty;
                    await GetCartList();
                }
            }
            catch (Exception ex)
            {
                Console.WriteLine($"Error applying coupon: {ex.Message}");
            }
            finally
            {
                IsCartLoading = false;
                await InvokeAsync(StateHasChanged);
            }

        }
        /// <summary>
        /// This method is handling the note api calls and updates
        /// </summary>
        /// <param name="note"></param>
        /// <returns></returns>
        private async Task CartNoteClicked(string note)
        {
            try
            {
                if (CartItems.Count > 0)
                {
                    var response = await OpenNotePopup(note);
                    if (response.Item2)
                    {

                        IsCartLoading = true;
                        var cartNoteApiRespont = await TerminalData.DataApi.CartItemUpdate(new CartItemsUpdatesRequest()
                        {
                            Note = response.Item1
                        });
                        if (cartNoteApiRespont.IsSuccess)
                        {
                            CartNote = response.Item1;
                        }
                        else
                        {
                            if (Snackbar != null)
                            {
                                Snackbar.Configuration.PositionClass = Defaults.Classes.Position.BottomCenter;
                                Snackbar.Add(cartNoteApiRespont?.Error?.Message ?? Strings.SomethingWentWrong, Severity.Error);
                            }
                        }
                    }
                }

            }
            catch (Exception ex)
            {
                Console.WriteLine($"Exception occured while adding note to cart :- {ex.Message}");
            }
            finally
            {
                IsCartLoading = false;
                await InvokeAsync(StateHasChanged);
            }
        }

        /// <summary>
        /// This method handles the note popup and returns the entered note
        /// </summary>
        /// <param name="note"></param>
        /// <returns></returns>
        private async Task<(string, bool)> OpenNotePopup(string? note)
        {
            var parameters = new DialogParameters<NoteDialog>
            {
               { dialog => dialog.Note, note }
            };

            var options = new DialogOptions() { BackdropClick = false, NoHeader = true, CloseButton = false, MaxWidth = MaxWidth.Small, CloseOnEscapeKey = false, FullWidth = true, BackgroundClass = "background-blur-class" };

            var confirmationDialog = await DialogService.ShowAsync<NoteDialog>(null, parameters, options);

            var result = await confirmationDialog.Result;

            if (result != null && !result.Canceled)
            {
                var resultNote = result.Data as string;
                return (resultNote ?? string.Empty, true);
            }
            else
            {
                return (string.Empty, false);
            }
        }

        /// <summary>
        /// This method is callback from discount component to show hide loader on cart widget
        /// </summary>
        /// <param name="visible"></param>
        /// <returns></returns>
        private async Task LoaderCallback(bool visible)
        {
            IsCartLoading = visible;
            await InvokeAsync(StateHasChanged);
        }

        /// <summary>
        /// This method is used to update the CartDetails
        /// </summary>
        public async void UpdateCartDetails(CartModel data)
        {

            CartData = data;
            if (CartData != null && CartData.Items.Count > 0)
            {
                var list = new List<CustomCartItemModel>();
                foreach (var item in CartData.Items)
                {
                    /// This logic will check and retain the exisiting item which has any error, so on refresh the previous state remain same
                    var matchedItem = CartItems.FirstOrDefault(x =>
                                        x.CartItem.ItemId == item.ItemId &&
                                        (
                                        // Case 1: Both have no options
                                        ((x.CartItem.Options == null || !x.CartItem.Options.Any()) &&
                                        (item.Options == null || !item.Options.Any()))
                                        ||
                                        // Case 2: Both have options and match
                                        (x.CartItem.Options != null && item.Options != null &&
                                        x.CartItem.Options.Count == item.Options.Count &&
                                        !x.CartItem.Options.Select(o => o.OptionId)
                                        .Except(item.Options.Select(o => o.OptionId))
                                        .Any())));

                    if (matchedItem != null && matchedItem.HasAnyError)
                    {
                        list.Add(new CustomCartItemModel()
                        {
                            CartItem = item,
                            HasAnyError = matchedItem.HasAnyError,
                            ErrorQuantity = matchedItem.ErrorQuantity
                        });
                    }
                    else
                    {
                        list.Add(new CustomCartItemModel()
                        {
                            CartItem = item
                        });
                    }

                }
                IsCartEmpty = false;
                CartNote = CartData.Note;
                CartItems = new List<CustomCartItemModel>();
                await InvokeAsync(StateHasChanged);
                CartItems = list;
                SubTotal = Convert.ToDouble(CartData.SubTotal);
                if (!string.IsNullOrEmpty(CartData.DiscountCode))
                {
                    DiscountCode = CartData.DiscountCode;
                    IsDiscountCodeApplied = true;
                    DiscountSummary = CartData.DiscountSummary;
                    Discount = Convert.ToDouble(CartData.DiscountAmount);
                }
                await UpdatePrice();
                //   _ = RefreshPaymentTokensForCartAsync(force: true);
            }
            else
            {
                CartItems.Clear();
                IsCartEmpty = true;
                await UpdatePrice();
                UpdatePaymentButtonState();

                await InvokeAsync(StateHasChanged);

            }
            HomePageActionCallback?.TriggerCartValuesUpdate(data);
            await InvokeAsync(StateHasChanged);
        }

        private static string BuildCombinedTokens(CartItemModel cartItem)
        {
            var parts = new List<string>();

            // 1) Variant attributes (e.g., "Red | Medium")
            if (cartItem.Attributes is { Count: > 0 })
            {
                // Only values, keep order from dictionary enumeration
                var attr = string.Join(" | ",
                            cartItem.Attributes.Values.Where(v => !string.IsNullOrWhiteSpace(v)));
                if (!string.IsNullOrWhiteSpace(attr))
                    parts.Add(attr);
            }

            // 2) Modifiers (grouped, order-preserving; labels for text: "Name: Value")
            var modTokens = BuildModifierTokens(cartItem.Options);
            if (modTokens.Count > 0)
                parts.Add(string.Join(" | ", modTokens));

            // Attributes | Group1 tokens | Group2 tokens ...
            return string.Join(" | ", parts.Where(s => !string.IsNullOrWhiteSpace(s)));
        }

        // Reuse/keep from earlier answer (order-preserving; adds labels for text)
        private static List<string> BuildModifierTokens(IList<TransactionItemOptionModel>? options)
        {
            var results = new List<string>();
            if (options == null || options.Count == 0) return results;

            var groupsByKey = new Dictionary<string, List<TransactionItemOptionModel>>();
            var order = new List<string>();

            foreach (var o in options)
            {
                if (string.IsNullOrWhiteSpace(o.OptionName) && string.IsNullOrWhiteSpace(o.TextValue))
                    continue;

                var key = !string.IsNullOrWhiteSpace(o.ModifierGroupId)
                          ? $"id:{o.ModifierGroupId}"
                          : $"name:{o.ModifierGroupName ?? string.Empty}";

                if (!groupsByKey.TryGetValue(key, out var list))
                {
                    list = new List<TransactionItemOptionModel>();
                    groupsByKey[key] = list;
                    order.Add(key);
                }
                list.Add(o);
            }

            foreach (var key in order)
            {
                var list = groupsByKey[key];
                var parts = new List<string>();

                foreach (var o in list)
                {
                    if (!string.IsNullOrWhiteSpace(o.TextValue))
                    {
                        var label = string.IsNullOrWhiteSpace(o.OptionName) ? null : o.OptionName.Trim();
                        var val = o.TextValue!.Trim();
                        parts.Add(label is null ? val : $"{label}: {val}");
                    }
                    else if (!string.IsNullOrWhiteSpace(o.OptionName))
                    {
                        parts.Add(o.OptionName);
                    }
                }

                var token = string.Join(", ", parts.Distinct());
                if (!string.IsNullOrWhiteSpace(token))
                    results.Add(token);
            }

            return results;
        }

        public async Task AddorUpdateItem(CartItemsUpdatesRequest req)
        {
            try
            {
                IsCartLoading = true;
                IsCartEmpty = true;

                var updateResult = await TerminalData.DataApi.CartItemUpdate(req, true);

                if (updateResult.IsSuccess)
                {
                    UpdateCartDetails(updateResult.Data);
                }
                else
                {
                    await ShowDialog(Strings.CartError, Strings.ItemNotAvailable);
                }
            }
            catch (Exception ex)
            {
                Console.WriteLine($"Exception while adding item to cart: {ex}");
            }
            finally
            {
                IsCartLoading = false;
            }
        }


        /// <summary>
        /// This method is handling the note api calls and updates for Item
        /// </summary>
        /// <param name="note"></param>
        /// <returns></returns>
        private async Task ItemNoteClicked(CartItemModel cartItem)
        {
            try
            {
                var response = await OpenNotePopup(cartItem.Note);
                if (response.Item2)
                {
                    IsCartLoading = true;
                    var updates = new List<CartItemUpdate>();


                    updates.Add(new CartItemUpdate
                    {
                        ItemId = cartItem.ItemId,
                        Note = cartItem.Note,
                        Quantity = 0
                    });

                    updates.Add(new CartItemUpdate()
                    {
                        ItemId = cartItem.ItemId,
                        Note = response.Item1,
                        Quantity = cartItem.Quantity,
                    });

                    var cartUpdateResponse = await TerminalData.DataApi.CartItemUpdate(new CartItemsUpdatesRequest() { Items = updates }, true);
                    if (cartUpdateResponse.IsSuccess)
                    {
                        UpdateCartDetails(cartUpdateResponse.Data);
                        //CartNote = response.Item1;
                    }
                    else
                    {
                        if (Snackbar != null)
                        {
                            Snackbar.Configuration.PositionClass = Defaults.Classes.Position.BottomCenter;
                            Snackbar.Add(cartUpdateResponse?.Error?.Message ?? Strings.SomethingWentWrong, Severity.Error);
                        }
                    }

                }

            }
            catch (Exception ex)
            {
                Console.WriteLine($"Exception occured while adding note to item :- {ex.Message}");
            }
            finally
            {
                IsCartLoading = false;
                await InvokeAsync(StateHasChanged);
            }


        }

        private void OnEatIn()
        {
            _carryOutMode = CarryOutMode.EatIn;
            _ = HandleMakePaymentClick();
        }

        private void OnCarryOut()
        {
            _carryOutMode = CarryOutMode.CarryOut;
            _ = HandleMakePaymentClick();
        }
    }
}
