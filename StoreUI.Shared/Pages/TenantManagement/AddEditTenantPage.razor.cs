using Common.Utility.Models.Tenant;
using EmbeddedApiInterface.Service;
using Microsoft.AspNetCore.Components;
using MudBlazor;
using MudBlazor.Utilities;
using Nextended.Core.Extensions;
using StoreApi;
using StoreInterface.Enums;
using StoreInterface.Models.Common;
using StoreInterface.Models.Info;
using StoreInterface.Models.License;
using StoreInterface.Models.Tenant;
using StoresUI.Shared.Resources;
using StoresUI.Shared.Utils;
using StoreUI.Pages.Components.Stepper;
using StoreUI.Pages.Navigation;
using StoreUI.Pages.Pages.Base;
using StoreUI.Pages.Pages.CommonComponents;

namespace StoreUI.Pages.Pages.TenantManagement;

/// <summary>
/// Page for adding or editing a tenant, including stepper navigation and tenant creation logic.
/// Handles initialization, step changes, review, creation, and cancellation.
/// </summary>
public partial class AddEditTenantPage : AuthPageBase
{
    /// <summary>
    /// Gets or sets the tenant ID from the query string.
    /// </summary>
    [Parameter]
    public string TenantId { get; set; } = string.Empty;

    /// <summary>
    /// Gets or sets the page title.
    /// </summary>
    public string PageTitle { get; set; } = string.Empty;

    /// <summary>
    /// Gets or sets the tenant model being edited or created.
    /// </summary>
    public TenantModel Tenant { get; set; } = new()
    {
        ContactInfo = new(),
    };

    /// <summary>
    /// Gets or sets the selected country for the tenant address.
    /// </summary>
    public CountryModel? SelectedCountry { get; set; }

    /// <summary>
    /// Gets or sets the selected state for the tenant address.
    /// </summary>
    public StateModel? SelectedState { get; set; }

    /// <summary>
    /// Gets the list of available countries.
    /// </summary>
    public List<CountryModel> Countries { get; set; } = new();

    /// <summary>
    /// Gets or sets the list of available licenses for the tenant.
    /// This property is populated by the <see cref="FetchLicenses"/> method during page initialization.
    /// It is used to display and select licenses in the tenant management UI.
    /// </summary>
    public List<LicenseModel> Licenses { get; set; } = new();

    /// <summary>
    /// Gets the list of available timezones.
    /// </summary>
    public List<TimezoneModel> Timezones { get; set; } = new();

    private int _activeStepIndex;
    /// <summary>
    /// Gets or sets the active step index for the stepper.
    /// </summary>
    public int ActiveStepIndex
    {
        get { return _activeStepIndex; }
        set
        {
            if (_activeStepIndex != value)
            {
                _activeStepIndex = value;
                OnStepChanged();
            }
        }
    }

    #region Component References

    /// <summary>
    /// Reference to the stepper component used for tenant configuration steps.
    /// </summary>
    public StoreStepper? ConfigStepper { get; set; }

    private GeneralInfoComponent? GenaralInfoComponent;
    private ContactInfoComponent? ContactInfoComponent;
    private AddressInfoComponent? AddressInfoComponent;
    private LicensingInfoComponent? LicensingInfoComponent;
    private SettingsInfoComponent? SettingsInfoComponent;
    private MerchantInfoComponent? MerchantInfoComponent;
    private PaymentInfoComponent? PaymentInfoComponent;

    #endregion

    #region UI-ValidationProperties

    /// <summary>
    /// Gets the general info model for validation and data binding.
    /// </summary>
    public GeneralInfoModel GeneralInfo { get; set; } = new();

    /// <summary>
    /// Gets the contact info model for validation and data binding.
    /// </summary>
    public TenantContactInfoModel ContactInfo { get; set; } = new();

    /// <summary>
    /// Gets or sets the tenant address model.
    /// </summary>
    public AddressModel TenantAddress { get; set; } = new();

    /// <summary>
    /// Gets the settings info model for validation and data binding.
    /// </summary>
    public SettingsInfoModel SettingsInfo { get; set; } = new();

    /// <summary>
    /// Gets the editable licenses for the tenant.
    /// </summary>
    public List<EditableLicenseInfoModel> EditableLicenses { get; set; } = new();

    /// <summary>
    /// Gets the editable tenant merchants for the tenant.
    /// </summary>
    public List<EditableTenantMerchantModel> EditableTenantMerchants { get; set; } = new();

    //DO NOT REMOVE THIS PARAM : This param is for the edit flor for the merchants and used in phase 2 feature.
    private List<EditableTenantMerchantModel> OldTenantMerchants { get; set; } = new();

    public PaymentInfoModel PaymentInfo { get; set; } = new();

