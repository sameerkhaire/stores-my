using Common.Utility.Models.Inventory.Item;
using EmbeddedApiInterface.Service;
using Nextended.Core.Extensions;
using StoreApi;
using StoreInterface.Models.Item;
using StoresUI.Shared.Resources;

namespace StoreUI.Pages.Pages.Settings.ManageQuantityAndPrice
{
    public class QuantityAndPriceApi
    {
        /// <summary>
        /// List of all available categories.
        /// </summary>
        /// <remarks>
        /// <para>What is this param:</para>
        /// - A collection of <see cref="CategoryModel"/> instances that represent categories available in the store/merchant.
        /// <para>Use of this param:</para>
        /// - Holds category data returned from the API to be displayed in the UI and used for lookups or filters.
        /// <para>Where it is being used:</para>
        /// - Populated by <see cref="GetCategoryList"/>.
        /// - Read by <see cref="GetCategoryName(string?)"/> for resolving category names.
        /// - Bound to UI selection controls and used wherever category information is required (filters, labels).
        /// </remarks>
        public List<CategoryModel> CategoryList = [];

        /// <summary>
        /// Categories selected by the user in the UI.
        /// </summary>
        /// <remarks>
        /// <para>What is this param:</para>
        /// - A collection of <see cref="CategoryModel"/> representing the categories currently selected by the user (for filtering or bulk operations).
        /// <para>Use of this param:</para>
        /// - Stores user selection state for category filters and for scoping item queries or actions to specific categories.
        /// <para>Where it is being used:</para>
        /// - Bound to selection controls in the Razor UI.
        /// - Consulted when applying filters for item searches or when performing category-scoped operations.
        /// </remarks>
        public List<CategoryModel> SelectedCategories = [];

        /// <summary>
        /// Items selected from the items table in the UI.
        /// </summary>
        /// <remarks>
        /// <para>What is this param:</para>
        /// - A collection of <see cref="ItemInfo"/> representing table rows the user has selected (supports multi-select).
        /// <para>Use of this param:</para>
        /// - Used to perform bulk operations (for example bulk price/quantity updates, exports, or other actions) on the selected items.
        /// <para>Where it is being used:</para>
        /// - Maintained by table selection event handlers in the Razor UI.
        /// - Passed to bulk-operation logic or command handlers that perform updates on the selected items.
        /// </remarks>
        public List<ItemInfo> SelectedItemsFromTable = [];

        /// <summary>
        /// Item variant (attribute) rows selected from the UI table.
        /// </summary>
        /// <remarks>
        /// <para>What is this param:</para>
        /// - A collection of <see cref="ItemAttributeModel"/> representing selected item variants (attributes) in the UI.
        /// <para>Use of this param:</para>
        /// - Tracks which specific variants the user has selected for variant-level actions such as adjusting quantities or prices.
        /// <para>Where it is being used:</para>
        /// - Bound to variant-selection controls in the Razor UI.
        /// - Used by variant update flows and handlers that construct requests for variant-specific updates (quantity/price).
        /// </remarks>
        public List<ItemAttributeModel> SelectedVariantsFromTable = [];

        public int ItemAttributeCountPerPage = 0;

        /// <summary>
        /// This param contains the basic searchedItem listing and used in UI to render the data in the field.
        /// 
        /// Data will come from the API. This param is especially for non mobile size layout.
        /// </summary>
        public List<ItemInfo> ItemListing = [];

        public List<ItemInfo> OldItemListing = [];

        /// <summary>
        /// This method obtains the list of categories from the API.
        /// </summary>
        /// 
        /// <returns>
        /// A task representing the asynchronous operation.
        /// </returns>
        public async Task GetCategoryList()
        {
            var request = new CategorySearchRequest()
            {
                Limit = int.MaxValue,
                Order = 1,
                Offset = 0,
                IncludeInactive = false,
            };
            var response = await TerminalData.DataApi.CategorySearch();
            CategoryList = response?.Data ?? new();
        }

