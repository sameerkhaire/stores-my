using System.ComponentModel.DataAnnotations;
using System.Text.RegularExpressions;
using Common.Utility.Models.Inventory.Item;
using Microsoft.AspNetCore.Components;
using Microsoft.AspNetCore.Components.Web;
using MudBlazor.Utilities;
using Nextended.Core.Extensions;
using StoreInterface.Models.Location;
using StoresUI.Shared.Resources;

namespace StoreUI.Pages.Pages.InventoryFeature.Items.AddItemLayoutComponents
{
    public partial class AddItemLocationFieldsComponent
    {
        /// <summary>
        /// Gets or sets the list of available locations.
        /// </summary>
        /// <remarks>
        /// <para>What is this param: This parameter represents a list of locations that can be selected by the user.</para>
        /// <para>What is use of this param: It is used to populate the dropdown or selection list for locations in the UI.</para>
        /// <para>Where it is being used: It is used in the component to display available locations and allow the user to select one or more locations.</para>
        /// </remarks>
        [Parameter, Required]
        public List<LocationModel> LocationsList { get; set; } = [];

        /// <summary>
        /// Gets or sets a value indicating whether the component is in read-only mode.
        /// </summary>
        /// <remarks>
        /// <para>What is this param: This parameter determines if the fields in the component are editable or read-only.</para>
        /// <para>What is use of this param: It is used to control the editability of the component's fields.</para>
        /// <para>Where it is being used: It is used throughout the component to conditionally disable input fields and actions.</para>
        /// </remarks>
        [Parameter, Required]
        public bool IsReadOnly { get; set; } = false;

        /// <summary>
        /// Event callback triggered when the "Add" button is clicked.
        /// </summary>
        /// <remarks>
        /// <para>What is this param: This parameter is an event callback that passes a list of newly added item locations.</para>
        /// <para>What is use of this param: It is used to notify the parent component about the addition of new item locations.</para>
        /// <para>Where it is being used: It is invoked in the <c>OnClickOfAddLocation</c> method after validation and processing.</para>
        /// </remarks>
        [Parameter, Required]
        public EventCallback<List<ItemLocation>> OnClickOfAdd { get; set; }

        /// <summary>
        /// Gets or sets the list of selected locations.
        /// </summary>
        /// <remarks>
        /// <para>What is this param: This parameter represents the list of locations selected by the user.</para>
        /// <para>What is use of this param: It is used to store and manage the locations chosen by the user for further processing.</para>
        /// <para>Where it is being used: It is used in the component to track the user's selected locations and to generate item location details.</para>
        /// </remarks>
        public List<LocationModel> SelectedLocationsList { get; set; } = [];

        /// <summary>
        /// Gets the function to display the name of a location.
        /// </summary>
        /// <remarks>
        /// <para>What is this param: This parameter is a function that takes a <see cref="LocationModel"/> and returns its name as a string.</para>
        /// <para>What is use of this param: It is used to define how the location name is displayed in the UI, such as in dropdowns or lists.</para>
        /// <para>Where it is being used: It is used in the component to format and display the name of each location in the selection list.</para>
        /// </remarks>
        public Func<LocationModel, string> LocationDisplayFunc => value => value.Name.ToString();

        /// <summary>
        /// Gets or sets the error message for the price field.
        /// </summary>
        /// <remarks>
        /// <para>What is this param: This parameter represents the error message related to the price field.</para>
        /// <para>What is use of this param: It is used to display validation errors for the price input field in the UI.</para>
        /// <para>Where it is being used: It is used in the component to show error messages when the price input is invalid.</para>
        /// </remarks>
        private string ErrorMsgForPrice = string.Empty;

        /// <summary>
        /// Gets or sets the error message for the location field.
        /// </summary>
        /// <remarks>
        /// <para>What is this param: This parameter represents the error message related to the location field.</para>
        /// <para>What is use of this param: It is used to display validation errors for the location selection in the UI.</para>
        /// <para>Where it is being used: It is used in the component to show error messages when the selected location is invalid.</para>
        /// </remarks>
        private string ErrorMsgForLocation = string.Empty;

        /// <summary>
        /// Gets or sets the error message for the total quantity field.
        /// </summary>
        /// <remarks>
        /// <para>What is this param: This parameter represents the error message related to the total quantity field.</para>
        /// <para>What is use of this param: It is used to display validation errors for the total quantity input field in the UI.</para>
        /// <para>Where it is being used: It is used in the component to show error messages when the total quantity input is invalid.</para>
        /// </remarks>
        private string ErrorMsgForTotalQuantity = string.Empty;

