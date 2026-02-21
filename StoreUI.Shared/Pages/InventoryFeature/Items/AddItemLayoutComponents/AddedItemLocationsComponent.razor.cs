using System.ComponentModel.DataAnnotations;
using Common.Utility.Models.Inventory.Item;
using Microsoft.AspNetCore.Components;
using Microsoft.AspNetCore.Components.Web;
using MudBlazor.Utilities;
using Nextended.Core.Extensions;
using StoresUI.Shared.Resources;

namespace StoreUI.Pages.Pages.InventoryFeature.Items.AddItemLayoutComponents
{
    public partial class AddedItemLocationsComponent
    {
        /// <summary>
        /// Gets or sets the list of item locations.
        /// </summary>
        /// <remarks>
        /// <para><b>What is this param:</b> This parameter represents a collection of item locations, each containing details such as location ID, name, price, inventory tracking, quantity, and reorder point.</para>
        /// <para><b>What is use of this param:</b> It is used to initialize and manage the list of item locations displayed and manipulated in the component.</para>
        /// <para><b>Where it is being used:</b> It is used in the <see cref="InitializeLocationList"/> method to populate the internal list of locations and in various methods to update or display location data.</para>
        /// </remarks>
        [Parameter, Required]
        public List<ItemLocation> ItemLocationsList { get; set; } = [];

        /// <summary>
        /// Gets or sets the callback function to handle the deletion of an item location.
        /// </summary>
        /// <remarks>
        /// <para><b>What is this param:</b> This parameter is a delegate function that takes an <see cref="ItemLocation"/> as input and returns a <see cref="Task{Boolean}"/> indicating the success of the deletion.</para>
        /// <para><b>What is use of this param:</b> It is used to handle the deletion of an item location when the delete action is triggered.</para>
        /// <para><b>Where it is being used:</b> It is invoked in the <see cref="OnClickOfDelete"/> method to delete an item location from the list.</para>
        /// </remarks>
        [Parameter, Required]
        public Func<ItemLocation, Task<bool>> OnClickOfDeleteLocation { get; set; }

        /// <summary>
        /// Gets or sets a value indicating whether the component is in read-only mode.
        /// </summary>
        /// <remarks>
        /// <para><b>What is this param:</b> This parameter is a boolean flag that determines if the component should be rendered in a read-only state.</para>
        /// <para><b>What is use of this param:</b> It is used to disable editing functionality when set to <c>true</c>.</para>
        /// <para><b>Where it is being used:</b> It is used in the UI rendering logic to conditionally enable or disable editing features.</para>
        /// </remarks>
        [Parameter]
        public bool IsReadOnly { get; set; } = false;

        /// <summary>
        /// Gets or sets the callback to notify changes in the list of item locations.
        /// </summary>
        /// <remarks>
        /// <para><b>What is this param:</b> This parameter is an event callback that is triggered whenever the list of item locations is modified.</para>
        /// <para><b>What is use of this param:</b> It is used to propagate changes in the item locations list to the parent component.</para>
        /// <para><b>Where it is being used:</b> It is invoked in methods like <see cref="OnClickOfSave"/>, <see cref="OnClickOfCancelEditingLocation"/>, and <see cref="OnClickOfDelete"/> to notify the parent component of updates.</para>
        /// </remarks>
        [Parameter, Required]
        public EventCallback<List<ItemLocation>> OnChangeOfLocations { get; set; }

        /// <summary>
        /// Internal list of item locations used for managing state within the component.
        /// </summary>
        /// <remarks>
        /// <para><b>What is this param:</b> This is a private field that holds the internal state of item locations.</para>
        /// <para><b>What is use of this param:</b> It is used to manage and track changes to the item locations within the component.</para>
        /// <para><b>Where it is being used:</b> It is used in methods like <see cref="InitializeLocationList"/>, <see cref="OnClickOfSave"/>, and <see cref="OnClickOfDelete"/> to manage the internal state of item locations.</para>
        /// </remarks>
        private List<ItemLocation> _itemLocations = [];

        /// <summary>
        /// Gets the CSS style for the price and quantity header text based on the edit mode state.
        /// </summary>
        /// <param name="isInEditMode">
        /// <para><b>What is this param:</b> This parameter is a boolean flag indicating whether the component is in edit mode.</para>
        /// <para><b>What is use of this param:</b> It is used to dynamically add a CSS class to the header text when the component is in edit mode.</para>
        /// <para><b>Where it is being used:</b> It is used in the UI rendering logic to determine the appropriate CSS style for the price and quantity header text.</para>
        /// </param>
        /// <returns>A string representing the CSS classes to be applied to the header text.</returns>
        private string GetPriceAndQuantityHeaderTextStyle(bool isInEditMode) => new CssBuilder("font-14-weight-700")
            .AddClass("required", isInEditMode)
            .ToString();