        /// <summary>
        /// <para><b>What is use of this method:</b></para>
        /// <para>Resolves the display name for a category identifier. If the provided id is null or no matching category is found, returns a fallback dash string.</para>
        /// <para><b>From where it is being called:</b></para>
        /// <para>Called by Razor UI components and any code paths that need to display or label a category name (for example list rendering, detail views, or filter labels).</para>
        /// <param name="id">The category identifier to resolve.</param>
        /// <returns>
        /// <para>Returns the category name as a string when a matching category is found; otherwise returns the UI dash placeholder string.</para>
        /// </returns>
        /// </summary>
        public string GetCategoryName(string? id)
        {
            return id != null ? CategoryList.FirstOrDefault(x => x.CategoryId == id)?.Name ?? Strings.Dash : Strings.Dash;
        }

        /// <summary>
        /// <para><b>What is use of this method:</b></para>
        /// <para>Creates an ItemSearchRequest configured for pagination and text search. Converts a 1-based page number to an offset and sets request properties for server-side querying.</para>
        /// <para><b>From where it is being called:</b></para>
        /// <para>Called by UI pagination/search handlers and any service or view-model code that needs to request a paged list of items from the API.</para>
        /// <param name="page">The 1-based page number requested by the UI. The method converts this to an offset internally.</param>
        /// <param name="rowsPerPage">The number of rows per page to request (page size).</param>
        /// <param name="searchText">The text to search by (can be empty or null for no text filtering).</param>
        /// <returns>
        /// <para>Returns an ItemSearchRequest instance populated with Offset, Limit, and other common request settings for item list retrieval.</para>
        /// </returns>
        /// </summary>
        public ItemSearchRequest GetRequestForItemListSearch(int page, int rowsPerPage, string searchText)
        {
            page = Math.Max(0, (page - 1) * rowsPerPage);
            return new ItemSearchRequest()
            {
                Offset = page,
                ReturnCount = true,
                Limit = rowsPerPage,
                Order = 1,
                IncludeInactive = false,
                SearchBy = searchText
            };
        }

        /// <summary>
        /// <para><b>What is use of this method:</b></para>
        /// <para>Builds an ItemQuantityUpdateRequest for updating an item's quantity. If an explicit adjustment value is not provided, computes the adjustment as (newQuantity - oldQuantity).</para>
        /// <para><b>From where it is being called:</b></para>
        /// <para>Called by single-item quantity update flows and by variant-level update helpers such as GetRequestForVariantsQuantityUpdate.</para>
        /// <param name="oldQuantity">The existing quantity value (nullable) used to calculate adjustment when <paramref name="adjustment"/> is not supplied.</param>
        /// <param name="newQuantity">The new quantity value (nullable) to set or use for adjustment calculation.</param>
        /// <param name="reason">Text note explaining why the quantity was changed (stored in the request's Note).</param>
        /// <param name="itemId">The target item or variant identifier for which to apply the quantity update.</param>
        /// <param name="adjustment">Optional explicit adjustment value. When null, the method computes adjustment as newQuantity - oldQuantity.</param>
        /// <returns>
        /// <para>Returns an ItemQuantityUpdateRequest populated with Note, Adjustment, and ItemId ready to be sent to the API.</para>
        /// </returns>
        /// </summary>
        public ItemQuantityUpdateRequest GetRequestForQuantityUpdate(int? oldQuantity, int? newQuantity, string reason, string itemId, int? adjustment = null)
        {
            int adjustmentValue = default;
            if (adjustment == null)
            {
                adjustmentValue = GetAdjustmentValueForQuantity(oldQuantity ?? 0, newQuantity ?? 0);
            }

            return new ItemQuantityUpdateRequest() 
            { 
                Note = reason,
                Adjustment = adjustment != null ? (adjustment ?? default) : adjustmentValue,
                ItemId = itemId,
            };
        }

