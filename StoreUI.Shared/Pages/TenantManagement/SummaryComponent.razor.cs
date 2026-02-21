using Common.Utility.Models.Tenant;
using Microsoft.AspNetCore.Components;
using MudBlazor.Utilities;
using Nextended.Core.Extensions;
using StoreApi;
using StoreData.Data.Core;
using StoreInterface.Enums;
using StoreInterface.Models.License;
using StoreInterface.Models.Tenant;
using StoresUI.Shared.Resources;
using StoresUI.Shared.Utils;
using StoreUI.Pages.Components.Common;
using StoreUI.Pages.Extensions;
using StoreUI.Pages.Pages.Transaction;
using System.Collections.Generic;
using System.ComponentModel.DataAnnotations;

namespace StoreUI.Pages.Pages.TenantManagement;

/// <summary>
/// Represents the different sections available in the tenant summary view.
/// </summary>
public enum TenantSection
{
    /// <summary>
    /// General tenant information section.
    /// </summary>
    General,
    /// <summary>
    /// Tenant address information section.
    /// </summary>
    Address,
    /// <summary>
    /// Tenant contact information section.
    /// </summary>
    Contact,
    /// <summary>
    /// Tenant license information section.
    /// </summary>
    License,
    /// <summary>
    /// Tenant settings section.
    /// </summary>
    Settings,
    /// <summary>
    /// Tenant merchant information section.
    /// </summary>
    Merchat,
    /// <summary>
    /// Tenant payment information section.
    /// </summary>
    Payment,
}

/// <summary>
/// A Blazor component that displays a summary of tenant information, including general, address, contact, license, settings, merchant, and payment sections.
/// </summary>
public partial class SummaryComponent
{
    /// <summary>
    /// Stores mappings between license codes and their display names for use in the tenant summary component.
    /// </summary>
    private readonly Dictionary<string, string> _licenseCodeMappings = new();

    /// <summary>
    /// Gets or sets a value indicating whether the summary component is rendered from a dialog context.
    /// </summary>
    [Parameter]
    public bool FromDialog { get; set; }

    /// <summary>
    /// Gets or sets the tenant model to display in the summary.
    /// </summary>
    [Parameter, Required]
    public TenantModel Tenant { get; set; } = new TenantModel();

    /// <summary>
    /// Provides formatting functionality for payment method types in the tenant summary component.
    /// </summary>
    private readonly FormatPaymentMethodType _paymentMethodTypeFormatter = new();

    private List<PaymentMethodType> _paymentMethods = new();
    /// <summary>
    /// Gets the list of available payment methods (CreditCard, Cash, Check).
    /// </summary>
    public List<PaymentMethodType> PaymentMethods
    {
        get
        {
            if (_paymentMethods.Count == 0)
            {
                _paymentMethods = Enum.GetValues(typeof(PaymentMethodType)).Cast<PaymentMethodType>()
                    .Where(p => p == PaymentMethodType.CreditCard || p == PaymentMethodType.Cash || p == PaymentMethodType.Check)
                    .ToList();
            }
            return _paymentMethods;
        }
    }

    /// <summary>
    /// Gets or sets the list of license models associated with the tenant.
    /// </summary>
    [Parameter] public List<LicenseModel> Licenses { get; set; } = new();

    /// <summary>
    /// Gets or sets the list of editable tenant merchant models associated with the tenant.
    /// </summary>
    [Parameter]
    public List<EditableTenantMerchantModel> TenantMerchants { get; set; } = new();

    private List<TenantSection> _firstColumnInfoSections = new();

    /// <summary>
    /// Gets the list of tenant sections to display in the first column of the summary.
    /// </summary>
    public List<TenantSection> FirstColumnInfoSections
    {
        get
        {
            if (_firstColumnInfoSections.Count == 0)
            {
                _firstColumnInfoSections.AddRange([TenantSection.General, TenantSection.Address, TenantSection.Payment]);
            }
            return _firstColumnInfoSections;
        }
    }

    private List<TenantSection> _secondColumnInfoSections = new();

    /// <summary>
    /// Gets the list of tenant sections to display in the second column of the summary.
    /// </summary>
    public List<TenantSection> SecondColumnInfoSections
    {
        get
        {
            if (_secondColumnInfoSections.Count == 0)
            {
                _secondColumnInfoSections.AddRange([TenantSection.Settings, TenantSection.License, TenantSection.Merchat, TenantSection.Contact]);
            }
            return _secondColumnInfoSections;
        }
    }

    private List<SectionItem> _generalInfoSection = new();