    private List<SsoSetting> _ssoSettings = new();

    /// <summary>
    /// Gets the list of available SSO settings.
    /// </summary>
    public List<SsoSetting> SsoSettings
    {
        get
        {
            if (_ssoSettings.Count == 0)
            {
                _ssoSettings = Enum.GetValues(typeof(SsoSetting)).Cast<SsoSetting>().ToList();
            }
            return _ssoSettings;
        }
    }

    private List<string> _authMethods = new();

    /// <summary>
    /// Gets the list of available two-factor authentication sources.
    /// </summary>
    public List<string> AuthMethods
    {
        get
        {
            if (_authMethods.Count == 0)
            {
                _authMethods = [.. Enum
                    .GetValues(typeof(TwoFactorAuthSources))
                    .Cast<TwoFactorAuthSources>()
                    .Select(authSource => authSource.ToString())];
            }
            return _authMethods;
        }
    }

    private List<TwoFactorAuth> _twoFactorAuthModes = new();

    /// <summary>
    /// Gets the list of available two-factor authentication modes.
    /// </summary>
    [Obsolete]
    public List<TwoFactorAuth> TwoFactorAuthModes
    {
        get
        {
            if (_twoFactorAuthModes.Count == 0)
            {
                _twoFactorAuthModes = [.. Enum.GetValues(typeof(TwoFactorAuth)).Cast<TwoFactorAuth>()
                    .Where(mode => mode != TwoFactorAuth.Optional)];
            }
            return _twoFactorAuthModes;
        }
    }

    private List<PaymentMethodType> _paymentMethods = new();

    private readonly string DefaultCountryCode = "US";
    private readonly string DefaultTimezoneId = "Eastern Standard Time";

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
    #endregion

    /// <summary>
    /// Called when the page is initialized and the user is authenticated.
    /// Sets the app bar title and triggers loading state.
    /// </summary>
    protected override async Task OnAuthenticatedInitializedAsync()
    {
        if (MainLayout != null)
        {
            MainLayout.AppBarTitle = Strings.AddTenant;
        }

        try
        {
            SetLoading();
            await FetchLicenses();
            await FetchTimezones();
            await FetchCountryCodes();
            if (string.IsNullOrEmpty(TenantId))
            {
                PageTitle = Strings.AddTenant;
            }
            else
            {
                PageTitle = Strings.EditTenant;
                await FetchTenantInfo();
            }
            SetExistingOrDefaultInfo();
        }
        catch (Exception ex)
        {
            // Log exception details to the console for debugging.
            Console.WriteLine(ex.ToString());
        }
        finally
        {
            SetLoading(false);
            await InvokeAsync(StateHasChanged);
        }
    }

    /// <summary>
    /// Fetches tenant information from the API if editing an existing tenant.
    /// </summary>
    private async Task FetchTenantInfo()
    {
        var responseWrapper = await TerminalData.DataApi.TenantGet(new() { TenantId = TenantId });
        if (responseWrapper.IsSuccess && responseWrapper.Data != null)
        {
            Tenant = responseWrapper.Data;
        }
        else
        {
            var errorMessage = responseWrapper?.Error?.Message;
            if (string.IsNullOrEmpty(errorMessage))
            {
                errorMessage = Strings.UnknownError;
            }
            _ = ShowDialog(Strings.Error, errorMessage, false, Strings.Ok, null);
        }
    }

    /// <summary>
    /// Asynchronously fetches all licenses from the data API and populates the <see cref="Licenses"/> list.
    /// </summary>
    /// <remarks>
    /// This method calls <c>TerminalData.DataApi.LicenseGetAll()</c>. On a successful response with non-null
    /// data the returned licenses are appended to the component's <see cref="Licenses"/> collection.
    /// If the API call fails or returns no data, an error dialog is shown with the API-provided message
    /// or a fallback <see cref="Strings.UnknownError"/> message.
    /// </remarks>
    /// <returns>A <see cref="Task"/> that completes once the operation and any dialog display finish.</returns>
    private async Task FetchLicenses()
    {
        var responseWrapper = await TerminalData.DataApi.LicenseGetAll();
        if (responseWrapper.IsSuccess && responseWrapper.Data != null)
        {
            Licenses.AddRange(responseWrapper.Data);
        }
        else
        {
            var errorMessage = responseWrapper?.Error?.Message;
            if (string.IsNullOrEmpty(errorMessage))
            {
                errorMessage = Strings.UnknownError;
            }
            _ = ShowDialog(Strings.Error, errorMessage, false, Strings.Ok, null);
        }
    }