        /// <summary>
        /// <para><b>What is use of this method.</b></para>
        /// Creates an ItemCreateUpdateRequest for updating an item's price. The method converts the provided ItemModel
        /// into a request model, sets the base price from the provided ItemInfo, and synchronizes any attribute-level prices
        /// by matching attribute ItemIds.
        /// <para><b>From where it is being called.</b></para>
        /// Called by UI handlers or business logic that prepare item price updates prior to calling the item update API.
        /// <para><b>What are the parameters that are accepted (skip it if there are no params passed to method.)</b></para>
        /// - itemModel: The source ItemModel representing the current item data to be converted into a request.
        /// - itemInfo: The ItemInfo containing the updated Price and any attribute-level Price changes.
        /// </summary>
        /// <param name="itemModel"></param>
        /// <param name="itemInfo"></param>
        /// <returns>Returns an ItemCreateUpdateRequest populated with updated Price and ItemAttributes' Price values ready to be sent to the API.</returns>
        public ItemCreateUpdateRequest GetRequestForItemPriceUpdate(ItemModel itemModel, ItemInfo itemInfo)
        {
            var request = itemModel.ConvertItemModelToItemRequestModel();
            request.Price = itemInfo.Price;
            request.PriceChangeNote = itemInfo.Reason;

            if (!request.ItemAttributes.IsNullOrEmpty() && !itemInfo.ItemAttributes.IsNullOrEmpty())
            {
                request.ItemAttributes?
                       .Join(itemInfo.ItemAttributes ?? Enumerable.Empty<ItemAttributeModel>(),
                             reqAttr => reqAttr.ItemId,
                             srcAttr => srcAttr.ItemId,
                             (reqAttr, srcAttr) => new { Req = reqAttr, SrcPrice = srcAttr.Price })
                       .ToList()
                       .ForEach(pair => pair.Req.Price = pair.SrcPrice);
            }

            return request;
        }

        /// <summary>
        /// <para><b>What is use of this method.</b></para>
        /// Retrieves an item from the API by its identifier. It wraps the API call and returns either the fetched ItemModel
        /// on success or an error message when the call fails.
        /// <para><b>From where it is being called.</b></para>
        /// Called by UI components or service logic that need to obtain full item details prior to edits or display.
        /// <para><b>What are the parameters that are accepted (skip it if there are no params passed to method.)</b></para>
        /// - itemId: The identifier of the item to fetch from the API.
        /// </summary>
        /// <param name="itemId"></param>
        /// <returns>Returns a Task containing a Tuple where Item1 is the ItemModel (empty on error) and Item2 is an error message (empty string on success).</returns>
        public async Task<Tuple<ItemModel, string>> ApiCallForItemGet(string itemId)
        {
            var request = new ItemIdRequest() { ItemId = itemId };
            var response = await TerminalData.DataApi.ItemGet(request);
            if (response != null && response.Data != null && response.IsSuccess)
            {
                return Tuple.Create(response.Data ?? new(), string.Empty);
            }
            else
            {
                return Tuple.Create<ItemModel, string>(new ItemModel(), response?.Error?.Message ?? Strings.SomethingWentWrong);
            }
        }

        /// <summary>
        /// <para><b>What is use of this method.</b></para>
        /// Sends an item price update request to the API and returns either null for success or an error message when the update fails.
        /// <para><b>From where it is being called.</b></para>
        /// Called by UI handlers or service logic that perform item price update operations and need to present success or error feedback.
        /// <para><b>What are the parameters that are accepted (skip it if there are no params passed to method.)</b></para>
        /// - request: The ItemCreateUpdateRequest containing updated item and attribute prices to be sent to the API.
        /// </summary>
        /// <param name="request"></param>
        /// <returns>Returns a Task containing a nullable string which is null on success or contains an error message on failure.</returns>
        public async Task<string?> ApiCallForItemPriceUpdate(ItemCreateUpdateRequest request)
        {
            var response = await TerminalData.DataApi.ItemUpdate(request);
            if (response != null && response.Data != null && response.IsSuccess)
            {
                return null;
            }
            else
            {
                return response?.Error?.Errors?.FirstOrDefault()?.Message ?? Strings.SomethingWentWrong;
            }
        }

        /// <summary>
        /// <para><b>What is use of this method.</b></para>
        /// Sends an item quantity update request to the API and returns either null for success or an error message when the update fails.
        /// <para><b>From where it is being called.</b></para>
        /// Called by UI handlers and service logic performing quantity update operations to submit inventory adjustments to the backend.
        /// <para><b>What are the parameters that are accepted</b></para>
        /// request: The ItemQuantityUpdateRequest containing the inventory adjustment to send to the API.
        /// </summary>
        /// <param name="request"></param>
        /// <returns>Returns a Task containing a nullable string which is null on success or contains an error message on failure.</returns>
        public async Task<string?> ApiCallForQuantityUpdate(ItemQuantityUpdateRequest request)
        {
            var response = await TerminalData.DataApi.ItemQuantityUpdate(request);
            if (response != null && response.Data != null && response.IsSuccess)
            {
                return null;
            }
            else
            {
                return response?.Error?.Errors?.FirstOrDefault()?.Message ?? Strings.SomethingWentWrong;
            }
        }