        /// <summary>
        /// Gets or sets the price of the item.
        /// </summary>
        /// <remarks>
        /// <para>What is this param: This parameter represents the price of the item being added or edited.</para>
        /// <para>What is use of this param: It is used to store and validate the price input provided by the user.</para>
        /// <para>Where it is being used: It is used in the component to display, validate, and process the price of the item.</para>
        /// </remarks>
        private string price = string.Empty;
        public string Price
        {
            get => price;
            set
            {
                if (Regex.IsMatch(value, AppStrings.AllowedSignedPricePatternWithoutHyphen) || value.IsNullOrEmpty())
                {
                    price = value;
                }
            }
        }

        /// <summary>
        /// Gets or sets a value indicating whether inventory tracking is enabled.
        /// </summary>
        /// <remarks>
        /// <para>What is this param: This parameter determines if inventory tracking is enabled for the item.</para>
        /// <para>What is use of this param: It is used to control whether the total quantity and reorder point fields are displayed and validated.</para>
        /// <para>Where it is being used: It is used throughout the component to conditionally enable or disable inventory tracking-related fields and validations.</para>
        /// </remarks>
        private bool isTrackingInventory = false;
        public bool IsTrackingInventory
        {
            get => isTrackingInventory;
            set
            {
                isTrackingInventory = value;
                if (!isTrackingInventory)
                {
                    ErrorMsgForTotalQuantity = string.Empty;
                }
            }
        }

        /// <summary>
        /// Gets or sets the total quantity of the item.
        /// </summary>
        /// <remarks>
        /// <para>What is this param: This parameter represents the total quantity of the item being added or edited.</para>
        /// <para>What is use of this param: It is used to store and validate the total quantity input provided by the user.</para>
        /// <para>Where it is being used: It is used in the component to display, validate, and process the total quantity of the item when inventory tracking is enabled.</para>
        /// </remarks>
        private int? TotalQuantity { get; set; } = null;

        /// <summary>
        /// Gets or sets the reorder point for the item.
        /// </summary>
        /// <remarks>
        /// <para>What is this param: This parameter represents the reorder point for the item being added or edited.</para>
        /// <para>What is use of this param: It is used to store and validate the reorder point input provided by the user.</para>
        /// <para>Where it is being used: It is used in the component to display, validate, and process the reorder point of the item when inventory tracking is enabled.</para>
        /// </remarks>
        private int? ReorderPoint { get; set; } = null;

        /// <summary>
        /// Gets the CSS style for the outline card.
        /// </summary>
        /// <remarks>
        /// <para>What is this param: This parameter represents the CSS style applied to the outline card in the UI.</para>
        /// <para>What is use of this param: It is used to define the visual appearance of the outline card component.</para>
        /// <para>Where it is being used: It is used in the component to apply consistent styling to the outline card element.</para>
        /// </remarks>
        private string OutlineCardStyle = new CssBuilder("pa-4")
            .AddClass("higher-gray-background")
            .ToString();

        /// <summary>
        /// Gets the CSS class for the total quantity and reorder point labels.
        /// </summary>
        /// <param name="isRequired">Indicates whether the label is required.</param>
        /// <remarks>
        /// <para>What is this param: This parameter determines the CSS class applied to the labels for total quantity and reorder point.</para>
        /// <para>What is use of this param: It is used to dynamically add the "required" class to the label when the field is mandatory.</para>
        /// <para>Where it is being used: It is used in the component to style the labels for total quantity and reorder point fields based on their requirement status.</para>
        /// </remarks>
        private string TotalQuantityReOrderPointLabelClass(bool isRequired) => new CssBuilder()
            .AddClass("font-14-weight-700")
            .AddClass("required", isRequired && IsTrackingInventory)
            .ToString();

        /// <summary>
        /// Handles the focus lost event for the price input field.
        /// <para><b>What is use of this method:</b></para>
        /// This method validates and formats the price input when the user moves focus away from the price field.
        /// <para><b>From where it is being called:</b></para>
        /// It is called automatically by the framework when the focus is lost from the price input field.
        /// </summary>
        /// <param name="args">The focus event arguments.</param>
        private void OnFocusLostForPrice(FocusEventArgs args)
        {
            decimal parsedPriceValue = default;
            bool isParsePossible = decimal.TryParse(Price, out parsedPriceValue);

            if (!isParsePossible)
            {
                Price = string.Empty;
            }
            else
            {
                parsedPriceValue = decimal.Parse(Price);
                parsedPriceValue = Math.Round(parsedPriceValue, 2, MidpointRounding.AwayFromZero);
                Price = parsedPriceValue.ToString("F2");
            }
        }