    /// <summary>
    /// Fetches merchant information for the tenant.
    /// </summary>
    private async Task FetchMerchantInfo()
    {
        if (string.IsNullOrEmpty(TenantId))
        {
            return;
        }

        var responseWrapper = await TerminalData.DataApi.TenantMerchantSearch(new() { TenantId = TenantId });
        if (responseWrapper.IsSuccess && responseWrapper.Data != null)
        {
            EditableTenantMerchants.Clear();
            EditableTenantMerchants.AddRange(responseWrapper.Data
                .Select(tenantMerchant =>
                {
                    // Ensure TriPosConfig is initialized for all merchants to avoid null reference issues in the UI.
                    tenantMerchant.TriPosConfig ??= new();
                    return new EditableTenantMerchantModel() { TenantMerchant = tenantMerchant };
                }));
        }
        else
        {
            var errorMessage = responseWrapper?.Error?.Message;
            if (string.IsNullOrEmpty(errorMessage))
            {
                errorMessage = Strings.UnknownError;
            }
            _ = ShowDialog(Strings.Error, errorMessage, false, Strings.Ok, null);
        }
    }

    /// <summary>
    /// Fetches the list of country codes from the API.
    /// </summary>
    private async Task FetchCountryCodes()
    {
        var responseWrapper = await TerminalData.DataApi.CountryGet();
        if (responseWrapper.IsSuccess && responseWrapper.Data != null)
        {
            Countries.Clear();
            Countries.AddRange(responseWrapper.Data);
        }
        else
        {
            var errorMessage = responseWrapper?.Error?.Message;
            if (string.IsNullOrEmpty(errorMessage))
            {
                errorMessage = Strings.UnknownError;
            }
            _ = ShowDialog(Strings.Error, errorMessage, false, Strings.Ok, null);
        }
    }

    /// <summary>
    /// Fetches the list of timezones from the API.
    /// </summary>
    private async Task FetchTimezones()
    {
        var responseWrapper = await TerminalData.DataApi.TimezoneGet();
        if (responseWrapper.IsSuccess && responseWrapper.Data != null)
        {
            Timezones.Clear();
            Timezones.AddRange(responseWrapper.Data);
        }
        else
        {
            var errorMessage = responseWrapper?.Error?.Message;
            if (string.IsNullOrEmpty(errorMessage))
            {
                errorMessage = Strings.UnknownError;
            }
            _ = ShowDialog(Strings.Error, errorMessage, false, Strings.Ok, null);
        }
    }

    /// <summary>
    /// Sets the UI models with existing tenant info or default values for a new tenant.
    /// </summary>
    private void SetExistingOrDefaultInfo()
    {
        // Set General Info
        GeneralInfo.Name = Tenant.Name;
        GeneralInfo.Active = Tenant.Active;
        GeneralInfo.TenantId = Tenant.TenantId;
        GeneralInfo.SubDomain = Tenant.SubDomain;
        GeneralInfo.Description = Tenant.Description;

        // Set Address Info
        TenantAddress = Tenant.ContactInfo.Addresses?.FirstOrDefault() ?? new() { Country = DefaultCountryCode };
        SelectedCountry = Countries.FirstOrDefault(c => c.Name == TenantAddress.Country || c.Alpha2 == TenantAddress.Country || c.Alpha3 == TenantAddress.Country);
        // Set Contact Info
        ContactInfo = new TenantContactInfoModel(Tenant.ContactInfo);

        // Set Licensing Info
        EditableLicenses.AddRange(Tenant.Licenses
            .Select(l => new EditableLicenseInfoModel
            {
                Active = l.Active,
                Count = l.Count.ToString(),
                License = Licenses.First(license => license.LicenseCode == l.LicenseCode),
            }));

        // Set Settings Info
        SettingsInfo.SetInfo(Tenant.Config, AuthMethods, Timezones
            .FirstOrDefault(t => t.TimezoneId == Tenant.Config.Timezone || t.TimezoneId == DefaultTimezoneId));

        // Set Merchant Info
        _ = FetchMerchantInfo();

        // Set Payment Info
        PaymentInfo.AllowChange = Tenant.Config.AllowChange;
        PaymentInfo.ShowChangeDue = Tenant.Config.ShowChange;
        PaymentInfo.SelectedPaymentMethods = Utilities.ExtractMatchingSources(Tenant.Config.PaymentMethods, PaymentMethods);
        PaymentInfo.SelectedPaymentMethodForTip = ExtractTipOrDonationSelectedResources(Tenant.Config, CheckoutFeature.AllowTip);
        PaymentInfo.SelectedPaymentMethodForDonation = ExtractTipOrDonationSelectedResources(Tenant.Config, CheckoutFeature.AllowDonation);
    }

    /// <summary>
    /// Invoked when the stepper's active step changes. Triggers a UI refresh.
    /// </summary>
    public void OnStepChanged()
    {
        _ = InvokeAsync(StateHasChanged);
    }