        /// <summary>
        /// <para><b>What is use of this method.</b></para>
        /// Retrieves a paged list of items from the API and converts the response into local ItemInfo models used by the UI.
        /// <para><b>From where it is being called.</b></para>
        /// Called by UI list loaders, pagination handlers and any service logic that needs item listings for the Manage Quantity and Price view.
        /// <para><b>What are the parameters that are accepted</b></para>
        /// request: The ItemSearchRequest containing pagination, search text and other query settings.
        /// </summary>
        /// <param name="request"></param>
        /// <returns>Returns a Task containing a Tuple where Item1 is the total pages count and Item2 is an error message (empty string on success).</returns>
        public async Task<Tuple<int, string>> GetItemList(ItemSearchRequest request)
        {
            var totalPages = 0;
            ResponseWrapper<List<ItemModel>> response = await TerminalData.DataApi.ItemSearchDetail(request);
            if (response != null && response.Data != null && response.IsSuccess)
            {
                totalPages = Math.Max(1, (int)Math.Ceiling((double)(response.TotalCount ?? 0) / 10));
                ItemListing = ItemInfoExtension.CovertToItemInfoList( response.Data ?? []);
                OldItemListing = ItemListing.Clone();
                ItemAttributeCountPerPage = 0;
                ItemListing.ForEach(item => 
                { 
                    if (!item.ItemAttributes.IsNullOrEmpty())
                    {
                        ItemAttributeCountPerPage = ItemAttributeCountPerPage + (item.ItemAttributes?.Count ?? 0);
                    }
                });
            }
            else
            {
                return Tuple.Create(0, response?.Error?.Errors?.FirstOrDefault()?.Message ?? Strings.SomethingWentWrong);
            }
            return Tuple.Create(totalPages, string.Empty);
        }

        /// <summary>
        /// <para><b>What is use of this method.</b></para>
        /// Calculates the adjustment value required to change quantity from an existing value to a new value.
        /// </summary>
        /// <param name="existingQuantity"></param>
        /// <param name="quantity"></param>
        /// <returns>Returns the integer adjustment value calculated as (quantity - existingQuantity).</returns>
        public int GetAdjustmentValueForQuantity(int existingQuantity, int quantity)
        {
            int adjustmentValue = quantity - existingQuantity;
            return adjustmentValue;
        }

        /// <summary>
        /// <para><b>What is use of this method</b></para>
        /// Compares the provided ItemInfo against the stored OldItemListing to detect if there are changes in quantity or price.
        /// <para><b>From where it is being called</b></para>
        /// Called by UI change-detection flows and update handlers to determine whether quantity or price has been modified for a given item.
        /// <para><b>What are the parameters that are accepted</b></para>
        /// itemInfo: The ItemInfo to compare against the old listing.
        /// <para><b>What is the return type of the method</b></para>
        /// Returns a Tuple&lt;bool,bool&gt; where Item1 indicates a change in quantity and Item2 indicates a change in price.
        /// </summary>
        /// <param name="itemInfo"></param>
        public Tuple<bool, bool> GetItemChangesInQuantityOrPrice(ItemInfo itemInfo)
        {
            var oldQuantity = OldItemListing.FirstOrDefault(item => item.ItemId == itemInfo.ItemId)?.Quantity;
            var oldPrice = OldItemListing.FirstOrDefault(item => item.ItemId == itemInfo.ItemId)?.Price;

            var newQuantity = ItemListing.FirstOrDefault(item => item.ItemId == itemInfo.ItemId)?.Quantity;
            var newPrice = ItemListing.FirstOrDefault(item => item.ItemId == itemInfo.ItemId)?.Price;

            var changeInQuantity = oldQuantity != newQuantity;
            var changeInPrice = oldPrice != newPrice;

            return Tuple.Create(changeInQuantity, changeInPrice);
        }