    /// <summary>
    /// Gets the list of section items representing general tenant information.
    /// </summary>
    public List<SectionItem> GeneralInfoSection
    {
        get
        {
            if (_generalInfoSection.Count == 0)
            {
                _generalInfoSection.Add(new SectionItem { Label = Strings.Name, Value = Tenant.Name.OrDefault() });
                _generalInfoSection.Add(new SectionItem { Label = Strings.Subdomain, Value = Tenant.SubDomain.OrDefault() });
                _generalInfoSection.Add(new SectionItem { Label = Strings.Description, Value = Tenant.Description.OrDefault() });
                _generalInfoSection.Add(new SectionItem { Label = Strings.Status, Value = Tenant.Active ? Strings.Active : Strings.InActive });
            }
            return _generalInfoSection;
        }
    }

    private List<SectionItem> _addressInfoSection = new();

    /// <summary>
    /// Gets the list of section items representing tenant address information.
    /// </summary>
    public List<SectionItem> AddressInfoSection
    {
        get
        {
            if (_addressInfoSection.Count == 0)
            {
                var tenantAddress = Tenant.ContactInfo.Addresses?.FirstOrDefault() ?? new();
                _addressInfoSection.Add(new SectionItem { Label = Strings.FirstName, Value = tenantAddress.FirstName.OrDefault() });
                _addressInfoSection.Add(new SectionItem { Label = Strings.LastName, Value = tenantAddress.LastName.OrDefault() });
                _addressInfoSection.Add(new SectionItem { Label = Strings.CompanyName, Value = tenantAddress.CompanyName.OrDefault() });
                _addressInfoSection.Add(new SectionItem { Label = Strings.Country, Value = tenantAddress.Country.OrDefault() });
                _addressInfoSection.Add(new SectionItem { Label = Strings.AddressLine1, Value = tenantAddress.Address1.OrDefault() });
                _addressInfoSection.Add(new SectionItem { Label = Strings.AddressLine2, Value = tenantAddress.Address2.OrDefault() });
                _addressInfoSection.Add(new SectionItem { Label = Strings.City, Value = tenantAddress.City.OrDefault() });
                _addressInfoSection.Add(new SectionItem { Label = Strings.State, Value = tenantAddress.State.OrDefault() });
                _addressInfoSection.Add(new SectionItem { Label = Strings.PostalCode, Value = tenantAddress.PostalCode.OrDefault() });
            }
            return _addressInfoSection;
        }
    }

    private List<SectionItem> _contactInfoSection = new();

    /// <summary>
    /// Gets the list of section items representing tenant contact information.
    /// </summary>
    public List<SectionItem> ContactInfoSection
    {
        get
        {
            if (_contactInfoSection.Count == 0)
            {
                var contactInfo = new TenantContactInfoModel(Tenant.ContactInfo);
                _contactInfoSection.Add(new SectionItem { Label = Strings.PrimaryEmail, Value = contactInfo.PrimaryEmail.OrDefault() });
                _contactInfoSection.Add(new SectionItem { Label = Strings.PrimaryPhoneNumber, Value = contactInfo.PrimaryPhoneNumber.OrDefault() });
                _contactInfoSection.Add(new SectionItem
                {
                    Label = Strings.AlternateEmails,
                    Value = (contactInfo.AlternateEmail != null && contactInfo.AlternateEmail.Any()
                        ? string.Join(Environment.NewLine, contactInfo.AlternateEmail)
                        : string.Empty).OrDefault()
                });
                _contactInfoSection.Add(new SectionItem
                {
                    Label = Strings.AlternatePhoneNumbers,
                    Value = (contactInfo.AlternatePhoneNumbers != null && contactInfo.AlternatePhoneNumbers.Any()
                        ? string.Join(Environment.NewLine, contactInfo.AlternatePhoneNumbers)
                        : string.Empty).OrDefault()
                });
            }
            return _contactInfoSection;
        }
    }

    private List<SectionItem> _settingsInfoSection = new();

