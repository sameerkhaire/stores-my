using EmbeddedApiInterface.Service;
using Microsoft.AspNetCore.Components;
using Microsoft.JSInterop;
using MudBlazor;
using Nextended.Core.Extensions;
using StoreApi;
using StoreInterface.Enums;
using StoreInterface.Models.Item;
using StoresUI.Shared.Resources;
using StoresUI.Shared.Utils;
using StoreUI.Pages.Navigation;
using StoreUI.Pages.Pages.Base;
using StoreUI.Pages.Pages.CommonComponents;
using StoreUI.Pages.Services;
using StoreUI.Pages.Utils;

namespace StoreUI.Pages.Pages.InventoryFeature.Items
{
    public partial class ManageItemsLayout : AuthPageBase
    {
        [Inject] IJSRuntime JSRuntime { get; set; }
        [Inject] IDialogService DialogService { get; set; }
        [Inject] IBackgroundSyncQueue SyncQueue { get; set; } = default!;
        private int CurrentPage = 1;
        private int RowsPerPage = 10; 
        private int NumberOfPages;

        private string SearchText = string.Empty;
        //This is for to manage the loaders to avoid while showing the search.
        private bool IsShowLoader = true;
        // Cached permission flags (initialized once per component instance / page load)
        public bool HasItemCreatePermission { get; private set; }
        public bool HasItemCreateOrEditPermission { get; private set; }
        public bool HasItemEditPermission { get; private set; }
        public bool HasItemDeletePermission { get; private set; }
        public bool HasItemEditOrDeletePermission { get; private set; }
        public bool HasItemEditOrDeleteOrViewPermission { get; private set; }
        public bool HasItemViewPermission { get; private set; }
        /// <summary>
        /// This instance is used in the UI to unselect the searchedItem programatically as selection was
        /// persisting in the table.
        /// </summary>
        private MudDataGrid<ItemInfoModel> InventoryItemListGrid;

        /// <summary>
        /// This param contains the basic searchedItem listing and used in UI to render the data in the field.
        /// 
        /// Data will come from the API. This param is especially for non mobile size layout.
        /// </summary>
        private List<ItemInfoModel> ItemListing = new List<ItemInfoModel>();

        /// <summary>
        /// This param contains the basic searchedItem listing and used in UI to render the data in the field.
        ///
        /// Data will come from the API, This param is especially for the mobile size layout.
        /// </summary>
        private List<ItemInfoModel> ItemsMobileListing = new List<ItemInfoModel>();

        /// <summary>
        /// This param contains the selected items listing from the table.
        /// 
        /// This searchedItem listing will be cleared upon delete or upon unselection of all items.
        /// </summary>
        private List<ItemInfoModel> SelectedItemsFromTable = new List<ItemInfoModel>();

        /// <summary>
        /// This param contains the image data for the searchedItem listing.
        /// 
        /// In this param, Dictionary is used to store the image data for the searchedItem listing in respect
        /// of the Item Id.
        /// </summary>
        private Dictionary<string, string> ImageDataForItemList = new Dictionary<string, string>();

        /// <summary>
        /// This param is bound in the UI with Drawer which opens from bottom.
        ///
        /// This flag will show the bottom sheet with variant details if set to true.
        /// In case of false, drawer will close.
        /// </summary>
        private bool _isVariantDrawerOpen = false;

        /// <summary>
        /// This param is used to contain the item information which user has selected
        /// in the mobile device.
        ///
        /// Mobile device size Layout has sheet feature which would need a reference of item
        /// to perform operations such as activate/deactivate or edit.
        /// </summary>
        private ItemInfoModel ItemInfoForVariantSheet = new ItemInfoModel();

        /// <summary>
        /// Initialized method.
        /// </summary>
        protected override async Task OnAuthenticatedInitializedAsync()
        {
            MainLayout.AppBarTitle = "Manage Items";
            InitializePermissionFlags(); // cache permissions early
            await IsBusyFor(async () =>
            {

                var list = await GetItemsList(0);

                ItemsMobileListing.Clear();
                AddItemsInMobileList(list);
            });
        }


