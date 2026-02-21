using Common.Utility.Models.Inventory.Item;
using FluentValidation.Results;
using StoresUI.Shared.Utils;
using StoresUI.Shared.Validator.Item;

namespace StoreUI.Pages.Pages.InventoryFeature.Items
{
    public class ItemUtility
    {
        /// <summary>
        /// Represents the validation result of the ItemLocation object.
        /// </summary>
        /// <remarks>
        /// This field holds the result of the validation process performed on the ItemLocation object.
        /// It is used to determine if the provided ItemLocation data meets the criteria defined in the AddItemLocationFormValidator.
        /// The validation result is utilized in methods like <see cref="ValidateLocation"/>, <see cref="ValidatePrice"/>, and <see cref="ValidateQuantity"/>
        /// to retrieve specific error messages for the respective properties of the ItemLocation object.
        /// </remarks>
        private readonly ValidationResult? _validationResult;

        private ItemUtility(ValidationResult? validationResult)
        {
            _validationResult = validationResult;
        }

        /// <summary>
        /// Creates an instance of the ItemUtility class after validating the provided ItemLocation object.
        /// This method is called to ensure that the ItemLocation object meets the validation criteria defined in the AddItemLocationFormValidator.
        /// </summary>
        /// <param name="itemLocation">The ItemLocation object to be validated.</param>
        /// <returns>An instance of the ItemUtility class containing the validation result.</returns>
        public static async Task<ItemUtility> GetInstance(ItemLocation itemLocation)
        {
            var validator = new AddItemLocationFormValidator();
            var validationResult = await validator.ValidateAsync(itemLocation);
            return new ItemUtility(validationResult);
        }

        /// <summary>
        /// Validates the location name of the ItemLocation object.
        /// This method is used to retrieve the validation error message, if any, for the "Name" property of the ItemLocation object.
        /// It is called internally within the ItemUtility class to ensure the location name meets the validation criteria.
        /// </summary>
        /// <returns>A string containing the validation error message for the "Name" property, or null if there are no errors.</returns>
        public string? ValidateLocation()
            => _validationResult?.GetErrorForProperty(nameof(ItemLocation.Name));

        /// <summary>
        /// Validates the price of the ItemLocation object.
        /// This method is used to retrieve the validation error message, if any, for the "Price" property of the ItemLocation object.
        /// It is called internally within the ItemUtility class to ensure the price meets the validation criteria.
        /// </summary>
        /// <returns>A string containing the validation error message for the "Price" property, or null if there are no errors.</returns>
        public string? ValidatePrice()
            => _validationResult?.GetErrorForProperty(nameof(ItemLocation.Price));

        /// <summary>
        /// Validates the quantity of the ItemLocation object.
        /// This method is used to retrieve the validation error message, if any, for the "Quantity" property of the ItemLocation object.
        /// It is called internally within the ItemUtility class to ensure the quantity meets the validation criteria.
        /// </summary>
        /// <returns>A string containing the validation error message for the "Quantity" property, or null if there are no errors.</returns>
        public string? ValidateQuantity()
            => _validationResult?.GetErrorForProperty(nameof(ItemLocation.Quantity)); 
    }
}