    /// <summary>
    /// Gets the list of section items representing tenant settings information.
    /// </summary>
    public List<SectionItem> SettingsInfoSection
    {
        get
        {
            if (_settingsInfoSection.Count == 0)
            {
                var tenantConfig = Tenant.Config;
                var ssoSource = tenantConfig.SsoSources?.FirstOrDefault() ?? new SsoSourceModel();
                _settingsInfoSection.Add(new SectionItem { Label = Strings.Currency, Value = tenantConfig.CurrencySymbol });
                _settingsInfoSection.Add(new SectionItem { Label = Strings.Timezone, Value = tenantConfig.Timezone });
                _settingsInfoSection.Add(new SectionItem { Label = Strings.WebTimeout, Value = tenantConfig.WebTimeout == 0 ? string.Empty.OrDefault() : Strings.NSeconds.FormatWith(tenantConfig.WebTimeout) });
                _settingsInfoSection.Add(new SectionItem { Label = Strings.TerminalTimeout, Value = tenantConfig.TerminalTimeout == 0 ? string.Empty.OrDefault() : Strings.NSeconds.FormatWith(tenantConfig.TerminalTimeout) });
                //_settingsInfoSection.Add(new SectionItem { Label = "{0} ({1})".FormatWith(Strings.SSOSourceName, Tenant.Config.Sso.ToString()), Value = ssoSource.Name.OrDefault() });
                //_settingsInfoSection.Add(new SectionItem { Label = Strings.SSOSourceHint, Value = ssoSource.Hint.OrDefault() });
                _settingsInfoSection.Add(new SectionItem { Label = Strings.AutoCloseDrawerTime, Value = tenantConfig.AutoClose ? tenantConfig.AutoCloseTime.ToString().OrDefault() : string.Empty.OrDefault() });
            }
            return _settingsInfoSection;
        }
    }

    private List<SectionItems<string>> _paymentMethodsSectionItems = new();

    /// <summary>
    /// Gets the list of section items representing tenant payment methods information.
    /// </summary>
    public List<SectionItems<string>> PaymentMethodsSectionItems
    {
        get
        {
            if (_settingsInfoSection.Count == 0)
            {
                var paymentMethods = Utilities.ExtractMatchingSources(Tenant.Config.PaymentMethods, PaymentMethods);
                _paymentMethodsSectionItems.Add(new SectionItems<string>
                {
                    Values = [.. paymentMethods.Select(pm => _paymentMethodTypeFormatter.Format(pm)?.ToString() ?? string.Empty)],
                    Label = Strings.SelectedPaymentMethods,
                });
            }
            return _paymentMethodsSectionItems;
        }
    }
    private List<SectionItems<string>> _paymentInfoSectionItemsForDonation = new();

    /// <summary>
    /// Gets the list of section items representing tenant payment methods information.
    /// </summary>
    public List<SectionItems<string>> PaymentInfoSectionItemsForDonation
    {
        get
        {
            if (_paymentInfoSectionItemsForDonation.Count == 0 && Tenant.Config.CheckoutFeatures != null)
            {
                var data = ExtractTipOrDonationSelectedResources(Tenant.Config, CheckoutFeature.AllowDonation);
                //    (Tenant.Config.CheckoutFeatures, out var tipList, out var donationList);
                _paymentInfoSectionItemsForDonation.Add(new SectionItems<string>
                {
                    Values = data,
                    Label = Strings.ShowAddDonationFor,
                });
            }
            return _paymentInfoSectionItemsForDonation;
        }
    }
    private List<SectionItems<string>> _paymentInfoSectionItemsForTip = new();

    /// <summary>
    /// Gets the list of section items representing tenant payment methods information.
    /// </summary>
    public List<SectionItems<string>> PaymentInfoSectionItemsForTip
    {
        get
        {
            if (_paymentInfoSectionItemsForTip.Count == 0 && Tenant.Config.CheckoutFeatures!=null)
            {
                var data = ExtractTipOrDonationSelectedResources(Tenant.Config, CheckoutFeature.AllowTip);
                _paymentInfoSectionItemsForTip.Add(new SectionItems<string>
                {
                    Values = data,
                    Label = Strings.ShowAddTipFor,
                });
                //ExtractSelectedCheckoutFeatures(Tenant.Config.CheckoutFeatures, out var tipList, out var donationList);
                //_paymentInfoSectionItemsTip.Add(new SectionItems<string>
                //{
                //    Values = tipList,
                //    Label = Strings.ShowAddTipFor,
                //});
            }
            return _paymentInfoSectionItemsForTip;
        }
    }