        /// <summary>
        /// Caches all permission evaluations once to avoid repeated dataset iteration.
        /// Re-evaluated only on full page refresh (component re-creation).
        /// </summary>
        private void InitializePermissionFlags()
        {
            var utils = PermissionUtils.Instance;
            HasItemCreatePermission = utils.HasPermission(Permission.ItemCreate);
            HasItemEditPermission = utils.HasPermission(Permission.ItemEdit);
            HasItemDeletePermission = utils.HasPermission(Permission.ItemDelete);
            HasItemViewPermission = utils.HasPermission(Permission.ItemView);

            HasItemCreateOrEditPermission = HasItemCreatePermission || HasItemEditPermission;
            HasItemEditOrDeletePermission = HasItemEditPermission || HasItemDeletePermission;
            HasItemEditOrDeleteOrViewPermission =
                HasItemEditPermission || HasItemDeletePermission || HasItemViewPermission;
        }

        public bool GetIsShowLoader()
        {
            return !IsShowLoader;
        }

        private async Task OnSearchTextChanged(string searchText)
        {
            try
            {
                IsShowLoader = false;
                SearchText = searchText;
                CurrentPage = 1;
                var list = await GetItemsList(CurrentPage);
                //This is for mobile view list.
                IsAllItemLoadedInMobile = false;
                MobilePageNumber = 2;
                ItemsMobileListing.Clear();
                AddItemsInMobileList(list);
            }
            catch (Exception e) { }
            finally
            {
                IsShowLoader = true;
                await InvokeAsync(StateHasChanged);
            }
        }

