
namespace Common.Utility.Models.Tenant
{
    /// <summary>
    /// Represents general information about a tenant, including status, name, subdomain, and description.
    /// Also contains error text properties for validation feedback.
    /// </summary>
    public class GeneralInfoModel
    {
        /// <summary>
        /// Gets or sets a value indicating whether the tenant is active.
        /// </summary>
        public bool Active { get; set; }

        /// <summary>
        /// Gets or sets the name of the tenant.
        /// </summary>
        public string Name { get; set; } = string.Empty;

        /// <summary>
        /// Gets or sets the unique identifier for the tenant.
        /// </summary>
        public string TenantId { get; set; } = string.Empty;

        /// <summary>
        /// Gets or sets the subdomain associated with the tenant.
        /// </summary>
        public string SubDomain { get; set; } = string.Empty;

        /// <summary>
        /// Gets or sets the description of the tenant.
        /// </summary>
        public string Description { get; set; } = string.Empty;

        /// <summary>
        /// Gets or sets the error text for the Name property.
        /// </summary>
        public string NameErrorText { get; set; } = string.Empty;

        /// <summary>
        /// Gets or sets the error text for the SubDomain property.
        /// </summary>
        public string SubDomainErrorText { get; set; } = string.Empty;

        /// <summary>
        /// Gets or sets the error text for the Description property.
        /// </summary>
        public string DescriptionErrorText { get; set; } = string.Empty;

        /// <summary>
        /// Gets or sets the bool for copy sample data toggle.
        /// </summary>
        public bool CopySampleTenantData { get; set; } = false;

        /// <summary>
        /// Clears all error text properties.
        /// </summary>
        public void ClearErrors()
        {
            NameErrorText = string.Empty;
            SubDomainErrorText = string.Empty;
            DescriptionErrorText = string.Empty;
        }
    }
}
