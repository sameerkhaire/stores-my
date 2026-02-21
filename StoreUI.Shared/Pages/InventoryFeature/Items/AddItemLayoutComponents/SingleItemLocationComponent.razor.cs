using System.ComponentModel.DataAnnotations;
using Common.Utility.Models.Inventory.Item;
using Microsoft.AspNetCore.Components;
using Nextended.Core.Extensions;
using StoreInterface.Models.Location;

namespace StoreUI.Pages.Pages.InventoryFeature.Items.AddItemLayoutComponents
{
    public partial class SingleItemLocationComponent
    {
        /// <summary>
        /// A list of available locations.
        /// </summary>
        /// <remarks>
        /// <para><b>What is this parameter:</b> This parameter represents a collection of <see cref="LocationModel"/> objects, each defining a location's details.</para>
        /// <para><b>Use of this parameter:</b> It is used to populate the available locations that can be selected or displayed in the component.</para>
        /// <para><b>Where it is being used:</b> This parameter is used within the component to render location-related data and provide options for location selection.</para>
        /// </remarks>
        [Parameter, Required]
        public List<LocationModel> LocationModelList { get; set; } = [];

        /// <summary>
        /// Indicates whether the component is in read-only mode.
        /// </summary>
        /// <remarks>
        /// <para><b>What is this parameter:</b> This parameter is a boolean flag that determines if the component should be rendered in a read-only state.</para>
        /// <para><b>Use of this parameter:</b> It is used to control whether the user can interact with or modify the component's data.</para>
        /// <para><b>Where it is being used:</b> This parameter is used to toggle the interactive elements of the component, such as input fields or buttons.</para>
        /// </remarks>
        [Parameter, Required]
        public bool IsReadOnly { get; set; } = false;

        /// <summary>
        /// A list of item locations.
        /// </summary>
        /// <remarks>
        /// <para><b>What is this parameter:</b> This parameter represents a collection of <see cref="ItemLocation"/> objects, each defining the details of an item's location.</para>
        /// <para><b>Use of this parameter:</b> It is used to manage and display the locations associated with a specific item.</para>
        /// <para><b>Where it is being used:</b> This parameter is used within the component to render and manipulate item location data.</para>
        /// </remarks>
        [Parameter, Required]
        public List<ItemLocation> ItemLocationList { get; set; } = [];

        /// <summary>
        /// Event callback triggered when the item location list changes.
        /// </summary>
        /// <remarks>
        /// <para><b>What is this parameter:</b> This parameter is an event callback that notifies the parent component when the <see cref="ItemLocationList"/> is updated.</para>
        /// <para><b>Use of this parameter:</b> It is used to propagate changes in the item location list to the parent component.</para>
        /// <para><b>Where it is being used:</b> This parameter is invoked in the <see cref="OnChangeOfLocations"/> method to notify the parent component of updates.</para>
        /// </remarks>
        [Parameter, Required]
        public EventCallback<List<ItemLocation>> OnChangeOfLocation { get; set; }

        /// <summary>
        /// Function to handle the deletion of an item location.
        /// </summary>
        /// <remarks>
        /// <para><b>What is this parameter:</b> This parameter is a delegate function that takes an <see cref="ItemLocation"/> as input and returns a <see cref="Task{Boolean}"/> indicating the success of the deletion.</para>
        /// <para><b>Use of this parameter:</b> It is used to handle the logic for deleting an item location when triggered by the user.</para>
        /// <para><b>Where it is being used:</b> This parameter is invoked when the user clicks the delete action for an item location.</para>
        /// </remarks>
        [Parameter, Required]
        public Func<ItemLocation, Task<bool>> OnClickOfDeleteLocation { get; set; }

        /// <summary>
        /// Adds a list of item locations to the existing item location list and triggers an update event.
        /// </summary>
        /// <param name="itemLocations">The list of item locations to be added.</param>
        /// <remarks>
        /// <para><b>What is the use of this method:</b> This method is used to append new item locations to the current list and notify the parent component about the changes.</para>
        /// <para><b>From where it is being called:</b> This method is called within the component when a user action triggers the addition of new item locations.</para>
        /// </remarks>
        private void OnClickOfAddLocation(List<ItemLocation> itemLocations)
        {
            if (ItemLocationList.IsNullOrEmpty())
            {
                ItemLocationList = [];
            }
            ItemLocationList.AddRange(itemLocations);
            OnChangeOfLocations(ItemLocationList);
            InvokeAsync(StateHasChanged);
        }

        /// <summary>
        /// Invokes the event callback to notify the parent component about changes in the item location list.
        /// </summary>
        /// <param name="itemLocations">The updated list of item locations.</param>
        /// <remarks>
        /// <para><b>What is the use of this method:</b> This method is used to propagate the updated item location list to the parent component.</para>
        /// <para><b>From where it is being called:</b> This method is called internally by the <see cref="OnClickOfAddLocation"/> method after updating the item location list.</para>
        /// </remarks>
        private void OnChangeOfLocations(List<ItemLocation> itemLocations)
        {
            OnChangeOfLocation.InvokeAsync(itemLocations);
        }
    }
}