        /// <summary>
        /// <para><b>What is use of this method.</b></para>
        /// Determines whether any price changes exist for the provided item's variants or the item's base price compared to the stored old listing.
        /// <para><b>From where it is being called.</b></para>
        /// Called by UI change-detection flows and update handlers to decide whether price update operations are required for the given item.
        /// <para><b>What are the parameters that are accepted</b></para>
        /// itemInfo: The current `ItemInfo` containing base price and variant prices to compare.
        /// </summary>
        /// <param name="itemInfo">The `ItemInfo` instance to check for price updates against the old listing.</param>
        /// <returns>Returns a boolean indicating if any variant price or the base item price has been updated.</returns>
        public bool IsPriceUpdatedForItemVariants(ItemInfo itemInfo)
        {
            var isPriceUpdated = false;
            var oldItemInfo = OldItemListing.FirstOrDefault(item => item.ItemId == itemInfo.ItemId);
            if (oldItemInfo != null)
            {
                if (oldItemInfo.ItemAttributes != null && itemInfo.ItemAttributes != null)
                {
                    oldItemInfo.ItemAttributes.ForEach(oldAttributes =>
                    {
                        var itemAttribute = itemInfo.ItemAttributes.FirstOrDefault(newAttribute => newAttribute.ItemId == oldAttributes.ItemId);
                        if (itemAttribute != null)
                        {
                            if (oldAttributes.Price != itemAttribute.Price)
                            {
                                isPriceUpdated = true;
                                return;
                            }
                        }
                    });
                }
                isPriceUpdated = isPriceUpdated || itemInfo.Price != oldItemInfo.Price;
            }
            return isPriceUpdated;
        }

        /// <summary>
        /// <para><b>What is use of this method.</b></para>
        /// Replaces the corresponding entry in `OldItemListing` with a clone of the current `ItemListing` item identified by `itemId`.
        /// <para><b>From where it is being called.</b></para>
        /// Called after successful updates to synchronize the old snapshot with the newly saved item data so future change detection sees the updated baseline.
        /// <para><b>What are the parameters that are accepted</b></para>
        /// itemId: The identifier of the item to update in the old listing.
        /// </summary>
        /// <param name="itemId">The item identifier whose entry in `OldItemListing` should be replaced with the current value from `ItemListing`.</param>
        public void UpdateOldListModelWithNew(string itemId)
        {
            var itemInfo = ItemListing.FirstOrDefault(item => item.ItemId == itemId);
            if(itemInfo != null)
            {
                int index = OldItemListing.IndexOf(OldItemListing.FirstOrDefault(item => item.ItemId == itemId) ?? new ItemInfo());
                if (index != -1)
                {
                    OldItemListing.RemoveAt(index);
                    OldItemListing.Insert(index, itemInfo.Clone());
                }
            }
        }

        /// <summary>
        /// <para><b>What is use of this method.</b></para>
        /// Reverts the current `ItemListing` entry for the specified `itemId` back to the snapshot stored in `OldItemListing`.
        /// <para><b>From where it is being called.</b></para>
        /// Called by UI cancel/revert flows to discard unsaved changes and restore the previous item values in the editable list.
        /// <para><b>What are the parameters that are accepted</b></para>
        /// itemId: The identifier of the item to restore in the current listing.
        /// </summary>
        /// <param name="itemId">The item identifier whose current listing entry should be replaced with the old snapshot.</param>
        public void UpdateNewListModelWithOld(string itemId)
        {
            var oldItemInfo = OldItemListing.FirstOrDefault(item => item.ItemId == itemId);
            if (oldItemInfo != null)
            {
                int index = ItemListing.FindIndex(item => item.ItemId == itemId);
                if (index != -1)
                {
                    ItemListing[index] = oldItemInfo.Clone();
                }
            }
        }

        /// <summary>
        /// <para><b>What is use of this method.</b></para>
        /// Creates a list of `ItemQuantityUpdateRequest` instances for each variant whose quantity changed between the old snapshot and the provided `itemInfo`.
        /// <para><b>From where it is being called.</b></para>
        /// Called by variant-level update flows that need to submit multiple quantity adjustments for an item with attributes.
        /// <para><b>What are the parameters that are accepted</b></para>
        /// itemInfo: The current `ItemInfo` which may contain updated variant quantities and a reason to include in each request.
        /// </summary>
        /// <param name="itemInfo">The `ItemInfo` whose variant quantities will be compared against `OldItemListing` to produce update requests.</param>
        /// <returns>Returns a list of `ItemQuantityUpdateRequest` for the variants that require quantity adjustments.</returns>
        public List<ItemQuantityUpdateRequest> GetRequestForVariantsQuantityUpdate(ItemInfo itemInfo)
        {
            var quantityUpdateRequestList = new List<ItemQuantityUpdateRequest>();
            var oldItemInfo = OldItemListing.FirstOrDefault(item => item.ItemId == itemInfo.ItemId);
            if(oldItemInfo != null)
            {
                if (oldItemInfo.ItemAttributes != null && itemInfo.ItemAttributes != null)
                {
                    oldItemInfo.ItemAttributes.ForEach(oldAttributes =>
                    {
                        var itemAttribute = itemInfo.ItemAttributes.FirstOrDefault(newAttribute => newAttribute.ItemId == oldAttributes.ItemId);
                        if (itemAttribute != null)
                        {
                            if (oldAttributes.Quantity != itemAttribute.Quantity)
                            {
                                quantityUpdateRequestList.Add(GetRequestForQuantityUpdate(oldAttributes.Quantity, itemAttribute.Quantity, itemInfo.Reason, itemAttribute.ItemId));
                            }
                        }
                    });
                }
            }
            return quantityUpdateRequestList;
        }

