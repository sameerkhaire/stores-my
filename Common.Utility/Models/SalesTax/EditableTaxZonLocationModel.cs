using StoreInterface.Models.TaxZone;


namespace Common.Utility.Models.SalesTax
{
    /// <summary>
    /// Represents an editable tax zone location model, including edit mode state and validation error messages.
    /// </summary>
    public class EditableTaxZoneLocationModel : IEquatable<EditableTaxZoneLocationModel>
    {
        /// <summary>
        /// Gets or sets the underlying tax location data that will be sent to the API.
        /// </summary>
        public TaxLocationModel TaxLocationModel { get; set; } = new();

        /// <summary>
        /// Gets or sets a value indicating whether the model is deleted.
        /// </summary>
        public bool IsDeleted { get; set; } = false;

        /// <summary>
        /// Gets or sets a value indicating whether the model is in edit mode.
        /// </summary>
        public bool IsInEditMode { get; set; } = false;

        #region UI helper properties

        /// <summary>
        /// Display name of the country (bound to the Country autocomplete).
        /// </summary>
        public string CountryDisplayName { get; set; } = string.Empty;

        /// <summary>
        /// Display name of the state (bound to the State autocomplete).
        /// </summary>
        public string StateDisplayName { get; set; } = string.Empty;

        /// <summary>
        /// Comma-separated zip codes input string used in the UI.
        /// </summary>
        public string ZipCodesInput { get; set; } = string.Empty;

        #endregion

        #region Validation error messages

        /// <summary>
        /// Error text for the country field.
        /// </summary>
        public string CountryErrorText { get; set; } = string.Empty;

        /// <summary>
        /// Error text for the state field. (Currently optional, reserved for future rules.)
        /// </summary>
        public string StateErrorText { get; set; } = string.Empty;

        /// <summary>
        /// Error text for the zip code field.
        /// </summary>
        public string ZipCodeErrorText { get; set; } = string.Empty;

        /// <summary>
        /// Error text for duplicate location mapping (same Country+State+Zip).
        /// </summary>
        public string DuplicateErrorText { get; set; } = string.Empty;

        #endregion

        /// <summary>
        /// Toggles the edit mode state.
        /// </summary>
        public void ToggleEditMode()
        {
            IsInEditMode = !IsInEditMode;
        }

        /// <summary>
        /// Clears all error text properties for the location model.
        /// </summary>
        public void ClearErrors()
        {
            CountryErrorText = string.Empty;
            StateErrorText = string.Empty;
            ZipCodeErrorText = string.Empty;
            DuplicateErrorText = string.Empty;
        }

        /// <summary>
        /// Determines whether the specified <see cref="EditableTaxZoneLocationModel"/> is equal to the current instance.
        /// </summary>
        /// <param name="other">The other <see cref="EditableTaxZoneLocationModel"/> to compare with.</param>
        /// <returns><c>true</c> if the specified object is equal to the current instance; otherwise, <c>false</c>.</returns>
        public bool Equals(EditableTaxZoneLocationModel? other)
        {
            if (other is null)
                return false;

            return
                string.Equals(TaxLocationModel?.CountryCode, other.TaxLocationModel?.CountryCode, StringComparison.OrdinalIgnoreCase) &&
                string.Equals(
                    TaxLocationModel?.States?.FirstOrDefault()?.Abbreviation ?? string.Empty,
                    other.TaxLocationModel?.States?.FirstOrDefault()?.Abbreviation ?? string.Empty,
                    StringComparison.OrdinalIgnoreCase) &&
                string.Equals(ZipCodesInput, other.ZipCodesInput, StringComparison.Ordinal) &&
                IsDeleted == other.IsDeleted &&
                IsInEditMode == other.IsInEditMode;
        }

        public override bool Equals(object? obj)
        {
            return Equals(obj as EditableTaxZoneLocationModel);
        }

        public override int GetHashCode()
        {
            var country = TaxLocationModel?.CountryCode ?? string.Empty;
            var state = TaxLocationModel?.States?.FirstOrDefault()?.Abbreviation ?? string.Empty;
            return HashCode.Combine(country, state, ZipCodesInput, IsDeleted, IsInEditMode);
        }
    }
}