    /// <summary>
    /// Handles the review and creation or update of a tenant.
    /// </summary>
    private async Task OnSave()
    {
        // 1. Validate all the steps before saving the data
        if (!await ValidateActiveStep())
        {
            return;
        }

        // 2. Fill the tenant object with values
        var merchantAccounts = UpdateTenant();

        SetLoading();

        try
        {
            // 3. Check the tenant Creation flow
            ResponseWrapper<TenantModel>? responseWrapper;
            if (string.IsNullOrEmpty(TenantId))
            {
                // 4. Create and Validate the Tenant request object
                var createTenantRequest = new TenantCreateRequest { Tenant = Tenant, MerchantAccounts = merchantAccounts, SetupSampleItems = GeneralInfo.CopySampleTenantData };
                responseWrapper = await TerminalData.DataApi.TenantCreate(createTenantRequest);
            }
            else
            {
                // 4. Update Tenant
                var updateTenantRequest = new TenantUpdateRequest(Tenant);
                responseWrapper = await TerminalData.DataApi.TenantUpdate(updateTenantRequest);
            }

            // 5. Successful API response, navigate to Tenant Listing Page
            if (responseWrapper.IsSuccess)
            {
                _ = OnCancel(false);
            }
            else
            {
                _ = await ShowDialog(Strings.Error, responseWrapper.Error?.Message ?? Strings.Unknown, false, Strings.Ok, null);
            }
        }
        catch (Exception ex)
        {
            Console.WriteLine($"Error while upserting the tenant: {ex}");
        }
        finally
        {
            SetLoading(false);
        }
    }

    /// <summary>
    /// Routes a tenant merchant operation to the appropriate handler method based on the specified action type.
    /// This method provides a centralized entry point for creating, updating, or deleting tenant merchants.
    /// </summary>
    /// <param name="tenantMerchant">The tenant merchant model containing the merchant data to be created, updated, or deleted.</param>
    /// <param name="actionType">The type of action to perform on the tenant merchant (Create, Update, or Delete).</param>
    /// <returns>
    /// A <see cref="Task"/> that represents the asynchronous operation.
    /// The task returns a tuple containing:
    /// - <c>bool</c>: A value indicating whether the operation was successful (<c>true</c>) or failed (<c>false</c>).
    /// - <see cref="TenantMerchantModel"/>: The updated or created tenant merchant returned by the API on success; <c>null</c> on failure or for delete operations.
    /// </returns>
    private Task<(bool, TenantMerchantModel?)> OnUpdateTenantMerchant(TenantMerchantModel tenantMerchant, ActionType actionType) => actionType switch
    {
        ActionType.Create => TenantMerchantCreate(TenantId, tenantMerchant),
        ActionType.Update => TenantMerchantUpdate(tenantMerchant),
        ActionType.Delete => TenantMerchantDelete(tenantMerchant.TenantMerchantId),
        _ => Task.FromResult((false, (TenantMerchantModel?)null)),
    };

    /// <summary>
    /// Updates an existing tenant merchant by sending an update request to the API.
    /// </summary>
    /// <param name="editableTenantMerchant">The editable tenant merchant model containing the merchant data to update.</param>
    /// <returns>
    /// A <see cref="string"/> containing the error message when the update fails; otherwise <c>null</c> on success.
    /// The returned error string will be the validation/message returned by the API or <see cref="Strings.SomethingWentWrong"/> when no specific message is available.
    /// </returns>
    /// <remarks>
    /// This method constructs a <see cref="TenantMerchantUpdateCreateRequest"/> from the provided
    /// <paramref name="editableTenantMerchant"/> and invokes <c>TerminalData.DataApi.TenantMerchantUpdate</c>.
    /// It does not throw for API-level failures but returns their message; however, exceptions thrown by the API client
    /// or network layer may propagate to the caller.
    /// </remarks>
    private Task<(bool, TenantMerchantModel?)> TenantMerchantUpdate(TenantMerchantModel tenantMerchant)
    {
        return IsBusyFor(async () =>
        {
            if (tenantMerchant.Default)
            {
                Tenant.DefaultMerchantKey = tenantMerchant.MerchantKey;

                var updateTenantRequest = new TenantUpdateRequest(Tenant);
                _ = await TerminalData.DataApi.TenantUpdate(updateTenantRequest);
            }

            var responseWrapper = await TerminalData.DataApi.TenantMerchantUpdate(new(tenantMerchant));
            var isSuccess = responseWrapper?.Data != null && responseWrapper.IsSuccess;
            if (!isSuccess)
            {
                _ = ShowDialog(Strings.TitleMerchantError, responseWrapper?.Error?.Message ?? Strings.ErrorMessageMerchantUpdateFailed, false, Strings.Ok, null);
            }
            return (isSuccess, responseWrapper?.Data);
        });
    }