        #region Data to UI conversion methods

        /// <summary>
        /// <para><b>What is use of this method.</b></para>
        /// Computes the displayed total quantity for an item. If the item has attributes and inventory is tracked, returns the sum of attribute quantities; otherwise returns the item's quantity when inventory is tracked; returns null when inventory is not tracked or item is null.
        /// <para><b>From where it is being called.</b></para>
        /// Called by UI rendering logic and helpers that need a single numeric quantity value to display or evaluate stock state.
        /// <para><b>What are the parameters that are accepted</b></para>
        /// itemInfo: The `ItemInfo` to extract quantity information from.
        /// </summary>
        /// <param name="itemInfo">The `ItemInfo` whose quantity (or summed attribute quantities) will be returned, or null to indicate no quantity.</param>
        /// <returns>Returns a nullable int representing the computed quantity, or null if inventory is not tracked or itemInfo is null.</returns>
        public int? GetQuantityData(ItemInfo? itemInfo)
        {
            if (itemInfo == null)
            {
                return null;
            }

            if (!itemInfo.ItemAttributes.IsNullOrEmpty() && itemInfo.TrackInventory)
            {
                var totalQuantity = 0;
                itemInfo.ItemAttributes?.ForEach(item => 
                {
                    totalQuantity += item.Quantity ?? 0;
                });
                return totalQuantity;
            }
            else if (itemInfo.TrackInventory)
            {
                return itemInfo?.Quantity;
            }

            return null;
        }

        /// <summary>
        /// <para><b>What is use of this method.</b></para>
        /// Formats the quantity for UI display: returns a dash placeholder when quantity is null, otherwise returns the numeric quantity as a string.
        /// <para><b>From where it is being called.</b></para>
        /// Used by Razor UI components when rendering quantity columns or labels.
        /// <para><b>What are the parameters that are accepted</b></para>
        /// itemInfo: The `ItemInfo` whose displayable quantity string is required.
        /// </summary>
        /// <param name="itemInfo">The `ItemInfo` to format the quantity for view.</param>
        /// <returns>Returns a string containing the formatted quantity or the dash placeholder when no quantity exists.</returns>
        public string GetQuantityDataForView(ItemInfo? itemInfo)
        {
            var data = GetQuantityData(itemInfo);
            if (data == null)
            {
                return Strings.Dash;
            }
            return data?.ToString() ?? Strings.Dash;
        }

        /// <summary>
        /// <para><b>What is use of this method.</b></para>
        /// Returns the numeric quantity for a single variant when inventory tracking is enabled; returns 0 when tracking is disabled.
        /// <para><b>From where it is being called.</b></para>
        /// Called by variant-level UI renderers and logic that require the raw integer quantity value.
        /// <para><b>What are the parameters that are accepted</b></para>
        /// itemAttributeModel: The `ItemAttributeModel` representing the variant.
        /// trackInventory: Boolean indicating whether inventory tracking is enabled for the parent item.
        /// </summary>
        /// <param name="itemAttributeModel">The variant model to read the quantity from (may be null).</param>
        /// <param name="trackInventory">Whether inventory tracking is enabled for the item.</param>
        /// <returns>Returns an integer quantity for the variant when tracking is enabled; otherwise 0.</returns>
        public int GetVariantQuantityData(ItemAttributeModel? itemAttributeModel, bool trackInventory)
        {
            if (trackInventory)
            {
                return itemAttributeModel?.Quantity ?? 0;
            }
            return 0;
        }

