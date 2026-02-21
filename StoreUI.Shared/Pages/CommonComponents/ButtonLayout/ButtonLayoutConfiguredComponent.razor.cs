using Common.Utility.Models;
using Microsoft.AspNetCore.Components;
using StoreApi;
using StoreInterface.Models.Item;
using StoresUI.Shared.Resources;
using System.Collections.Concurrent;
using System.Globalization;

namespace StoreUI.Pages.Pages.CommonComponents.ButtonLayout
{
    public partial class ButtonLayoutConfiguredComponent
    {
        [Parameter]
        public ButtonConfigModel ButtonGridDetailObj {  get; set; } = new();
        [Parameter]
        public EventCallback<ButtonClickContext> OnClickOfConfiguredButton { get; set; }
        [Parameter]
        public bool IsShowOverlayOnSelection { get; set; } = false;

        [Parameter] public EventCallback<ButtonClickContext> OnAddClick { get; set; }
        [Parameter] public EventCallback<ButtonConfigModel> TriggerItemUpdate { get; set; }
        [Parameter] public EventCallback<ButtonClickContext> OnAdditionalInfoClick { get; set; }
        [Parameter]
        public bool IsFromItemListing { get; set; } = false;
        public bool IsItemOutOfStock { get; set; } = false;
        public bool IsItemInactive { get; set; } = false;

        private async void OnClickOfButtonItem()
        {
            if (!IsLoading && !IsItemOutOfStock)
            {
                var context = new ButtonClickContext
                {
                    Button = ButtonGridDetailObj,
                    Item = Item
                };
                await OnClickOfConfiguredButton.InvokeAsync(context);
            }
        }

        [Parameter]
        public string CustomHeight { get; set; }
        [Parameter]
        public string CustomFontSize { get; set; }

        private ItemModel Item;

        private void OnAddButtonClick(ButtonConfigModel buttonConfigModel)
        {
            if (!IsLoading && !IsItemOutOfStock && !IsItemInactive)
            {
                var context = new ButtonClickContext
                {
                    Button = buttonConfigModel,
                    Item = Item
                };
                OnAddClick.InvokeAsync(context);
            }
        }
        private void OnAdditionalInfoClicked(ButtonConfigModel buttonConfigModel)
        {
            if(!IsLoading && !IsItemOutOfStock && !IsItemInactive)
            {
                var context = new ButtonClickContext
                {
                    Button = buttonConfigModel,
                    Item = Item
                };
                OnAdditionalInfoClick.InvokeAsync(context);
            }
        }
        /// <summary>
        /// This method is bound to provide the dynamic style of mud icon button where style data is 
        /// dependent on model.
        /// 
        /// This function generates style tag along with the dynamic values.
        /// </summary>
        /// <param name="color">
        /// This param will be passed from the razor component. 
        /// 
        /// This will be the string format hex color code.
        /// </param>
        /// <returns>
        /// This method returns the dictionary of string and object, 
        /// 
        /// Here string is the tag and object could be anything which needs to be defined dynamically 
        /// in tag.
        /// </returns>
        private string GetDivStyle(bool isShowImage, string imageUrl, string backColorCode)
        {
            // Initial style
            var inlineStyle = $"width: 100%; height: 120px; padding: 4px; border-radius: 2px; background-color: {backColorCode};";

            // Append background image styles if applicable
            if (isShowImage && !string.IsNullOrEmpty(imageUrl))
            {
                inlineStyle += $" background-image: url('{imageUrl}'); background-size: cover; background-position: center; background-repeat: no-repeat;";
            }

            return inlineStyle;
        }

        /// <summary>
        /// This method is bound to provide the dynamic style where style data is dependent on model.
        /// 
        /// This function generates style tag along with the dynamic values.
        /// </summary>
        /// 
        /// <param name="textColor">
        /// This param will be passed from the razor component. 
        /// 
        /// This will be the string format hex color code.
        /// </param>
        /// 
        /// <returns>
        /// This method returns the dictionary of string and object, 
        /// 
        /// Here string is the tag and object could be anything which needs to be defined dynamically 
        /// in tag.
        /// </returns>
        private Dictionary<string, object> GetMudTextStyleDynamically(string textColor, bool isTextComponentVisible)
        {
            var attributes = new Dictionary<string, object>();
            var visibilityCSSValue = isTextComponentVisible ? "visible" : "hidden";
            // Conditionally add inline style if needed
            var inlineStyle = $"color: #{textColor}; font-size: 14px; width: 100%; text-overflow: ellipsis; visibility: {visibilityCSSValue};";
            attributes["style"] = inlineStyle;

            return attributes;
        }