        /// <summary>
        /// This method calls the API based on the passed page number.
        /// 
        /// This method fills the ItemListing instance for rendering the 
        /// items in the listing of the screen.
        /// </summary>
        /// <param name="page">
        /// This param is int and indicates the number of page content needs
        /// to be loaded.
        /// </param>
        /// <returns>
        /// This method returns the List of ItemInfoModel type.
        ///
        /// This return data is not useful for the web and tablet screen size devices.
        /// The returned data is used to store the result data in Mobile item listing
        /// which do not get clear for infinite scrolling.
        /// </returns>
        private async Task<List<ItemInfoModel>> GetItemsList(int page)
        {
            var baseUrl = TerminalData.DataApi.BaseUrl;
            try
            {
                page = Math.Max(0, (page - 1) * RowsPerPage);
                ResponseWrapper<List<ItemInfoModel>> responseWrapper = await TerminalData.DataApi.ItemSearch(new ItemSearchRequest()
                {
                    Offset = page,
                    ReturnCount = true,
                    Limit = RowsPerPage,
                    Order = 1,
                    IncludeInactive = true,
                    SearchBy = SearchText
                });
                if (responseWrapper.IsSuccess)
                {
                    NumberOfPages = Math.Max(1, (int)Math.Ceiling((double)responseWrapper.TotalCount / RowsPerPage));

                    ItemListing.Clear();
                    ItemListing = responseWrapper.Data;
                    if (ItemListing != null && ItemListing.Count > 0)
                    {
                        foreach (var item in ItemListing)
                        {
                            if (!ImageDataForItemList.ContainsKey(item.ItemId))
                            {
                                ImageDataForItemList.Add(item.ItemId, Utilities.GenerateImageUrlfromId(baseUrl, item.ImageId, 48, 48));
                            }
                        }
                    }
                    await InvokeAsync(StateHasChanged);

                }
                else
                {
                    await ShowDialog("Error", responseWrapper.Error.Errors.First().Message, false, Strings.Ok, null);
                }
                return ItemListing ?? [];
            }
            catch (Exception ex)
            {
                Console.WriteLine(ex.ToString());
                return [];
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
        public bool HasAnyPermission(params Permission[] permissions) => PermissionUtils.Instance.HasAnyPermission(permissions);


        /// <summary>
        /// This method will be called on Changes in the selected items listing.
        /// 
        /// This method is bound in the UI and will provide the callback upon changes in the selection
        /// of the items.
        /// </summary>
        /// <param name="items"></param>
        private void OnSelectedItemsChanged(HashSet<ItemInfoModel> items)
        {
            SelectedItemsFromTable = items.ToList();
        }

        /// <summary>
        /// This method is bound with the UI.
        /// 
        /// If quantity is either null or 0 then it will return the "-"
        /// else it will return the quantity in string format.
        /// </summary>
        /// 
        /// <param name="quantity">
        /// This param contains the quantity of the searchedItem to be presented
        /// in the column.
        /// </param>
        /// 
        /// <returns>
        /// this method will either retunr the "-" in case of quantity being
        /// either 0 or null.
        /// 
        /// else it will return the quantity in string format.
        /// </returns>
        private string GetQuantity(int? quantity)
        {
            return (quantity == null) ? Strings.Dash : $"{quantity}";
        }

        /// <summary>
        /// This method is used to load the data based on the selected page number
        /// </summary>
        /// <param name="i"></param>
        private async void PageChanged(int i)
        {
            await IsBusyFor(async () =>
            {
                try
                {
                    CurrentPage = i;
                    await GetItemsList(CurrentPage);
                }
                catch (Exception ex)
                {
                    Console.WriteLine(ex.ToString());
                }
                finally
                {
                    await InvokeAsync(StateHasChanged);
                }
            });
        }

        /// <summary>
        /// Back click of the appbar is handled through here.
        /// </summary>
        public async void OnBackClick()
        {
            await JSRuntime.InvokeVoidAsync("history.back");
        }

        /// <summary>
        /// items/add show create item
        /// items/{ITEM_ID} show everything disabled with the edit button if has permission
        /// items/{ITEM_ID}/edit show every item field as editable.
        /// </summary>
        /// <param name="itemId"></param>
        /// <param name="actionType"></param>
        public void NavigateToAddEditOrViewItem(string? itemId, string? actionType = null)
        {
            if (string.IsNullOrEmpty(itemId))
            {
                navigationManager.NavigateTo(Routes.Item.Items + "/add");
                return;
            }

            var path = Routes.Item.Items + $"/{itemId}";
            if (!string.IsNullOrEmpty(actionType))
            {
                path += $"/{actionType}";
            }
            navigationManager.NavigateTo(path);
        }

        private string GetActionButtonName(String action, string itemId)
        {
            return action + itemId;
        }

        /// <summary>
        /// This method is bound with the Import items button in the screen.
        /// 
        /// Upon click of the button this user will be prompted for import 
        /// items.
        /// </summary>
        private async void OnClickOfImportItem()
        {
            var parameters = new DialogParameters<ImportItemDialogLayout>();
            var options = new DialogOptions()
            {
                BackdropClick = false,
                CloseButton = false,
                MaxWidth = MaxWidth.Medium,
                CloseOnEscapeKey = false,
                FullWidth = true,
                NoHeader = true,
                BackgroundClass = "background-blur-class"
            };
            var dialog = await DialogService.ShowAsync<ImportItemDialogLayout>(null, parameters, options);
            var result = await dialog.Result;
            if (result is { Canceled: false })
            {
                var returnedResult = await dialog.GetReturnValueAsync<Tuple<List<ItemModel>, List<ItemModel>>>();
                await IsBusyFor(async () =>
                {
                    if (returnedResult != null)
                    {
                        if (!returnedResult.Item1.IsNullOrEmpty())
                        {
                            foreach (var itemModel in returnedResult.Item1)
                            {
                                ItemCreateUpdateRequest request = GetItemCreateUpdateRequest(itemModel);
                                request.Quantity = itemModel.Quantity;
                                ResponseWrapper<ItemModel> addItemResponse = await TerminalData.DataApi.ItemCreate(request);
                            }
                        }

                        if (!returnedResult.Item2.IsNullOrEmpty())
                        {
                            bool isAllItemUpdatedSuccessfully = true;
                            foreach (var itemModel in returnedResult.Item2)
                            {
                                ItemCreateUpdateRequest request = GetItemCreateUpdateRequest(itemModel);
                                ResponseWrapper<List<ItemModel>> searchItemResponse = await TerminalData.DataApi.ItemSearchDetail(new ItemSearchRequest()
                                {
                                    SearchBy = $"\"{request.Name}\"",
                                    IncludeInactive = true
                                });
                                if (searchItemResponse != null && searchItemResponse.IsSuccess && searchItemResponse.Data != null && searchItemResponse.Data.Count > 0)
                                {
                                    var searchedItem = searchItemResponse.Data.FirstOrDefault(item => item.Name.Equals(request.Name, StringComparison.OrdinalIgnoreCase));
                                    request.ItemId = searchedItem?.ItemId ?? string.Empty;
                                    var itemResponseForImages = await TerminalData.DataApi.ItemGet(new ItemIdRequest() { ItemId = request.ItemId });
                                    if (itemResponseForImages != null && itemResponseForImages.IsSuccess && itemResponseForImages.Data != null)
                                    {
                                        request.ImageIds = itemResponseForImages.Data.ImageIds;
                                    }
                                    var quantity = searchedItem?.Quantity ?? 0;
                                    request.ModifierGroups = itemResponseForImages.Data.ModifierGroups; //setting this here as there is no modifiers detail in imported excel data to update...
                                    if (request.TrackInventory)
                                    {
                                        var itemUpdateResult = await CallApiToUpdateItem(request);
                                        if (!itemUpdateResult.Item1)
                                        {
                                            isAllItemUpdatedSuccessfully = false;
                                        }
                                        else
                                        {
                                            if (request.ItemAttributes.IsNullOrEmpty())
                                            {
                                                int finalQuantity = (itemModel.Quantity ?? 0) - (quantity);
                                                var quantityResult = await CallApiToUploadQuantity(request.ItemId, finalQuantity);
                                                if (!quantityResult.Item1)
                                                {
                                                    isAllItemUpdatedSuccessfully = false;
                                                }
                                            }
                                            else
                                            {
                                                //calling this as update Item will change the item variant Ids...
                                                var remoteItem = await TerminalData.DataApi.ItemGet(new ItemIdRequest() { ItemId = request.ItemId });
                                                List<ItemAttributeModel> itemAttributes = remoteItem?.Data?.ItemAttributes ?? new List<ItemAttributeModel>();
                                                for (int i = 0; i < itemAttributes?.Count; i++)
                                                {
                                                    var variantFromServer = itemAttributes?[i];
                                                    var variant = itemModel.ItemAttributes?[i];
                                                    var finalQuantity = (variant?.Quantity ?? 0) - (variantFromServer?.Quantity ?? 0);
                                                    var quantityResult = await CallApiToUploadQuantity(variantFromServer?.ItemId ?? string.Empty, finalQuantity);
                                                    if (!quantityResult.Item1)
                                                    {
                                                        isAllItemUpdatedSuccessfully = false;
                                                    }
                                                }
                                            }
                                        }
                                    }
                                    else
                                    {
                                        await CheckPreviousTrackStatusAndUpdateQuantity(request, searchedItem);
                                        var itemUpdateResult = await CallApiToUpdateItem(request);
                                        if (!itemUpdateResult.Item1)
                                        {
                                            isAllItemUpdatedSuccessfully = false;
                                            await ShowDialog("Error", itemUpdateResult.Item2, false, Strings.Ok, null);
                                        }
                                    }
                                }
                                else
                                {
                                    isAllItemUpdatedSuccessfully = false;

                                }
                            }
                            if (!isAllItemUpdatedSuccessfully)
                            {
                                await ShowDialog("Error", "Some of the items were not able to import.", false, Strings.Ok, null);
                            }
                        }
                        await GetItemsList(CurrentPage);

                        await InvokeAsync(StateHasChanged);
                    }
                });
            }
        }

        private async Task CheckPreviousTrackStatusAndUpdateQuantity(ItemCreateUpdateRequest request, ItemModel? itemInfo)
        {
            if (itemInfo == null)
            {
                return;
            }
            if (request.ItemAttributes.IsNullOrEmpty())
            {
                //Single item, updating the quantity, this will only update if Track inventory was checked but recently unchecked.
                if (request.TrackInventory == !itemInfo.TrackInventory && request.TrackInventory == false && itemInfo.Quantity != null)
                {
                    var quantityAdjustmentValue = 0 - itemInfo.Quantity;
                    var quantityResult = await CallApiToUploadQuantity(request.ItemId, quantityAdjustmentValue ?? 0);
                    if (!quantityResult.Item1)
                    {
                        await ShowDialog("Error", quantityResult.Item2, false, Strings.Ok, null);
                    }
                }
            }
            else
            {
                //Variant item, update variant quantity, this will only update if Track inventory was checked but recently unchecked.
                bool anyOfQuantityIsNull = itemInfo?.ItemAttributes?.Any(attribute => attribute.Quantity == null) == true;
                string errorText = string.Empty;
                if (request.TrackInventory == !itemInfo?.TrackInventory && request.TrackInventory == false && !anyOfQuantityIsNull)
                {
                    itemInfo?.ItemAttributes?.ForEach(async (attribute) =>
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
            }
        }

        /// <summary>
        /// Calls the API to update an searchedItem with the provided request.
        /// </summary>
        /// 
        /// <param name="request">
        /// The searchedItem update request.
        /// </param>
        /// 
        /// <returns>
        /// A tuple indicating whether the searchedItem was saved successfully 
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
        /// Uploads the total quantity of a variant for an searchedItem.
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
            return new Tuple<bool, string>(isDataUpdatedSuccessfully, quantityResponse?.Error?.Errors.FirstOrDefault()?.Message ?? string.Empty);
        }


        private ItemCreateUpdateRequest GetItemCreateUpdateRequest(ItemModel itemModel)
        {
            return new ItemCreateUpdateRequest()
            {
                Name = itemModel.Name,
                Description = itemModel.Description,
                Taxable = itemModel.Taxable,
                TaxClassId = itemModel.TaxClassId,
                UnitId = itemModel.UnitId,
                CategoryId = itemModel.CategoryId,
                BrandId = itemModel.BrandId,
                AdditionalInfo = itemModel.AdditionalInfo,
                Active = itemModel.Active,
                Price = itemModel.Price,
                VariablePrice = itemModel.VariablePrice,
                TrackInventory = itemModel.TrackInventory,
                ReorderPoint = itemModel.ReorderPoint,
                ImageIds = itemModel.ImageIds,
                MerchantKey = itemModel.MerchantKey,
                Sku = itemModel.Sku,
                Barcode = itemModel.Barcode,
                Attributes = itemModel.Attributes,
                ItemAttributes = itemModel.ItemAttributes,
                ModifierGroups = itemModel.ModifierGroups,
                AllowNote = itemModel.AllowNote
            };
        }

        /// <summary>
        /// This method will be called upon click of the delete icon action button.
        /// 
        /// Upon click, the method shows the dialog to the user for the confirmation about
        /// the searchedItem delete, upon positive response, the searchedItem will be deleted from the list.
        /// k
        /// This method is for single searchedItem delete procedure and not for the bulk delete option.
        /// </summary>
        /// <param name="item"></param>
        private async void OnClickOfDeleteAction(ItemInfoModel item)
        {
            bool isItemConfirmedForDelete = await ShowDeleteItemDialog(true);
            if (isItemConfirmedForDelete)
            {
                await IsBusyFor(async () =>
                {
                    await DeleteItem([item]);
                    ItemsMobileListing.Remove(item);
                });
            }
            await InvokeAsync(StateHasChanged);
        }

        /// <summary>
        /// Deletes the specified list of items by sending their ItemIds to the backend API.
        /// Removes deleted items from the listing and shows appropriate error messages if needed.
        /// </summary>
        /// <param name="items">The list of items to delete.</param>
        private async Task DeleteItem(List<ItemInfoModel> items)
        {
            if (items == null || items.Count == 0)
                return;

            var itemIds = items
                .Select(item => item.ItemId)
                .Where(id => !string.IsNullOrWhiteSpace(id))
                .ToHashSet();

            try
            {
                var deleteModel = new ItemDeleteRequest { ItemIds = itemIds };

                var response = await TerminalData.DataApi.ItemDelete(deleteModel);

                string? errorMessage = response?.Error?.Errors?.FirstOrDefault()?.Message;
                string? message = null;
                if (response?.IsSuccess == true)
                {
                    ItemListing.RemoveRange(items);
                    if (!ItemListing.Any() && CurrentPage > 1)
                    {
                        Console.WriteLine("CurrentPage : " + CurrentPage);
                        CurrentPage--;
                    }
                    await GetItemsList(CurrentPage);
                    message = items.Count == 1
                        ? string.Format(Strings.ItemDeletedSuccessfully, items.Count, Strings.Item)
                        : string.Format(Strings.ItemsDeletedSuccessfully, items.Count, Strings.Items);

                    await ShowDialog(Strings.DeleteItem, message, false, Strings.Ok, null);

                }
                else
                {
                    var inUseIds = itemIds
                        .Where(id => !string.IsNullOrWhiteSpace(id) &&
                                     errorMessage?.IndexOf(id, StringComparison.OrdinalIgnoreCase) >= 0)
                        .ToHashSet();

                    var deletedItems = items
                        .Where(item => item.ItemId != null && !inUseIds.Contains(item.ItemId))
                        .ToList();

                    int inUseCount = inUseIds.Count;

                    string inUseItemNames = string.Join(", ",
                                items
                                .Where(item => !string.IsNullOrWhiteSpace(item.ItemId) && inUseIds.Contains(item.ItemId))
                                .Select(item => item.Name));

                    if (inUseCount > 0)
                    {
                        string errorText = inUseCount == 1
                            ? string.Format(Strings.ItemInUseError, inUseItemNames, Strings.Is)
                            : string.Format(Strings.ItemsInUseError, inUseItemNames, Strings.Are);

                        if (message != null)
                        {
                            await ShowDialog(Strings.DeleteItem, $"{message}<br/>{errorText}", false, Strings.Ok, null);

                        }
                        else
                        {
                            await ShowDialog(Strings.DeleteItem, errorText, false, Strings.Ok, null);
                        }


                    }
                    else if (!string.IsNullOrWhiteSpace(errorMessage))
                    {
                        await ShowDialog(Strings.Error, errorMessage, false, Strings.Ok, null);
                    }
                }
            }
            catch (Exception ex)
            {
                Console.WriteLine("DeleteItem Exception: " + ex.Message);
            }
        }


        private void OnSwitchChange(ItemInfoModel item, bool active, bool isFromSingleItem = false)
        {
            if (isFromSingleItem)
            {
                string message = active
                    ? string.Format(Strings.ItemActivated, 1, Strings.Item)
                    : string.Format(Strings.ItemDeactivated, 1, Strings.Item);

                _ = ShowDialog(Strings.UpdateItem, message, false, Strings.Ok, null);
            }

            ResponseWrapper<ItemModel>? updateResult;
            item.Active = active;
            InvokeAsync(StateHasChanged);
            Task.Run(async () =>
            {
                ItemModel itemModel = new ItemModel();
                var itemModelResponse = await TerminalData.DataApi.ItemGet(new ItemIdRequest() { ItemId = item.ItemId}, true);
                if (itemModelResponse != null && itemModelResponse.IsSuccess && itemModelResponse.Data != null)
                {
                    if (!itemModelResponse.Data.ItemAttributes.IsNullOrEmpty())
                    {
                        itemModelResponse.Data.ItemAttributes?.ForEach(item =>
                        {
                            item.Quantity = null;
                        });
                    }
                    itemModel = itemModelResponse.Data;
                }
                var request = new ItemCreateUpdateRequest()
                {
                    ItemId = itemModel.ItemId,
                    Name = itemModel.Name,
                    Description = itemModel.Description,
                    UnitId = itemModel.UnitId,
                    CategoryId = itemModel.CategoryId,
                    BrandId = itemModel.BrandId,
                    AdditionalInfo = itemModel.AdditionalInfo,
                    Active = active,
                    Price = itemModel.Price,
                    TrackInventory = itemModel.TrackInventory,
                    ReorderPoint = itemModel.ReorderPoint,
                    ImageIds = itemModel.ImageIds,
                    MerchantKey = itemModel.MerchantKey,
                    Sku = itemModel.Sku,
                    Barcode = itemModel.Barcode,
                    Attributes = itemModel.Attributes,
                    ItemAttributes = itemModel.ItemAttributes,
                    ModifierGroups = itemModel.ModifierGroups
                };
                updateResult = await TerminalData.DataApi.ItemUpdate(request, true);
                if (updateResult.IsSuccess)
                {
                    item.Active = active;
                }
                else
                {
                    item.Active = !active;
                }
                _ = InvokeAsync(StateHasChanged);
            });
        }


        /// <summary>
        /// This method is bound with the bottom option of 3 buttons, this method will be called
        /// upon click of the activate button from the options present upon check box selection in 
        /// table.
        /// 
        /// Upon click of the Activate button, this method will set the flag in the list IsItemActive
        /// to True, marking the items as selected and turning ON the switch in UI.
        /// </summary>
        private void OnClickOfActivateSelected()
        {
            int deActiveItemCount = SelectedItemsFromTable.Count(item => !item.Active);
            string message = deActiveItemCount == 1
                ? string.Format(Strings.ItemActivated, deActiveItemCount, Strings.Item)
                : string.Format(Strings.ItemsActivated, deActiveItemCount, Strings.Items);
            if (deActiveItemCount > 0)
            {
                _ = ShowDialog(Strings.UpdateItem, message, false, Strings.Ok, null);
            }

            foreach (var item in SelectedItemsFromTable)
            {
                OnSwitchChange(item, true);
            }

            ResetSelectionOfItems();
        }

        /// <summary>
        /// This method is bound with the bottom option of 3 buttons, this method will be called
        /// upon click of the Deactivate button from the options present upon check box selection in 
        /// table.
        /// 
        /// Upon click of the Deactivate button, this method will set the flag in the list IsItemActive
        /// to False, marking the items as Unselected and turning OFF the switch in UI.
        /// </summary>
        private void OnClickOfDeactivateSelected()
        {
            int activeItemCount = SelectedItemsFromTable.Count(item => item.Active);
            string message = activeItemCount == 1
                ? string.Format(Strings.ItemDeactivated, activeItemCount, Strings.Item.ToLower())
                : string.Format(Strings.ItemsDeactivated, activeItemCount, Strings.Items.ToLower());
            if (activeItemCount > 0)
            {
                _ = ShowDialog(Strings.UpdateItem, message, false, "Ok", null);
            }
            foreach (var item in SelectedItemsFromTable)
            {
                OnSwitchChange(item, false);
            }
            ResetSelectionOfItems();
        }

        /// <summary>
        /// This method is bound with the bottom option of 3 buttons, this method will be called
        /// upon click of the Delete button from the options present upon check box selection in 
        /// table.
        /// 
        /// Upon click of the Delete button, this method will Call upon the DeleteItem method to remove
        /// the selected items from the table.
        /// 
        /// This method will work on multiple items delete.
        /// </summary>
        private async void OnClickOfDeleteSelected()
        {
            bool isItemConfirmedForDelete = await ShowDeleteItemDialog(SelectedItemsFromTable.Count == 1);
            if (isItemConfirmedForDelete)
            {
                await IsBusyFor(async () =>
                {
                    await DeleteItem(SelectedItemsFromTable);
                });
                ResetSelectionOfItems();
            }
        }

        /// <summary>
        /// This method will Reset the selection of items checked in table.
        /// 
        /// This method is called from either of the action from the 3 buttons from the
        /// bottom when any searchedItem is selected.
        /// </summary>
        private void ResetSelectionOfItems()
        {
            SelectedItemsFromTable = new List<ItemInfoModel>();
            InventoryItemListGrid.SelectedItems.Clear();
            InvokeAsync(StateHasChanged);
        }

        /// <summary>
        /// This method is for showing the delete confirmation dialog on click
        /// of either delete icon in the action column or Delete button from bottom
        /// 3 button section.
        /// 
        /// This method confirms and delete operation with user.
        /// </summary>
        /// 
        /// <param name="isDeletingSingleItem">
        /// True : User is going for single searchedItem delete resulting in setting the text
        /// message accordingly.
        /// False : User is going for Multiple items delete resulting in setting the text
        /// message accordingly.
        /// </param>
        /// 
        /// <returns>
        /// True : If user confirms the delete operation.
        /// Flase: If user rejects the delete operation.
        /// </returns>
        private async Task<bool> ShowDeleteItemDialog(bool isDeletingSingleItem)
        {
            var parameters = new DialogParameters<StoreGeneralDialog>
            {
                { dialog => dialog.ContentText, string.Format(Strings.DeleteItemDialogMsg, isDeletingSingleItem ? Strings.SingleItem : Strings.MultipleItem) },
                { dialog => dialog.PositiveBtnTxt, Strings.Delete },
                { dialog => dialog.NegativeBtnTxt, Strings.Cancel},
                { dialog => dialog.IsShowNegativeButton, true},
                { dialog => dialog.DialogTitle, string.Format(Strings.DeleteItemDialogTitle, isDeletingSingleItem ? Strings.Item : Strings.Items)},
                { dialog => dialog.VariantData, MudBlazor.Variant.Text}
            };

            var confirmationDialog = await DialogService.ShowAsync<StoreGeneralDialog>(null, parameters, StoreGeneralDialog.GetDialogOptions());

            var result = await confirmationDialog.Result;

            return result != null && !result.Canceled;
        }

        /// <summary>
        /// This method is being used from the UI to identify the inactive items.
        /// 
        /// If there are any inactive items are there, the activate button will enable, 
        /// other wise deactivate button will be enabled for the user.
        /// 
        /// In case if chosen searchedItem has both active and inactive searchedItem in the list, both 
        /// buttons i.e. Acitvate and Deactivate buttons will be enabled for user.
        /// </summary>
        /// <param name="IsSelectedItemAreActive">
        /// True : If wanted to check for Deactivate button as it will check for any already active searchedItem.
        /// True : If wanted to check for Activate button as it will check for any already inactive searchedItem.
        /// </param>
        /// 
        /// <returns></returns>
        private bool CheckForActiveOrInactiveItem(bool IsSelectedItemAreActive)
        {
            return SelectedItemsFromTable.FirstOrDefault(item => item.Active == IsSelectedItemAreActive) != null;
        }

        /// <summary>
        /// This method is being called from the UI mark up.
        ///
        /// This method inverts the flag of drawer open. making the
        /// bottom drawer either open or close.
        ///
        /// The drawer has active and edit functionality hence item
        /// reference is assigned to the common param [ItemInfoForVariantSheet]
        /// from where other operations can be taken on.
        /// </summary>
        /// <param name="item"></param>
        private void OpenVariantsDialog(ItemInfoModel item)
        {
            ItemInfoForVariantSheet = item;
            _isVariantDrawerOpen = !_isVariantDrawerOpen;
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
        /// This param is bound with the UI component of scrolling div.
        ///
        /// As the div reaches near to bottom another slot of content will be requested.
        /// This param is used in Java script code present in the mark up file.
        /// </summary>
        public ElementReference scrollableView;

        /// <summary>
        /// This method will be called on rendering gets completed.
        /// </summary>
        /// <param name="firstRender"></param>
        /// <returns></returns>
        protected override async Task OnAfterRenderAsync(bool firstRender)
        {
            await base.OnAfterRenderAsync(firstRender);
            if (firstRender)
            {
                await Task.Delay(1000);
                await JSRuntime.InvokeVoidAsync("scrollTracker.register", "scrollableView", DotNetObjectReference.Create(this));
            }
        }

        #region Mobile Pagination Code

        /// <summary>
        /// This param is used to set the state whether next slot
        /// of data is being currently being loaded or not.
        /// </summary>
        private bool IsMobileLoading = false;

        /// <summary>
        /// This param is used to set the state that all the content of
        /// item has been loaded in the list.
        ///
        /// Once this flag is set to true, the Item listing Get API will
        /// not be called.
        /// </summary>
        private bool IsAllItemLoadedInMobile = false;

        /// <summary>
        /// This param is used to manage the pages which are going to be loaded
        /// in the slot
        ///
        /// It starts with 2 because first slot of data is already loaded with
        /// the screen loading.
        /// </summary>
        private int MobilePageNumber = 2;

        /// <summary>
        /// This method is invoked from the Java script present at the mark up file.
        ///
        /// This method will receive the callback when the div has reached near to the
        /// bottom and needs to call the next slot of items from the api to append.
        ///
        /// This method loads the content but do not clear out the list as the items
        /// will be present which are previously loaded.
        /// </summary>
        [JSInvokable]
        public async void OnScroll()
        {
            if (!IsAllItemLoadedInMobile)
            {
                IsMobileLoading = true;
                await Task.Run(async () =>
                {
                    var list = await GetItemsList(MobilePageNumber);
                    CurrentPage = MobilePageNumber;
                    MobilePageNumber++;
                    if (list.Count < 10)
                    {
                        IsAllItemLoadedInMobile = true;
                    }
                    AddItemsInMobileList(list);
                });
                IsMobileLoading = false;
                await InvokeAsync(StateHasChanged);
            }
        }

        /// <summary>
        /// This method is used to add the items in the main list for the
        /// mobile view.
        ///
        /// It checks and adds the item in the main list for duplicates.
        /// </summary>
        /// <param name="list">
        /// This method accepts list of type ItemInfoModel containing the basic
        /// information of item present in the list.
        /// </param>
        private void AddItemsInMobileList(List<ItemInfoModel> list)
        {
            foreach (var item in list)
            {
                var itemExist = ItemsMobileListing.FirstOrDefault(data => data.ItemId.Equals(item.ItemId)) != null;
                if (!itemExist)
                {
                    ItemsMobileListing.Add(item);
                }
            }
        }

        #endregion
    }
}