        protected override void OnParametersSet()
        {
            base.OnParametersSet();
            InitializeLocationList();
        }

        /// <summary>
        /// Initializes the internal list of item locations based on the provided `ItemLocationsList`.
        /// </summary>
        /// <remarks>
        /// <para><b>What is use of this method:</b> This method ensures that the internal `_itemLocations` list is populated with unique item locations from the `ItemLocationsList` parameter.</para>
        /// <para><b>From where it is being called:</b> It is called from the `OnParametersSet` lifecycle method to initialize the internal state of the component.</para>
        /// </remarks>
        private void InitializeLocationList() 
        {
            if (!ItemLocationsList.IsNullOrEmpty())
            {
                foreach (var location in ItemLocationsList)
                {
                    var locExist = _itemLocations.FirstOrDefault(l => l.LocationId.Equals(location.LocationId)) != null;
                    if (!locExist)
                    {
                        _itemLocations.Add(new ItemLocation
                        {
                            LocationId = location.LocationId,
                            Name = location.Name,
                            Price = location.Price,
                            TrackInventory = location.TrackInventory,
                            Quantity = location.Quantity,
                            ReorderPoint = location.ReorderPoint
                        });
                    }
                }
            }
        }

        /// <summary>
        /// Formats the price of an item location into a currency string.
        /// </summary>
        /// <param name="price">The price of the item location.</param>
        /// <returns>A string representing the formatted price in currency format, or a dash if the price is null.</returns>
        /// <remarks>
        /// <para><b>What is use of this method:</b> This method converts the price of an item location into a user-friendly currency string.</para>
        /// <para><b>From where it is being called:</b> It is used in the UI rendering logic to display the price of an item location.</para>
        /// </remarks>
        private string GetPriceOfItemForLocation(decimal? price)
        {
            var culture = System.Globalization.CultureInfo.GetCultureInfo("en-US");
            return price?.ToString("C", culture) ?? Strings.Dash;
        }

        /// <summary>
        /// Retrieves the quantity or reorder point data for an item location.
        /// </summary>
        /// <param name="itemLocation">The item location object.</param>
        /// <param name="isForQuantity">A boolean flag indicating whether to retrieve the quantity (true) or reorder point (false).</param>
        /// <returns>A string representing the quantity or reorder point, or a dash if inventory tracking is disabled.</returns>
        /// <remarks>
        /// <para><b>What is use of this method:</b> This method provides the quantity or reorder point data for an item location based on its inventory tracking status.</para>
        /// <para><b>From where it is being called:</b> It is used in the UI rendering logic to display the quantity or reorder point of an item location.</para>
        /// </remarks>
        private string GetQuantityAndReorderPointData(ItemLocation itemLocation, bool isForQuantity)
        {
            if (itemLocation.TrackInventory)
            {
                if (isForQuantity)
                {
                    return itemLocation.Quantity != null ? (itemLocation.Quantity.ToString()) ?? Strings.ZeroString : Strings.ZeroString;
                }
                else
                {
                    return itemLocation.ReorderPoint != null ? (itemLocation.ReorderPoint.ToString()) ?? Strings.ZeroString : Strings.ZeroString;
                }
            }
            else
            {
                return Strings.Dash;
            }
        }

        /// <summary>
        /// Copies properties from one `ItemLocation` object to another.
        /// </summary>
        /// <param name="from">The source `ItemLocation` object.</param>
        /// <param name="to">The target `ItemLocation` object.</param>
        /// <remarks>
        /// <para><b>What is use of this method:</b> This method ensures that all relevant properties are copied from one `ItemLocation` object to another.</para>
        /// <para><b>From where it is being called:</b> It is used in methods like `OnClickOfSave` and `OnClickOfCancelEditingLocation` to synchronize item location data.</para>
        /// </remarks>
        private void CopyProperties(ItemLocation from, ItemLocation to)
        {
            if (from == null || to == null) return;
            to.LocationId = from.LocationId;
            to.Name = from.Name;
            to.Price = from.Price;
            to.TrackInventory = from.TrackInventory;
            to.Quantity = from.TrackInventory ? (from.Quantity ?? 0) : null;
            to.ReorderPoint = from.TrackInventory ? (from.ReorderPoint ?? 0) : null;
        }