        /// <summary>
        /// <para><b>What is use of this method.</b></para>
        /// Formats a variant's quantity for display: returns numeric string when tracking is enabled, otherwise returns a dash placeholder.
        /// <para><b>From where it is being called.</b></para>
        /// Used in variant rows within the Razor UI to show readable quantity values.
        /// <para><b>What are the parameters that are accepted</b></para>
        /// itemAttributeModel: The `ItemAttributeModel` for the variant.
        /// trackInventory: Whether the parent item tracks inventory.
        /// </summary>
        /// <param name="itemAttributeModel">The variant model whose quantity should be formatted.</param>
        /// <param name="trackInventory">Indicates if inventory is tracked and numeric quantity should be shown.</param>
        /// <returns>Returns a string containing the variant quantity when tracked, otherwise the dash placeholder.</returns>
        public string GetVariantQuantityDataForView(ItemAttributeModel? itemAttributeModel, bool trackInventory)
        {
            if (trackInventory)
            {
                return (itemAttributeModel?.Quantity ?? 0).ToString();
            }
            return Strings.Dash;
        }

        /// <summary>
        /// <para><b>What is use of this method.</b></para>
        /// Formats a price value for display. When `isEditActive` is true, returns a plain fixed-decimal string; otherwise returns a culture-aware currency string. Returns a dash if the price is null.
        /// <para><b>From where it is being called.</b></para>
        /// Used by UI components to render item or variant price fields in either display or edit modes.
        /// <para><b>What are the parameters that are accepted</b></para>
        /// price: The nullable decimal price value to format.
        /// isEditActive: Whether the price is being edited (affects formatting).
        /// </summary>
        /// <param name="price">The nullable price to format for display or edit.</param>
        /// <param name="isEditActive">If true, returns a non-currency fixed decimal string suitable for editing; otherwise returns a currency formatted string.</param>
        /// <returns>Returns a formatted price string or the dash placeholder when price is null.</returns>
        public string? GetPriceData(decimal? price, bool isEditActive)
        {
            if (price.IsNull())
            {
                return Strings.Dash;
            }

            var formattedPrice = price?.ToString("F2");
            return isEditActive ? formattedPrice : (price?.ToString("C") ?? Strings.Dash);
        }

        /// <summary>
        /// <para><b>What is use of this method.</b></para>
        /// Computes and formats the total price value for an item. For non-attribute items returns price * quantity; for attribute items returns the sum of (attribute price * attribute quantity). Returns a dash when inventory is not tracked or item is null.
        /// <para><b>From where it is being called.</b></para>
        /// Used by UI list and detail views to display the total monetary value of available stock for an item.
        /// <para><b>What are the parameters that are accepted</b></para>
        /// itemInfo: The `ItemInfo` whose total value should be computed and formatted.
        /// </summary>
        /// <param name="itemInfo">The item to compute total stock value for.</param>
        /// <returns>Returns a currency-formatted string representing the total stock value or the dash placeholder when no value is applicable.</returns>
        public string GetTotalPriceValueForItem(ItemInfo? itemInfo)
        {
            var culture = System.Globalization.CultureInfo.GetCultureInfo("en-US");
            if (itemInfo.ItemAttributes.IsNullOrEmpty())
            {
                return !itemInfo.TrackInventory ? Strings.Dash : (itemInfo.Price * itemInfo.Quantity)?.ToString("C", culture) ?? Strings.Dash;
            }
            else
            {
                if (itemInfo.TrackInventory)
                {
                    var totalPrice = 0m;
                    foreach (var attribute in itemInfo.ItemAttributes ?? [])
                    {
                        totalPrice += ((attribute.Price ?? itemInfo.Price) * (attribute.Quantity ?? 0));
                    }
                    return totalPrice.ToString("C", culture);
                }
                else
                {
                    return Strings.Dash;
                }
            }
        }