    private List<SectionItem> _paymentInfoSectionItemAllowAndShowChange = new();
    /// <summary>
    /// Gets the list of section items representing tenant payment configuration information.
    /// </summary>
    /// <remarks>
    /// This property returns a list containing a single <see cref="SectionItem"/> that displays whether the tenant allows change,
    /// using localized text for "Yes" or "No" based on the <c>Tenant.Config.AllowChange</c> value.
    /// The list is initialized only once and cached for subsequent accesses.
    /// </remarks>
    public List<SectionItem> PaymentInfoSectionItemAllowAndShowChange
    {
        get
        {
            if (_paymentInfoSectionItemAllowAndShowChange.Count == 0)
            {
                _paymentInfoSectionItemAllowAndShowChange.Add(new SectionItem { Label = Strings.AllowChange, Value = Tenant.Config.AllowChange ? Strings.YesText : Strings.NoText });
                _paymentInfoSectionItemAllowAndShowChange.Add(new SectionItem { Label = Strings.ShowChangeDue, Value = Tenant.Config.AllowChange && Tenant.Config.ShowChange ? Strings.YesText : Strings.NoText });
            }
            return _paymentInfoSectionItemAllowAndShowChange;
        }
    }

    private List<SectionItems<string>> _authMethodsInfoSection = new();

    /// <summary>
    /// Gets the list of section items representing tenant two-factor authentication methods information.
    /// </summary>
    public List<SectionItems<string>> AuthMethodsInfoSection
    {
        get
        {
            if (_authMethodsInfoSection.Count == 0)
            {
                var authMethods = Tenant.Config.TwoFactorAuthSources.Split(",").ToList();
                _authMethodsInfoSection.Add(new SectionItems<string>
                {
                    Values = authMethods,
                    Label = "{0} ({1})".FormatWith(Strings.TwoFactorAuthenticationMethods, Tenant.Config.TwoFactorAuth.ToString()),
                });
            }
            return _authMethodsInfoSection;
        }
    }

    /// <summary>
    /// Handles parameter changes for the component, fetching license data if not already present and updating license code mappings.
    /// </summary>
    protected override async Task OnParametersSetAsync()
    {
        if (Licenses.Count == 0)
        {
            // Fetch all licenses if none are provided
            var licensesResponse = await TerminalData.DataApi.LicenseGetAll();
            if (licensesResponse.IsSuccess && licensesResponse.Data != null)
            {
                Licenses.Clear();
                Licenses.AddRange(licensesResponse.Data);
                UpdateLicenseCodeMappings();
            }
        }
        else
        {
            // Update license code mappings if licenses are already present
            UpdateLicenseCodeMappings();
        }
        _ = base.OnParametersSetAsync();
    }

    /// <summary>
    /// Updates the internal dictionary mapping license codes to their display names and triggers a UI refresh.
    /// </summary>
    private void UpdateLicenseCodeMappings()
    {
        _licenseCodeMappings.Clear();
        _licenseCodeMappings.AddRange(Licenses.ToDictionary(x => x.LicenseCode.ToString(), x => x.Name));
        _ = InvokeAsync(StateHasChanged);
    }

    /// <summary>
    /// Gets the CSS class string for the container, adding horizontal padding if not rendered from a dialog.
    /// </summary>
    public string ContainerCSS => new CssBuilder().AddClass("horizotal-padding", !FromDialog).ToString();

    /// <summary>
    /// Retrieves the display name for a given license code from the internal mappings.
    /// </summary>
    /// <param name="licenseCode">The license code to look up.</param>
    /// <returns>The display name if found; otherwise, an empty string.</returns>
    private string GetLicenseName(LicenseCode licenseCode)
    {
        if (_licenseCodeMappings.TryGetValue(licenseCode.ToString(), out var displayName))
        {
            return displayName;
        }

        // fallback if not mapped from server
        return string.Empty.OrDefault();
    }

    /// <summary>
    /// Extracts the list of payment method types that have a specific checkout feature (such as AllowTip or AllowDonation) enabled for a tenant.
    /// This method is used to determine which payment methods are associated with a given feature in the tenant's configuration.
    /// It is called from the <c>SetExistingOrDefaultInfo</c> method to populate the selected payment methods for tip and donation features in the UI.
    /// </summary>
    /// <param name="config">The tenant configuration model containing the checkout features mapping.</param>
    /// <param name="feature">The checkout feature (e.g., AllowTip or AllowDonation) to filter payment methods by.</param>
    /// <returns>A list of <see cref="PaymentMethodType"/> values that have the specified feature enabled.</returns>
    private static List<string> ExtractTipOrDonationSelectedResources(TenantConfigModel config, CheckoutFeature feature)
    {
        if (config.CheckoutFeatures.IsNullOrEmpty())
        {
            return new();
        }
        var paymentMethodsWithProvidedFeature = config.CheckoutFeatures?
            .Where(kvp => kvp.Value != null && kvp.Value.Contains(feature))
            .Select(kvp => kvp.Key.ToString())
            .ToList();
        return paymentMethodsWithProvidedFeature ?? new();
    }
}