        /// <summary>
        /// Updates the `TrackInventory` property of an item location when its value changes.
        /// </summary>
        /// <param name="newValue">The new value for the `TrackInventory` property.</param>
        /// <param name="itemLocation">The item location object being updated.</param>
        /// <remarks>
        /// <para><b>What is use of this method:</b> This method updates the `TrackInventory` property of an item location when it is in edit mode.</para>
        /// <para><b>From where it is being called:</b> It is triggered by UI events when the `TrackInventory` checkbox is toggled.</para>
        /// </remarks>
        private void OnChangeOfTrackInventoryChange(bool newValue, ItemLocation itemLocation)
        {
            if (itemLocation.IsEditModeActive)
            {
                itemLocation.TrackInventory = newValue;
            }
        }

        private void OnLoseFocusFromPriceField(FocusEventArgs args, ItemLocation itemLocation)
        {
            //kept this method to override the inbuild behavior which hides the validation on focus lose.
        }

        /// <summary>
        /// Saves the changes made to an item location and updates the state.
        /// </summary>
        /// <param name="itemLocation">The item location object being saved.</param>
        /// <remarks>
        /// <para><b>What is use of this method:</b> This method validates the item location data, saves the changes, and notifies the parent component of the updates.</para>
        /// <para><b>From where it is being called:</b> It is triggered by the save button click event in the UI.</para>
        /// </remarks>
        private async void OnClickOfSave(ItemLocation itemLocation)
        {
            var itemUtility = await ItemUtility.GetInstance(itemLocation);
            itemLocation.ErrorMsgForPrice = itemUtility?.ValidatePrice() ?? string.Empty;
            itemLocation.ErrorMsgForTotalQuantity = itemUtility?.ValidateQuantity() ?? string.Empty;

            bool hasError = !string.IsNullOrEmpty(itemLocation.ErrorMsgForPrice) || !string.IsNullOrEmpty(itemLocation.ErrorMsgForTotalQuantity);
            if (hasError)
            {
                return;
            }

            itemLocation.IsEditModeActive = false;
            await InvokeAsync(StateHasChanged);
            int index = _itemLocations.FindIndex(loc => loc.LocationId == itemLocation.LocationId);
            if (index >= 0)
            {
                CopyProperties(from: itemLocation, to: ItemLocationsList[index]);
                CopyProperties(from: itemLocation, to: _itemLocations[index]);
            }
            await OnChangeOfLocations.InvokeAsync(ItemLocationsList);
        }

        /// <summary>
        /// Cancels the editing mode for an item location and reverts changes.
        /// </summary>
        /// <param name="itemLocation">The item location object being edited.</param>
        /// <remarks>
        /// <para><b>What is use of this method:</b> This method cancels the editing mode for an item location and restores its original state.</para>
        /// <para><b>From where it is being called:</b> It is triggered by the cancel button click event in the UI.</para>
        /// </remarks>
        private void OnClickOfCancelEditingLocation(ItemLocation itemLocation)
        {
            itemLocation.IsEditModeActive = false;
            InvokeAsync(StateHasChanged);

            int oldIndex = _itemLocations.FindIndex(loc => loc.LocationId == itemLocation.LocationId);
            if (oldIndex >= 0)
            {
                var oldLocation = _itemLocations[oldIndex];

                int index = ItemLocationsList.FindIndex(loc => loc.LocationId == itemLocation.LocationId);
                if (index >= 0)
                {
                    CopyProperties(from: _itemLocations[oldIndex], to: ItemLocationsList[index]);
                }
            }
            OnChangeOfLocations.InvokeAsync(ItemLocationsList);
        }

        /// <summary>
        /// Deletes an item location from the list and notifies the parent component.
        /// </summary>
        /// <param name="itemLocation">The item location object to be deleted.</param>
        /// <remarks>
        /// <para><b>What is use of this method:</b> This method removes an item location from the internal and external lists and notifies the parent component of the change.</para>
        /// <para><b>From where it is being called:</b> It is triggered by the delete button click event in the UI.</para>
        /// </remarks>
        private async void OnClickOfDelete(ItemLocation itemLocation)
        {
            bool result = await OnClickOfDeleteLocation.Invoke(itemLocation);
            if (result)
            {
                _itemLocations.RemoveAt(_itemLocations.FindIndex(loc => loc.LocationId.Equals(itemLocation.LocationId)));
                ItemLocationsList.RemoveAt(ItemLocationsList.FindIndex(loc => loc.LocationId.Equals(itemLocation.LocationId)));
                await OnChangeOfLocations.InvokeAsync(_itemLocations);
            }
        }
    }
}
