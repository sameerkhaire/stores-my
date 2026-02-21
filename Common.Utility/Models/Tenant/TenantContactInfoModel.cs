using StoreInterface.Models.Common;

namespace Common.Utility.Models.Tenant
{
    /// <summary>
    /// Represents the contact information for a tenant, including primary and alternate emails and phone numbers,
    /// as well as error text properties for validation feedback.
    /// </summary>
    public class TenantContactInfoModel
    {
        /// <summary>
        /// Gets or sets the primary email address for the tenant.
        /// </summary>
        public string PrimaryEmail { get; set; } = string.Empty;

        /// <summary>
        /// Gets or sets the list of alternate email addresses for the tenant.
        /// </summary>
        public List<string> AlternateEmail { get; set; } = new();

        /// <summary>
        /// Gets or sets the primary phone number for the tenant.
        /// </summary>
        public string PrimaryPhoneNumber { get; set; } = string.Empty;

        /// <summary>
        /// Gets or sets the list of alternate phone numbers for the tenant.
        /// </summary>
        public List<string> AlternatePhoneNumbers { get; set; } = new();

        /// <summary>
        /// Gets or sets the error text associated with the primary email address.
        /// </summary>
        public string PrimaryEmailErrorText { get; set; } = string.Empty;

        /// <summary>
        /// Gets or sets the error text associated with the alternate email addresses.
        /// </summary>
        public string AlternateEmailErrorText { get; set; } = string.Empty;

        /// <summary>
        /// Gets or sets the error text associated with the primary phone number.
        /// </summary>
        public string PrimaryPhoneNumberErrorText { get; set; } = string.Empty;

        /// <summary>
        /// Gets or sets the error text associated with the alternate phone numbers.
        /// </summary>
        public string AlternatePhoneNumbersErrorText { get; set; } = string.Empty;

        public TenantContactInfoModel()
        {

        }

        public TenantContactInfoModel(ContactInfoModel contactInfo)
        {
            PrimaryEmail = contactInfo.Email;
            AlternateEmail = contactInfo.AltEmail ?? new();
            var phoneNumbers = contactInfo.PhoneNumbers ?? new();
            if (phoneNumbers.Any())
            {
                PrimaryPhoneNumber = (phoneNumbers.FirstOrDefault() ?? new()).Number;
                var remainingPhoneNumbers = phoneNumbers.Skip(1);

                if (remainingPhoneNumbers.Any())
                {
                    AlternatePhoneNumbers.AddRange(remainingPhoneNumbers.Select(p => p.Number));
                }
            }
        }

        /// <summary>
        /// Clears all error text properties.
        /// </summary>
        public void ClearErrors()
        {
            PrimaryEmailErrorText = string.Empty;
            AlternateEmailErrorText = string.Empty;
            PrimaryPhoneNumberErrorText = string.Empty;
            AlternatePhoneNumbersErrorText = string.Empty;
        }
    }
}
