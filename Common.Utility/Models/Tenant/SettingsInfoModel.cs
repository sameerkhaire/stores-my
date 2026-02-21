using StoreInterface.Enums;
using StoreInterface.Models.Info;
using StoreInterface.Models.Tenant;

namespace Common.Utility.Models.Tenant
{
    /// <summary>
    /// Represents the settings information for a tenant, including authentication, timeouts, and currency.
    /// </summary>
    public class SettingsInfoModel
    {
        /// <summary>
        /// Gets or sets the currency symbol used by the tenant.
        /// </summary>
        public string CurrencySymbol { get; set; } = "$";

        /// <summary>
        /// Gets or sets the timezone information for the tenant.
        /// </summary>
        public TimezoneModel? Timezone { get; set; }

        /// <summary>
        /// Gets or sets a value indicating whether auto-close is enabled.
        /// </summary>
        public bool AutoClose { get; set; } = true;

        /// <summary>
        /// Gets or sets the auto-close time as a <see cref="TimeSpan"/>.
        /// </summary>
        public TimeSpan? AutoCloseTime { get; set; } = new(00, 00, 00);

        /// <summary>
        /// Gets or sets the terminal timeout value (in seconds) as a string.
        /// </summary>
        public string TerminalTimeout { get; set; } = 1800.ToString();

        /// <summary>
        /// Gets or sets the two-factor authentication setting.
        /// </summary>
        public TwoFactorAuth TwoFactorAuth { get; set; } = TwoFactorAuth.Disabled;

        /// <summary>
        /// Gets or sets the collection of two-factor authentication sources.
        /// </summary>
        public IEnumerable<string> TwoFactorAuthSources { get; set; } = new List<string>();

        /// <summary>
        /// Gets or sets the SSO (Single Sign-On) setting.
        /// </summary>
        public SsoSetting Sso { get; set; } = SsoSetting.Disabled;

        /// <summary>
        /// Gets or sets the web timeout value (in seconds) as a string.
        /// </summary>
        public string WebTimeout { get; set; } = 900.ToString();

        /// <summary>
        /// Gets or sets the SSO source model.
        /// </summary>
        public SsoSourceModel SsoSource { get; set; } = new();

        /// <summary>
        /// Gets or sets the error text for terminal timeout validation.
        /// </summary>
        public string TerminalTimeoutErrorText { get; set; } = string.Empty;

        /// <summary>
        /// Gets or sets the error text for web timeout validation.
        /// </summary>
        public string WebTimeoutErrorText { get; set; } = string.Empty;

        /// <summary>
        /// Gets or sets the error text for source name validation.
        /// </summary>
        public string SsoSourceNameErrorText { get; set; } = string.Empty;

        /// <summary>
        /// Gets or sets the error text for source hint validation.
        /// </summary>
        public string SsoSourceHintErrorText { get; set; } = string.Empty;

        /// <summary>
        /// Clears all error text properties.
        /// </summary>
        public void ClearErrors()
        {
            WebTimeoutErrorText = string.Empty;
            SsoSourceNameErrorText = string.Empty;
            SsoSourceHintErrorText = string.Empty;
            TerminalTimeoutErrorText = string.Empty;
        }

        /// <summary>
        /// Sets the settings information from the provided configuration model, authentication methods, and timezone.
        /// </summary>
        /// <param name="configModel">The tenant configuration model.</param>
        /// <param name="authMethods">The list of available two-factor authentication sources.</param>
        /// <param name="timezone">The timezone model to set.</param>
        public void SetInfo(TenantConfigModel configModel, List<string> authMethods, TimezoneModel? timezone)
        {
            Sso = configModel.Sso;
            if (timezone != null)
            {
                Timezone = timezone;
            }
            AutoClose = configModel.AutoClose;
            TwoFactorAuth = configModel.TwoFactorAuth;
            CurrencySymbol = configModel.CurrencySymbol;
            WebTimeout = configModel.WebTimeout.ToString();
            TerminalTimeout = configModel.TerminalTimeout.ToString();
            SsoSource = configModel.SsoSources?.FirstOrDefault() ?? new();
            TwoFactorAuthSources = ExtractMatchingSources(configModel.TwoFactorAuthSources, authMethods);
            // Convert TimeSpan to TimeOnly when setting AutoCloseTime
            if (configModel.AutoCloseTime.HasValue)
            {
                AutoCloseTime = configModel.AutoCloseTime?.ToTimeSpan();
            }
            else
            {
                AutoCloseTime = new(00, 00, 00);
            }
        }

        /// <summary>
        /// Extracts the matching two-factor authentication sources from a CSV string and a list of available sources.
        /// </summary>
        /// <param name="csv">A comma-separated string of two-factor authentication sources.</param>
        /// <param name="sourceList">The list of available two-factor authentication sources.</param>
        /// <returns>A list of matching <see cref="TwoFactorAuthSources"/>.</returns>
        public static List<string> ExtractMatchingSources(string csv, List<string> sourceList)
        {
            if (string.IsNullOrWhiteSpace(csv) || sourceList == null || sourceList.Count == 0)
                return new List<string>();

            var csvSources = csv
                .Split(',', StringSplitOptions.RemoveEmptyEntries | StringSplitOptions.TrimEntries)
                .ToList();

            return sourceList.Intersect(csvSources).ToList();
        }
    }
}
