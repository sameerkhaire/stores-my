using StoreInterface.Enums;
using StoreInterface.Models.Common;
using StoreInterface.Models.License;

namespace Common.Utility.Models.Tenant
{
    /// <summary>
    /// Represents an editable license information model, 
    /// providing edit mode state and a string-based count property for UI binding.
    /// </summary>
    public class EditableLicenseInfoModel
    {
        /// <summary>
        /// Gets or sets the license information.
        /// </summary>
        public LicenseModel License { get; set; } = new LicenseModel { LicenseCode = LicenseCode.Default, Name = string.Empty, HasCount = true, Description = string.Empty };

        /// <summary>
        /// Gets or sets a value indicating whether the model is in edit mode.
        /// </summary>
        public bool IsInEditMode { get; set; } = false;

        private string _count = string.Empty;

        /// <summary>
        /// Gets or sets the license count as a string for UI binding.
        /// </summary>
        public string Count
        {
            get
            {
                if (string.IsNullOrEmpty(_count))
                {
                    _count = License.HasCount ? "0" : "1";
                }
                return _count;
            }
            set
            {
                if (int.TryParse(value, out int countValue))
                {
                    _count = value;
                }
                else
                {
                    // Default to old value if parsing fails
                }
            }
        }

        public bool Active { get; set; } = true;

        /// <summary>
        /// Toggles the edit mode state.
        /// </summary>
        public void ToggleEditMode()
        {
            IsInEditMode = !IsInEditMode;
        }
    }
}