    /// <summary>
    /// Deletes a tenant merchant by tenant merchant identifier.
    /// </summary>
    /// <param name="tenantMerchantId">The identifier of the tenant merchant to delete.</param>
    /// <returns>
    /// A <see cref="string"/> containing the error message when the delete operation fails; otherwise <c>null</c> on success.
    /// The returned error string will be the validation/message returned by the API or <see cref="Strings.SomethingWentWrong"/> when no specific message is available.
    /// </returns>
    /// <remarks>
    /// This method constructs a <see cref="TenantMerchantIdRequest"/> with the provided
    /// <paramref name="tenantMerchantId"/> and invokes <c>TerminalData.DataApi.TenantMerchantDelete</c>.
    /// API client/network exceptions may propagate to the caller.
    /// </remarks>
    private Task<(bool, TenantMerchantModel?)> TenantMerchantDelete(string tenantMerchantId)
    {
        return IsBusyFor(async () =>
        {
            var responseWrapper = await TerminalData.DataApi
                .TenantMerchantDelete(new TenantMerchantIdRequest { TenantMerchantId = tenantMerchantId });
            var isSuccess = responseWrapper?.Data != null && responseWrapper.IsSuccess;
            if (!isSuccess)
            {
                _ = ShowDialog(Strings.TitleMerchantError, responseWrapper?.Error?.Message ?? Strings.ErrorMessageMerchantUpdateFailed, false, Strings.Ok, null);
            }
            return (isSuccess, responseWrapper?.Data);
        });
    }

    /// <summary>
    /// Creates a new tenant merchant for the specified tenant.
    /// </summary>
    /// <param name="tenantId">The tenant identifier under which the merchant will be created.</param>
    /// <param name="editableTenantMerchant">The editable tenant merchant model containing the merchant data to create.</param>
    /// <returns>
    /// A <see cref="string"/> containing the error message when the create operation fails; otherwise <c>null</c> on success.
    /// The returned error string will be the validation/message returned by the API or <see cref="Strings.SomethingWentWrong"/> when no specific message is available.
    /// </returns>
    /// <remarks>
    /// This method wraps the provided <paramref name="editableTenantMerchant"/> into a
    /// <see cref="TenantMerchantUpdateCreateRequest"/>, sets the <paramref name="tenantId"/>, and calls
    /// <c>TerminalData.DataApi.TenantMerchantCreate</c>. Any API client or network exceptions may bubble up to the caller.
    /// </remarks>
    private Task<(bool, TenantMerchantModel?)> TenantMerchantCreate(string tenantId, TenantMerchantModel tenantMerchant)
    {
        if (string.IsNullOrEmpty(tenantId))
            return Task.FromResult((false, (TenantMerchantModel?)null));

        return IsBusyFor(async () =>
        {
            var responseWrapper = await TerminalData.DataApi.TenantMerchantCreate(new(tenantMerchant) { TenantId = tenantId });
            var isSuccess = responseWrapper?.Data != null && responseWrapper.IsSuccess;
            if (!isSuccess)
            {
                _ = ShowDialog(Strings.TitleMerchantError, responseWrapper?.Error?.Message ?? Strings.ErrorMessageMerchantUpdateFailed, false, Strings.Ok, null);
            }
            return (isSuccess, responseWrapper?.Data);
        });
    }

    /// <summary>
    /// Validates the currently active step in the tenant management stepper.
    /// Each step corresponds to a different section of the tenant configuration form.
    /// The method checks for errors in the relevant component for the active step,
    /// sets the error state on the stepper, and returns whether the step is valid.
    /// </summary>
    /// <returns>
    /// <c>true</c> if the active step is valid (no errors); otherwise, <c>false</c>.
    /// </returns>
    private async Task<bool> ValidateActiveStep()
    {
        var activeStepIndex = ConfigStepper?.ActiveStepIndex ?? 0;
        bool hasError = false;
        switch (activeStepIndex)
        {
            case 0:
                // Validate General Info step
                if (GenaralInfoComponent != null)
                {
                    hasError = !(await GenaralInfoComponent.Validate());
                }
                break;
            case 1:
                // Validate Address Info step
                if (AddressInfoComponent != null)
                {
                    hasError = !AddressInfoComponent.Validate();
                }
                break;
            case 2:
                // Validate Contact Info step
                if (ContactInfoComponent != null)
                {
                    hasError = !ContactInfoComponent.Validate();
                }
                break;
            case 3:
                // Validate Licensing Info step
                if (LicensingInfoComponent != null)
                {
                    hasError = !LicensingInfoComponent.Validate();
                }
                break;
            case 4:
                // Validate Settings Info step
                if (SettingsInfoComponent != null)
                {
                    hasError = !SettingsInfoComponent.Validate();
                }
                break;
            case 5:
                // Merchant Info step validation is currently disabled
                if (MerchantInfoComponent != null)
                {
                    hasError = !MerchantInfoComponent.Validate();
                }
                break;
            case 6:
                // Validate Payment Info step
                hasError = !PaymentInfoComponent?.Validate() ?? false;
                _ = UpdateTenant();
                break;
            case 7:
                // Preview step does not require validation
                break;
        }
        // Set error state on the active step in the stepper
        ConfigStepper?.ActiveStep?.SetHasErrorAsync(hasError, hasError);
        // Return true if no errors were found
        return !hasError;
    }