        /// <summary>
        /// Handles the "Add Location" button click event.
        /// <para><b>What is use of this method:</b></para>
        /// This method validates the input fields, processes the selected locations, and triggers the event callback to notify the parent component about the newly added locations.
        /// <para><b>From where it is being called:</b></para>
        /// It is called when the user clicks the "Add Location" button in the UI.
        /// </summary>
        private async void OnClickOfAddLocation()
        {
            var itemLocation = GetItemLocationDetail();
            var itemUtility = await ItemUtility.GetInstance(itemLocation);

            ErrorMsgForLocation = itemUtility?.ValidateLocation() ?? string.Empty;
            ErrorMsgForPrice = itemUtility?.ValidatePrice() ?? string.Empty;
            if (IsTrackingInventory)
            {
                ErrorMsgForTotalQuantity = itemUtility?.ValidateQuantity() ?? string.Empty;
            }

            if (IsThereAnyValidationError())
            {
                return;
            }

            List<ItemLocation> newlyAddedLocations = GetNewlyAddedLocations();

            ClearFormFields();
            await OnClickOfAdd.InvokeAsync(newlyAddedLocations);
            await InvokeAsync(StateHasChanged);
        }

        /// <summary>
        /// Updates the list of selected locations.
        /// <para><b>What is use of this method:</b></para>
        /// This method updates the internal state of the component with the newly selected locations and triggers a UI refresh.
        /// <para><b>From where it is being called:</b></para>
        /// It is called when the user selects or changes the locations in the dropdown or selection list.
        /// </summary>
        /// <param name="list">The list of newly selected locations.</param>
        private void OnChangeOfSelectedLocations(List<LocationModel> list)
        {
            SelectedLocationsList = list;
            InvokeAsync(StateHasChanged);
        }

        /// <summary>
        /// Retrieves the details of the item location based on the current input values.
        /// <para><b>What is use of this method:</b></para>
        /// This method creates and returns an instance of the `ItemLocation` class populated with the current input values.
        /// <para><b>From where it is being called:</b></para>
        /// It is called internally within the component, such as in the `OnClickOfAddLocation` method.
        /// </summary>
        /// <returns>An instance of the `ItemLocation` class containing the current input values.</returns>
        private ItemLocation GetItemLocationDetail()
        {
            var itemLocation = new ItemLocation();
            itemLocation.LocationId = SelectedLocationsList.IsNullOrEmpty() ? string.Empty : SelectedLocationsList[0].LocationId;
            itemLocation.Name = SelectedLocationsList.IsNullOrEmpty() ? string.Empty : SelectedLocationsList[0].Name;
            itemLocation.TrackInventory = IsTrackingInventory;
            itemLocation.Price = Price.IsNullOrEmpty() ? null : decimal.Parse(Price);
            itemLocation.Quantity = IsTrackingInventory ? TotalQuantity : null;
            itemLocation.ReorderPoint = IsTrackingInventory ? (ReorderPoint ?? 0) : null;
            return itemLocation;
        }

        /// <summary>
        /// Checks if there are any validation errors in the input fields.
        /// <para><b>What is use of this method:</b></para>
        /// This method determines whether any validation errors exist for the location, price, or total quantity fields.
        /// <para><b>From where it is being called:</b></para>
        /// It is called internally within the component, such as in the `OnClickOfAddLocation` method.
        /// </summary>
        /// <returns>A boolean value indicating whether any validation errors exist.</returns>
        private bool IsThereAnyValidationError()
            => !ErrorMsgForLocation.IsNullOrEmpty() ||
              !ErrorMsgForPrice.IsNullOrEmpty() ||
              !ErrorMsgForTotalQuantity.IsNullOrEmpty();

        /// <summary>
        /// Retrieves the list of newly added item locations based on the selected locations.
        /// <para><b>What is use of this method:</b></para>
        /// This method creates and returns a list of `ItemLocation` instances based on the currently selected locations and input values.
        /// <para><b>From where it is being called:</b></para>
        /// It is called internally within the component, such as in the `OnClickOfAddLocation` method.
        /// </summary>
        /// <returns>A list of `ItemLocation` instances representing the newly added locations.</returns>
        private List<ItemLocation> GetNewlyAddedLocations()
        {
            var newlyAddedLocations = new List<ItemLocation>();
            foreach (var location in SelectedLocationsList)
            {
                var itemLocation = new ItemLocation
                {
                    LocationId = location.LocationId,
                    Name = location.Name,
                    TrackInventory = IsTrackingInventory,
                    Price = Price.IsNullOrEmpty() ? null : decimal.Parse(Price),
                    Quantity = IsTrackingInventory ? TotalQuantity : null,
                    ReorderPoint = IsTrackingInventory ? (ReorderPoint ?? 0) : null
                };
                newlyAddedLocations.Add(itemLocation);
            }
            return newlyAddedLocations;
        }

        /// <summary>
        /// Clears the form fields and resets the component state.
        /// <para><b>What is use of this method:</b></para>
        /// This method resets all input fields and internal state variables to their default values.
        /// <para><b>From where it is being called:</b></para>
        /// It is called internally within the component, such as in the `OnClickOfAddLocation` method.
        /// </summary>
        private void ClearFormFields()
        {
            SelectedLocationsList.Clear();
            Price = string.Empty;
            TotalQuantity = null;
            ReorderPoint = null;
            IsTrackingInventory = false;
        }
    }
}