using StoreInterface.Models.TaxZone;


namespace Common.Utility.Models.SalesTax
{
    public class EditableTaxRateModel
    {
        public TaxRateModel TaxRateModel { get; set; } = new TaxRateModel();

        /// <summary>
        /// Display name of the selected tax class (TaxClassModel.Name).
        /// Used for the autocomplete and to map back to TaxClassId.
        /// </summary>
        public string SelectedTaxClassName { get; set; } = string.Empty;

        /// <summary>
        /// Raw input for the rate percentage (e.g. "10", "7.25").
        /// Parsed into TaxRateModel.RatePercent on validation.
        /// </summary>
        public string RatePercentInput { get; set; } = string.Empty;

        /// <summary>
        /// Indicates whether the row is in edit mode (inline edit in the table).
        /// </summary>
        public bool IsInEditMode { get; set; }

        /// <summary>
        /// Soft delete flag. Deleted rows are hidden and skipped when saving.
        /// </summary>
        public bool IsDeleted { get; set; }

        /// <summary>
        /// Error messages for UI.
        /// </summary>
        public string TaxClassErrorText { get; set; } = string.Empty;
        public string RatePercentErrorText { get; set; } = string.Empty;
        public string DuplicateErrorText { get; set; } = string.Empty;

        public void ClearErrors()
        {
            TaxClassErrorText = string.Empty;
            RatePercentErrorText = string.Empty;
            DuplicateErrorText = string.Empty;
        }
    }
}