    /// <summary>
    /// Updates the tenant model with the latest values from the UI models.
    /// </summary>
    /// <returns>List of merchant accounts for the tenant.</returns>
    private List<MerchantTenantCreateModel> UpdateTenant()
    {
        // Fill the updated general info
        Tenant.Name = GeneralInfo.Name;
        Tenant.Active = GeneralInfo.Active;
        Tenant.SubDomain = GeneralInfo.SubDomain;
        Tenant.Description = GeneralInfo.Description;

        // Fill the updated address info
        TenantAddress.Country = SelectedCountry?.Alpha2 ?? "US";
        TenantAddress.State = SelectedState?.Abbreviation ?? string.Empty;

        Tenant.ContactInfo.Addresses = new() { TenantAddress };

        // Fill the updated contact info
        Tenant.ContactInfo.Email = ContactInfo.PrimaryEmail;
        Tenant.ContactInfo.AltEmail = ContactInfo.AlternateEmail;
        Tenant.ContactInfo.PhoneNumbers = ContactInfo.AlternatePhoneNumbers
            .Select(p => new PhoneNumberModel { Number = p, PhoneType = new() { PhoneNumberType.Preferred } }).ToList();
        Tenant.ContactInfo.PhoneNumbers.Insert(0, new() { Number = ContactInfo.PrimaryPhoneNumber, PhoneType = new() { PhoneNumberType.Default } });

        // 4 Fill the updated licensing info
        Tenant.Licenses = EditableLicenses
            .Select(e => new LicenseInfoModel
            {
                Active = e.Active,
                Count = Convert.ToInt32(e.Count),
                LicenseCode = e.License.LicenseCode,
            }).ToList();

        // Fill the updated settings info
        Tenant.Config.Sso = SettingsInfo.Sso;
        Tenant.Config.AutoClose = SettingsInfo.AutoClose;
        Tenant.Config.CurrencySymbol = SettingsInfo.CurrencySymbol;
        Tenant.Config.Timezone = SettingsInfo.Timezone?.TimezoneId ?? DefaultTimezoneId;
        Tenant.Config.AutoCloseTime = SettingsInfo.AutoCloseTime.HasValue
            ? TimeOnly.FromTimeSpan(SettingsInfo.AutoCloseTime.Value)
            : TimeOnly.MinValue;
        Tenant.Config.TwoFactorAuth = SettingsInfo.TwoFactorAuth;
        if (int.TryParse(SettingsInfo.WebTimeout, out int parsedWebTimeout))
        {
            Tenant.Config.WebTimeout = parsedWebTimeout;
        }
        else
        {
            Tenant.Config.WebTimeout = 0;
        }

        if (int.TryParse(SettingsInfo.TerminalTimeout, out int parsedTerminalTimeout))
        {
            Tenant.Config.TerminalTimeout = parsedTerminalTimeout;
        }
        else
        {
            Tenant.Config.TerminalTimeout = 0;
        }
        Tenant.Config.SsoSources = new List<SsoSourceModel>();
        if (!string.IsNullOrEmpty(SettingsInfo.SsoSource.Name))
        {
            Tenant.Config.SsoSources?.Add(SettingsInfo.SsoSource);
        }
        Tenant.Config.TwoFactorAuthSources = string.Join(",", SettingsInfo.TwoFactorAuthSources);
        // Remove all whitespace (including spaces, tabs, newlines) from the string
        Tenant.Config.TwoFactorAuthSources = string.Concat(Tenant.Config.TwoFactorAuthSources.Where(c => !char.IsWhiteSpace(c)));

        // Get the updated merchant info
        var merchantAccounts = EditableTenantMerchants
            //.Where(m => m.IsDeleted == false)
            .Select(m =>
            {
                m.ValidateTriPosConfig();
                var merchantTenantCreateModel = new MerchantTenantCreateModel
                {
                    Name = m.TenantMerchant.MerchantName,
                    MerchantKey = m.TenantMerchant.MerchantKey,
                    TriPosConfig = m.TenantMerchant.TriPosConfig,
                };
                return merchantTenantCreateModel;
            }).ToList();
        var defaultMerchant = EditableTenantMerchants.FirstOrDefault(e => e.TenantMerchant.Default);
        Tenant.DefaultMerchantKey = defaultMerchant?.TenantMerchant.MerchantKey ?? string.Empty;

        // Get the updated payment info
        Tenant.Config.AllowChange = PaymentInfo.AllowChange;
        Tenant.Config.ShowChange = PaymentInfo.ShowChangeDue;
        Tenant.Config.PaymentMethods = string.Join(",", PaymentInfo.SelectedPaymentMethods);
        Tenant.Config.CheckoutFeatures = GetSelectedCheckoutFeatures();
        return merchantAccounts;
    }