        /// <summary>
        /// <para><b>What is use of this method.</b></para>
        /// Computes and formats the total price value for a single variant using either the variant price or the provided item base price when variant price is null.
        /// <para><b>From where it is being called.</b></para>
        /// Used in variant rows or detail views where the monetary value of a single variant's stock should be shown.
        /// <para><b>What are the parameters that are accepted</b></para>
        /// itemAttributeModel: The variant model containing price and quantity.
        /// itemBasePrice: The base item price to use when the variant price is null.
        /// </summary>
        /// <param name="itemAttributeModel">The variant model used to calculate the total for the variant.</param>
        /// <param name="itemBasePrice">The base item price used as a fallback when the variant price is null.</param>
        /// <returns>Returns a currency-formatted string representing the variant's total value or the dash placeholder when quantity is null.</returns>
        public string GetVariantTotalPriceValueForItem(ItemAttributeModel itemAttributeModel, decimal itemBasePrice)
        {
            var culture = System.Globalization.CultureInfo.GetCultureInfo("en-US");
            if (itemAttributeModel.Quantity != null)
            {
                return ((itemAttributeModel.Price ?? itemBasePrice) * (itemAttributeModel.Quantity ?? 0)).ToString("C", culture);
            }
            else 
            {
                return Strings.Dash;
            }
        }

        /// <summary>
        /// <para><b>What is use of this method.</b></para>
        /// Returns the textual stock status for an item based on whether it is considered in-stock.
        /// <para><b>From where it is being called.</b></para>
        /// Used by UI components to display a human-readable item status label.
        /// <para><b>What are the parameters that are accepted</b></para>
        /// itemInfo: The `ItemInfo` used to determine stock state.
        /// </summary>
        /// <param name="itemInfo">The item whose stock status should be evaluated.</param>
        /// <returns>Returns a status string such as `Strings.InStock` or `Strings.OutOfStock`.</returns>
        public string GetItemStatus(ItemInfo itemInfo)
        {
            return IsItemInStock(itemInfo) ? Strings.InStock : Strings.OutOfStock;
        }

        /// <summary>
        /// <para><b>What is use of this method.</b></para>
        /// Returns the textual status for a single variant: if quantity is null treat as InStock, otherwise check numeric quantity to decide InStock/OutOfStock.
        /// <para><b>From where it is being called.</b></para>
        /// Used by variant row renderers in the UI to display a variant-specific stock label.
        /// <para><b>What are the parameters that are accepted</b></para>
        /// itemAttributeModel: The variant model whose stock status will be evaluated.
        /// </summary>
        /// <param name="itemAttributeModel">The `ItemAttributeModel` representing the variant.</param>
        /// <returns>Returns a status string (`Strings.InStock` or `Strings.OutOfStock`) for the variant.</returns>
        public string GetItemVariantStatus(ItemAttributeModel? itemAttributeModel)
        {
            return itemAttributeModel?.Quantity == null ? Strings.InStock : (itemAttributeModel.Quantity > 0 ? Strings.InStock : Strings.OutOfStock);
        }

        /// <summary>
        /// <para><b>What is use of this method.</b></para>
        /// Indicates whether the quantity input field should be editable for the given item: editable only when edit mode is active, the item has no attributes, and inventory tracking is enabled.
        /// <para><b>From where it is being called.</b></para>
        /// Called by UI control logic to enable or disable the quantity input for inline editing.
        /// <para><b>What are the parameters that are accepted</b></para>
        /// itemInfo: The `ItemInfo` to evaluate for editability conditions.
        /// </summary>
        /// <param name="itemInfo">The item to check for quantity field editability.</param>
        /// <returns>Returns true when the quantity field should be editable; otherwise false.</returns>
        public bool IsQuantityFieldEditable(ItemInfo itemInfo)
        {
            return itemInfo.IsEditModeActive && (itemInfo.ItemAttributes == null || itemInfo.ItemAttributes.Count == 0) && itemInfo.TrackInventory;
        }

        /// <summary>
        /// <para><b>What is use of this method.</b></para>
        /// Determines whether an item is considered in stock by computing its effective quantity and checking that it is not zero.
        /// <para><b>From where it is being called.</b></para>
        /// Used throughout the UI and helpers to decide stock-dependent behavior (status labels, enable/disable actions).
        /// <para><b>What are the parameters that are accepted</b></para>
        /// itemInfo: The `ItemInfo` used to compute the current quantity.
        /// </summary>
        /// <param name="itemInfo">The item whose in-stock status is being evaluated.</param>
        /// <returns>Returns true when the computed quantity is non-zero; otherwise false.</returns>
        public bool IsItemInStock(ItemInfo itemInfo)
        {
            var quantity = GetQuantityData(itemInfo);
            return quantity != 0;
        }
        #endregion
    }
}