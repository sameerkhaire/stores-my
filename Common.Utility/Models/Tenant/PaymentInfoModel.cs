using StoreInterface.Enums;

namespace Common.Utility.Models.Tenant
{
    /// <summary>
    /// Represents payment information about a tenant, including status, name, subdomain, and description.
    /// Also contains error text properties for validation feedback.
    /// </summary>
    public class PaymentInfoModel
    {
        /// <summary>
        /// Indicates whether changes to the payment information are allowed.
        /// </summary>
        /// <remarks>
        /// - This parameter determines if the user is permitted to modify payment-related selections in the UI.
        /// - It is used to enable or disable editing controls within the PaymentInfoComponent, such as dropdowns or buttons for payment method selection.
        /// - It is referenced in the component's markup and logic to control the interactivity of payment method selection elements.
        /// </remarks>
        public bool AllowChange { get; set; }

        public bool ShowChangeDue { get; set; }

        /// <summary>
        /// Indicates whether the option to change payment information should be displayed in the UI.
        /// </summary>
        /// <remarks>
        /// - This parameter determines if the UI should show the option (such as a button or link) to change payment-related selections.
        /// - It is used to control the visibility of change controls within the PaymentInfoComponent, allowing the UI to conditionally display elements for modifying payment methods.
        /// - It is referenced in the component's markup and logic to decide whether to render the change option for payment method selection.
        /// </remarks>
        public bool ShowChange { get; set; }

        /// <summary>
        /// List of currently selected payment methods.
        /// </summary>
        public IEnumerable<PaymentMethodType> SelectedPaymentMethods { get; set; } = [];

        /// <summary>
        /// List of payment methods selected for tipping.
        /// Used to determine which payment methods are available for tip transactions.
        /// </summary>
        public List<PaymentMethodType> SelectedPaymentMethodForTip { get; set; } = [];

        /// <summary>
        /// List of payment methods selected for donations.
        /// Used to determine which payment methods are available for donation transactions.
        /// </summary>
        public List<PaymentMethodType> SelectedPaymentMethodForDonation { get; set; } = [];

        /// <summary>
        /// Stores error text related to the selection of payment methods.
        /// Used to provide validation feedback to the user when the selected payment methods are invalid or incomplete.
        /// </summary>
        public string SelectedPaymentMethodsErrorText { get; set; } = string.Empty;

        /// <summary>
        /// Clears all error text properties.
        /// </summary>
        public void ClearErrors()
        {
            SelectedPaymentMethodsErrorText = string.Empty;
        }
    }
}