    /// <summary>
    /// Handles the cancel action by navigating back in browser history.
    /// If <paramref name="showCancelDialog"/> is true, shows a confirmation dialog before navigating back.
    /// Otherwise, navigates back immediately.
    /// </summary>
    /// <param name="showCancelDialog">Whether to show a confirmation dialog before navigating back. Default is true.</param>
    private async Task OnCancel(bool showCancelDialog = true)
    {
        if (!showCancelDialog || await ShowCancelDialog())
        {
            NavigateTo(Routes.NavRoutes.Tenants);
        }
    }

    /// <summary>
    /// Handles the next step action in the stepper, including validation.
    /// </summary>
    private async Task OnNext()
    {
        if (ConfigStepper == null)
            return;

        var isActiveStepValid = await ValidateActiveStep();
        if (isActiveStepValid)
        {
            await ConfigStepper.NextStepAsync();
        }
    }

    /// <summary>
    /// Advances the stepper to a specified step index by repeatedly advancing one step at a time.
    /// </summary>
    /// <param name="nextStepIndex">
    /// The (exclusive) target step index to advance to. The method will call the single-step
    /// <see cref="OnNext()"/> repeatedly until the active step index is equal to this value.
    /// If <c>null</c>, the method returns immediately.
    /// </param>
    private async Task OnNext(int nextStepIndex)
    {
        if (ConfigStepper == null)
            return;

        // Loop from the current active step index to the requested target (exclusive).
        // Each iteration calls the single-step OnNext(), which performs validation and advances one step.
        for (var activeStepIndex = ConfigStepper.ActiveStepIndex; activeStepIndex < nextStepIndex; activeStepIndex++)
        {
            await OnNext();
        }
    }

    /// <summary>
    /// Handles the previous step action in the stepper, including clearing errors.
    /// </summary>
    private async Task OnPrevious()
    {
        if (ConfigStepper == null || !await ValidateActiveStep())
            return;

        var activeStepIndex = ConfigStepper.ActiveStepIndex;
        switch (activeStepIndex)
        {
            case 0:
                GeneralInfo.ClearErrors();
                break;
            case 1:
                break;
            case 2:
                ContactInfo.ClearErrors();
                break;
            case 3:
                break;
            case 4:
                SettingsInfo.ClearErrors();
                break;
            case 5:
                foreach (var tenantMerchant in EditableTenantMerchants)
                {
                    tenantMerchant.ClearErrors();
                }
                break;
            case 6:
                PaymentInfo.ClearErrors();
                break;
            case 7:
                break;
        }

        ConfigStepper.ActiveStep?.SetHasErrorAsync(false, true);
        await ConfigStepper.PreviousStepAsync();
    }

    /// <summary>
    /// Moves the stepper backwards to a previous step index, clearing validation errors for the current active step as appropriate.
    /// </summary>
    /// <param name="previousStepIndex">
    /// The target step index to move back to. The method will iterate from the current active step index
    /// and perform backward navigation until the active index is less than or equal to <paramref name="previousStepIndex"/>.
    /// </param>
    private async Task OnPrevious(int previousStepIndex)
    {
        if (ConfigStepper == null)
            return;

        for (var activeStepIndex = ConfigStepper.ActiveStepIndex; previousStepIndex < activeStepIndex; activeStepIndex--)
        {
            await OnPrevious();
        }
    }

    /// <summary>
    /// Extracts the list of payment method types that have a specific checkout feature (such as AllowTip or AllowDonation) enabled for a tenant.
    /// This method is used to determine which payment methods are associated with a given feature in the tenant's configuration.
    /// It is called from the <c>SetExistingOrDefaultInfo</c> method to populate the selected payment methods for tip and donation features in the UI.
    /// </summary>
    /// <param name="config">The tenant configuration model containing the checkout features mapping.</param>
    /// <param name="feature">The checkout feature (e.g., AllowTip or AllowDonation) to filter payment methods by.</param>
    /// <returns>A list of <see cref="PaymentMethodType"/> values that have the specified feature enabled.</returns>
    private static List<PaymentMethodType> ExtractTipOrDonationSelectedResources(TenantConfigModel config, CheckoutFeature feature)
    {
        if (config.CheckoutFeatures.IsNullOrEmpty())
        {
            return new();
        }
        var paymentMethodsWithProvidedFeature = config.CheckoutFeatures?
            .Where(kvp => kvp.Value != null && kvp.Value.Contains(feature))
            .Select(kvp => kvp.Key)
            .ToList();
        return paymentMethodsWithProvidedFeature ?? new();
    }