        /// <summary>
        /// This method is bound with the Item text present on the button layout in grid.
        /// 
        /// This function will check for certain characters of string post that, will add ellipsis.
        /// Making long statement like "Concession...".
        /// </summary>
        /// 
        /// <param name="itemName">
        /// Here, itemName is string and could be of any size, if count is more than 9, the string
        /// will automatically ellipsised.
        /// </param>
        /// 
        /// <returns>
        /// if string is larger then 9 characters, it will return string with ellipsis.
        /// 
        /// else itemName without any change will be returned.
        /// </returns>
        private string GetButtonNameForGridWithEllipsis(string itemName, int charLength = 9)
        {
            string processedString = string.Empty;
            if (itemName.Count() > charLength)
            {
                for (int i = 0; i < itemName.Count(); i++)
                {
                    if (i == charLength)
                    {
                        processedString += Strings.Ellipsis;
                        break;
                    }
                    processedString += itemName[i];
                }
            }
            else
            {
                processedString = itemName;
            }
            return processedString;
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

        private static readonly ConcurrentDictionary<string, (ItemModel Item, long Ticks)> _itemCache
    = new(StringComparer.Ordinal);
        private static readonly TimeSpan _cacheTtl = TimeSpan.FromMinutes(1);
        private static readonly CultureInfo _enUS = CultureInfo.GetCultureInfo("en-US");


        protected override async Task OnInitializedAsync()
        {
            // No loader toggles, no mid-way StateHasChanged.
            if (ButtonGridDetailObj?.ItemId == null)
                return;

           
            Item = await GetOrAddItem(ButtonGridDetailObj.ItemId);
            if (Item == null) return;

            // 2) Fast field projections (no LINQ where possible)
            ButtonGridDetailObj.ItemCategoryId = Item.CategoryId;
            ButtonGridDetailObj.Item = Item.Name;
            //ButtonGridDetailObj.Item = Item.Active ? Item.Name : $"{Item.Name} ({Strings.InActive})";

            if (Item.ImageIds is { Count: > 0 })
                ButtonGridDetailObj.ImageId = Item.ImageIds[0];
            else
                ButtonGridDetailObj.ImageId = string.Empty;

            ButtonGridDetailObj.ItemPrice = ComputePriceLabel(Item);

            bool outOfStock = false;
            if (IsFromItemListing && Item.TrackInventory)
            {
                if (Item.Quantity == 0)
                {
                    outOfStock = true;
                }
                else if (Item.Quantity == null)
                {
                    if (Item.ItemAttributes is { Count: > 0 })
                    {
                        outOfStock = true; // assume OOS until we find any qty > 0
                        for (int i = 0; i < Item.ItemAttributes.Count; i++)
                        {
                            var q = Item.ItemAttributes[i].Quantity ?? 0;
                            if (q > 0) { outOfStock = false; break; }
                        }
                    }
                    else
                    {
                        outOfStock = false;
                    }
                }
            }            

            IsItemOutOfStock = outOfStock;
            

            if (IsFromItemListing)
            {
                IsItemInactive = !Item.Active;
                ButtonGridDetailObj.IsItemLoaded = true;
                ButtonGridDetailObj.IsOutOfStock = outOfStock;
                await TriggerItemUpdate.InvokeAsync(ButtonGridDetailObj);
            }
            else
            {
                IsItemInactive = false;
                ButtonGridDetailObj.IsItemLoaded = true;
                ButtonGridDetailObj.IsOutOfStock = false;
            }

           
        }

        private async Task<ItemModel?> GetOrAddItem(string id)
        {
            var nowTicks = DateTime.UtcNow.Ticks;

            if (_itemCache.TryGetValue(id, out var cached))
            {
                if (nowTicks - cached.Ticks <= _cacheTtl.Ticks)
                    return cached.Item;
            }

            var fetched = await GetItemAsync(id);
            if (fetched != null)
                _itemCache[id] = (fetched, nowTicks);

            return fetched;
        }

        // Computes either "$X" or "$X - $Y" using attribute prices when available.
        private static string ComputePriceLabel(ItemModel item)
        {
            decimal basePrice = Convert.ToDecimal(item.Price);

            if (item.ItemAttributes is { Count: > 0 })
            {
                decimal? min = null, max = null;
                for (int i = 0; i < item.ItemAttributes.Count; i++)
                {
                    var p = item.ItemAttributes[i].Price;
                    if (!p.HasValue) continue;

                    if (min is null || p.Value < min.Value) min = p.Value;
                    if (max is null || p.Value > max.Value) max = p.Value;
                }

                if (min.HasValue && max.HasValue)
                {
                    if (min.Value == max.Value)
                        return min.Value.ToString("C", _enUS);
                    return $"{min.Value.ToString("C", _enUS)} - {max.Value.ToString("C", _enUS)}";
                }
            }

            return basePrice.ToString("C", _enUS);
        }

        /// <summary>
        /// Asynchronously retrieves the list of items from the data API,
        /// including inactive items, and stores them in <c>mCategoryItemList</c>.
        /// </summary>
        /// <remarks>is
        /// This method sets <c>mCategoryItemList</c> to an empty list if the API response  null
        /// or if an exception occurs during the fetch operation.
        /// </remarks>
        /// <returns>A task representing the asynchronous operation.</returns>
        /// <summary>
        /// Asynchronously retrieves an item by its ID from the data API.
        /// </summary>
        /// <param name="itemId">The ID of the item to retrieve.</param>
        /// <returns>The <see cref="ItemModel"/> corresponding to the given ID, or null if not found.</returns>
        private async Task<ItemModel?> GetItemAsync(string itemId)
        {
            if (string.IsNullOrWhiteSpace(itemId))
                return null;
            var responseWrapper = await TerminalData.DataApi.ItemGet(
                 new ItemIdRequest { ItemId = itemId });

            if (responseWrapper is { IsSuccess: true, Data: not null })
            {
                return responseWrapper.Data;
            }
            return null;
        }

        private TypeOfButtonLayoutItemToRender GetTypeToRender()
        {
            return ButtonGridDetailObj.ShowImageOnButton 
                ? TypeOfButtonLayoutItemToRender.WithImageView
                : (ButtonGridDetailObj.ShowAddButtonTextOnButton || ButtonGridDetailObj.ShowAdditionalInfoOnButton)
                    ? TypeOfButtonLayoutItemToRender.WithoutImageNonCenterView
                    : (ButtonGridDetailObj.ShowItemNameOnButton || ButtonGridDetailObj.ShowPriceOnButton)
                        ? TypeOfButtonLayoutItemToRender.WithoutImageCenterView
                        : TypeOfButtonLayoutItemToRender.None;
        }
    }

    public enum TypeOfButtonLayoutItemToRender
    {
        None = 0,
        WithoutImageCenterView = 1,
        WithoutImageNonCenterView = 2,
        WithImageView = 3,
    }

}