    /// <summary>
    /// Constructs a dictionary mapping each selected payment method type to its associated checkout features (such as AllowTip and AllowDonation).
    /// This method is used to gather the selected payment method and feature combinations for the tenant's configuration before saving or updating a tenant.
    /// It is called from the <c>UpdateTenant</c> method to populate the <c>Tenant.Config.CheckoutFeatures</c> property.
    /// </summary>
    /// 
    /// <returns>
    /// A dictionary where the key is a <see cref="PaymentMethodType"/> and the value is a <see cref="HashSet{CheckoutFeature}"/> representing 
    /// the enabled features for that payment method.
    /// </returns>
    private Dictionary<PaymentMethodType, HashSet<CheckoutFeature>> GetSelectedCheckoutFeatures()
    {
        Dictionary<PaymentMethodType, HashSet<CheckoutFeature>> dictionary = new Dictionary<PaymentMethodType, HashSet<CheckoutFeature>>();
        foreach (var payType in PaymentMethods)
        {
            HashSet<CheckoutFeature> checkoutFeatures = [];
            if (PaymentInfo.SelectedPaymentMethodForTip.Contains(payType))
            {
                checkoutFeatures.Add(CheckoutFeature.AllowTip);
                dictionary.Add(payType, checkoutFeatures);
            }
            if (PaymentInfo.SelectedPaymentMethodForDonation.Contains(payType))
            {
                checkoutFeatures.Add(CheckoutFeature.AllowDonation);
                if (dictionary.ContainsKey(payType))
                {
                    dictionary[payType] = checkoutFeatures;
                }
                else
                {
                    dictionary.Add(payType, checkoutFeatures);
                }
            }
        }
        return dictionary;
    }

    /// <summary>
    /// Shows a confirmation dialog when the user attempts to cancel changes.
    /// </summary>
    /// <returns>True if the user confirms cancellation, otherwise false.</returns>
    private async Task<bool> ShowCancelDialog()
    {
        var parameters = new DialogParameters<StoreGeneralDialog>
        {
                { dialog => dialog.IsShowNegativeButton, true},
                { dialog => dialog.VariantData, MudBlazor.Variant.Text},
                { dialog => dialog.PositiveBtnTxt, AppStrings.KeepEditing },
                { dialog => dialog.NegativeBtnTxt, AppStrings.DiscardChanges},
                { dialog => dialog.DialogTitle, AppStrings.ChangesNotSavedTitle},
                { dialog => dialog.ContentText, AppStrings.CancelScreenLayoutConfirmation },
        };
        var confirmationDialog = await DialogService?.ShowAsync<StoreGeneralDialog>(null, parameters, StoreGeneralDialog.GetDialogOptions());
        var result = await confirmationDialog.Result;
        return result != null && result.Canceled;
    }

    /// <summary>
    /// Handles a user's click on a step in the stepper UI.
    /// </summary>
    /// <param name="step">The target <see cref="StepItem"/> that was clicked.</param>
    private async Task OnStepClick(StepItem step)
    {
        if (ConfigStepper == null) return;
        await IsBusyFor(async () =>
        {
            var activeStepIndex = ConfigStepper.ActiveStepIndex;
            var activeStepIndexToBe = ConfigStepper.GetStepIndex(step);

            if (activeStepIndexToBe > activeStepIndex)
            {
                await OnNext(activeStepIndexToBe);
            }
            else if (activeStepIndexToBe < activeStepIndex)
            {
                await OnPrevious(activeStepIndexToBe);
            }
        });
    }

    /// <summary>
    /// Determines whether navigation to the specified <see cref="StepItem"/> is permitted.
    /// </summary>
    /// <param name="stepItem">The step item that the user attempted to navigate to.</param>
    /// <returns>
    /// <c>true</c> if navigation to <paramref name="stepItem"/> is allowed; otherwise <c>false</c>.
    /// </returns>
    /// <remarks>
    private bool OnAllowStepNavigation(StepItem stepItem)
    {
        if (ConfigStepper == null) return true;

        bool allowStepNavigation;
        if (string.IsNullOrEmpty(TenantId))
        {
            allowStepNavigation = stepItem.IsBeforeActiveStep;
        }
        else
        {
            allowStepNavigation = stepItem.IsBeforeErrorStep;
        }
        return allowStepNavigation;
    }
}