using Common.Utility.Comparers.Events;
using Common.Utility.Extensions;
using Microsoft.AspNetCore.Components;
using MudBlazor.Utilities;
using Newtonsoft.Json;
using Nextended.Core.Extensions;
using QRCoder;
using StoreApi;
using StoreInterface.Enums;
using StoreInterface.Models.Location;
using StoreInterface.Models.Screen;
using StoreInterface.Models.Terminal;
using StoresUI.Shared.Resources;
using StoreUI.Pages.Navigation;
using StoreUI.Pages.Pages.Base;

namespace StoreUI.Pages.Pages.TerminalManagement
{
    /// <summary>
    /// Dialog component for adding or editing a terminal.
    /// Handles validation, dialog state, and save/cancel logic.
    /// </summary>
    public partial class AddEditTerminal : AuthPageBase
    {
        #region Fields

        /// <summary>
        /// Comparer for LocationModel objects, used for distinct operations.
        /// </summary>
        private readonly LocationModelComparer _locationModelComparer = new();

        #endregion

        /// <summary>
        /// List of allowed payment methods for the terminal.
        /// </summary>
        private List<PaymentMethodType> AllowedPaymentMethods { get; } =
        [
            PaymentMethodType.Cash,
            PaymentMethodType.CreditCard,
            PaymentMethodType.Check
        ];


        /// <summary>
        /// All possible CarryOutMode values.
        /// </summary>
        private static readonly CarryOutMode[] CarryOutModes = Enum.GetValues<CarryOutMode>();

        /// <summary>
        /// Gets the CSS style string for the "Show Change Due" text.
        /// </summary>
        /// <remarks>
        /// This property returns a CSS class string for styling the "Show Change Due" text in the UI.
        /// It adds the "font-16-weight-400" class for font styling and conditionally adds the
        /// "change-due-text-transaparent" class if the tenant configuration does not allow showing change.
        /// </remarks>
        /// <value>
        /// A string containing the CSS classes to be applied to the "Show Change Due" text.
        /// </value>
        /// <para>
        /// <b>What is this param:</b> This is a property that returns a CSS class string for the "Show Change Due" text.
        /// </para>
        /// <para>
        /// <b>What is use of this param:</b> It is used to dynamically apply CSS classes to the "Show Change Due" text
        /// based on the tenant's configuration, controlling its appearance (e.g., making it transparent if not shown).
        /// </para>
        /// <para>
        /// <b>Where it is being used:</b> This property is used in the UI (Razor markup) of the Add/Edit Terminal page
        /// to style the "Show Change Due" text element.
        /// </para>
        private string ShowChangeDueTextStyle => new CssBuilder()
            .AddClass("font-16-weight-400")
            .AddClass("change-due-text-transaparent", GetShowChangeCheckboxState())
            .ToString();

        private string ShowAllowChangeTextStyle => new CssBuilder()
            .AddClass("font-16-weight-400")
            .AddClass("change-due-text-transaparent", !(TerminalData.DataApi.StoreUser.Tenant.Config.AllowChange))
            .ToString();

        private List<PaymentMethodType> SelectedPaymentMethods = new();

        /// <summary>
        /// Formatter for displaying payment method types in the UI.
        /// </summary>
        private readonly FormatPaymentMethodType _paymentMethodTypeFormatter = new FormatPaymentMethodType();

        private Func<PaymentMethodType, string> PaymentDisplayFunc => value => (value == PaymentMethodType.Unknown ? string.Empty : _paymentMethodTypeFormatter.Format(value)?.ToString()) ?? string.Empty;

        /// <summary>
        /// The terminal model being added or edited.
        /// </summary>
        /// <remarks>
        /// Default is a new terminal with the <see cref="LicenseCode.TerminalPointOfSale"/> license code.
        /// </remarks>
        private TerminalModel Terminal { get; set; } = new() { LicenseCodes = [LicenseCode.TerminalPointOfSale] };

        /// <summary>
        /// The TerminalId for editing an existing terminal.
        /// </summary>
        [Parameter]
        public string TerminalId { get; set; } = string.Empty;

        /// <summary>
        /// Stores the original terminal model for comparison or rollback.
        /// </summary>
        private TerminalModel? OldTerminal { get; set; }

        /// <summary>
        /// The title displayed in the dialog header.
        /// </summary>
        private string DialogTitle { get; set; } = string.Empty;

        /// <summary>
        /// Error message for the terminal name input.
        /// </summary>
        private string NameErrorText { get; set; } = string.Empty;

        /// <summary>
        /// Error message for dashboard layouts selection.
        /// </summary>
        private string DashboardLayoutsErrorText { get; set; } = string.Empty;

        /// <summary>
        /// Error message for default dashboard layout selection.
        /// </summary>
        private string DefaultDashboardLayoutsErrorText { get; set; } = string.Empty;

        /// <summary>
        /// Error message for default location selection.
        /// </summary>
        private string DefaultLocationErrorText { get; set; } = string.Empty;
        /// <summary>
        /// Error message for default carry out selection.
        /// </summary>
        private string DefaultCarryoutModeErrorText { get; set; } = string.Empty;

        /// <summary>
        /// List of available dashboard layouts.
        /// </summary>
        private List<ScreenLayoutInfoModel> DashboardLayouts { get; set; } = new();

        /// <summary>
        /// Currently selected dashboard layout (not used for multi-selection).
        /// </summary>
        public ScreenLayoutInfoModel SelectedDashboardLayout { get; set; } = new();

        /// <summary>
        /// Currently selected default dashboard layout.
        /// </summary>
        public ScreenLayoutInfoModel SelectedDefaultDashboardLayout { get; set; } = new();

        /// <summary>
        /// Backing field for selected dashboard layouts (multi-selection).
        /// </summary>
        private HashSet<ScreenLayoutInfoModel> _selectedDashboardLayouts = new();

        /// <summary>
        /// Gets or sets the selected dashboard layouts.
        /// When set, updates the default dashboard layout if only one is selected.
        /// </summary>
        public IEnumerable<ScreenLayoutInfoModel> SelectedDashboardLayouts
        {
            get => _selectedDashboardLayouts;
            set
            {
                _selectedDashboardLayouts = value.ToHashSet();
                if (_selectedDashboardLayouts.Any())
                {
                    DashboardLayoutsErrorText = string.Empty;

                    if (string.IsNullOrEmpty(SelectedDefaultDashboardLayout.ScreenLayoutId) ||
                        (!string.IsNullOrEmpty(SelectedDefaultDashboardLayout.ScreenLayoutId) &&
                         !_selectedDashboardLayouts.Select(layout => layout.ScreenLayoutId)
                             .Contains(SelectedDefaultDashboardLayout.ScreenLayoutId)))
                    {
                        SelectedDefaultDashboardLayout = _selectedDashboardLayouts.First();
                    }
                }

                InvokeAsync(StateHasChanged);
            }
        }

        /// <summary>
        /// Indicates whether the component is in edit mode
        /// </summary>
        private bool IsEditMode => !string.IsNullOrEmpty(TerminalId);

        /// <summary>
        /// Indicates if the default dashboard layout selection should be read-only (when only one layout is selected).
        /// </summary>
        private bool IsDefaultDashboardLayoutReadOnly => SelectedDashboardLayouts.Count() == 1;

        /// <summary>
        /// Gets or sets the payment methods eligible for tips.
        /// </summary>
        private HashSet<PaymentMethodType> TipEligiblePaymentMethods { get; set; } = [];

        /// <summary>
        /// Gets or sets the payment methods eligible for donations.
        /// </summary>
        private HashSet<PaymentMethodType> DonationEligiblePaymentMethods { get; set; } = [];

        /// <summary>
        /// Gets or sets the list of selected devices for the terminal.
        /// </summary>
        private List<DeviceConfigModel> SelectedDevices { get; set; } = [];

        /// <summary>
        /// Gets or sets the list of available devices for the terminal.
        /// </summary>
        private List<DeviceConfigModel> AvailableDevices { get; set; } = [];

        /// <summary>
        /// Gets or sets the collection of <see cref="UserLocations"/> and default terminal location.
        /// </summary>
        /// <remarks>
        /// Collection includes all locations accessible to the user plus the default location if not already included.
        /// </remarks>
        private List<LocationModel> Locations { get; set; } = [];

        /// <summary>
        /// Gets or sets the collection of locations associated/accessible with the user.
        /// </summary>
        private List<LocationModel> UserLocations { get; set; } = [];

        /// <summary>
        /// Gets or sets the selected location for the terminal.
        /// </summary>
        /// <remarks>
        /// Default is <c>null</c>
        /// </remarks>
        private LocationModel? SelectedLocation { get; set; }

        /// <summary>
        /// Gets the identifier of the default location configured for the terminal.
        /// </summary>
        private string DefaultLocationId => Terminal.TerminalConfig.DefaultLocationId;

        /// <summary>
        /// Gets the default location name configured for the terminal.
        /// </summary>
        private string DefaultLocationName => Terminal.TerminalConfig.LocationName;

        /// <summary>
        /// Determines if the user has permission for the default location.
        /// </summary>
        private bool HasUserDefaultLocationPermission => 
            !string.IsNullOrEmpty(DefaultLocationId) && UserLocations.FirstOrDefault(l => l.LocationId == DefaultLocationId) != null;

        /// <summary>
        /// Gets or sets the carry out status for the terminal.
        /// </summary>
        private CarryOutMode SelectedCarryOutMode { get; set; } = CarryOutMode.Both;

        /// <summary>
        /// Gets or sets a value indicating whether to show the change due.
        /// </summary>
        /// <remarks>
        /// Default is <c>false</c>
        /// </remarks>
        private bool ShowChangeDue { get; set; }

        private bool AllowChange { get; set; }

        /// <summary>
        /// Gets or sets a value indicating whether to auto print the receipt after successful payment.
        /// </summary>
        /// <remarks>
        /// Default is <c>false</c>
        /// </remarks>
        private bool AutoPrintReceipt { get; set; }

        private static readonly List<Tuple<DeviceModel, string>> DeviceModelDisplayNames = new()
        {
            new Tuple<DeviceModel, string>(DeviceModel.Mobi5500, "Mobi 5500"),
            new Tuple<DeviceModel, string>(DeviceModel.TkPosIm200, "TK POS IM200"),
            new Tuple<DeviceModel, string>(DeviceModel.TkPos332, "TK POS 332")
        };

        private Func<DeviceConfigModel, string> DeviceDisplayFunc => value => (value.Name) ?? string.Empty;

        /// <summary>
        /// Initializes the dialog component, setting the dialog title based on
        /// whether a new terminal is being added or an existing terminal is being edited.
        /// </summary>
        protected override void OnInitialized()
        {
            // Set dialog title depending on whether TerminalId is present (edit) or not (add)
            DialogTitle = !IsEditMode ? Strings.AddTerminal : Strings.EditTerminal;

            // Setting this here, as default value of ShowChangeDue will be same as tenant's configuration.
            // If This is edit flow, then value for this flag will be configured in SetDataForEditFlow method.
            ShowChangeDue = TerminalData.DataApi.StoreUser.Tenant.Config.ShowChange;
            AutoPrintReceipt = Terminal.TerminalConfig.PrintReceipt;
            base.OnInitialized();
        }

        /// <summary>
        /// Called after authentication is initialized. Fetches dashboard layouts.
        /// </summary>
        protected override async Task OnAuthenticatedInitializedAsync()
        {
            await FetchDashboardLayoutsAsync();

            // If TerminalId is provided, fetch the terminal details for editing
            if (IsEditMode)
                await FetchTerminalAsync();

            await GetAvailableLocationsAsync();
            SetAllowChangeAndChangeDue();
            SetDataForEditFlow();
            GetDeviceConfigModels();

            SetCarryOutMode();

            await InvokeAsync(StateHasChanged);
        }

        /// <summary>
        /// Retrieves the available payment methods and devices for the terminal.
        /// 
        /// This method is used to update the list of allowed payment methods based 
        /// on the tenant's configuration.
        /// 
        /// It is called from <see cref="OnAuthenticatedInitializedAsync"/> during 
        /// the initialization of the add/edit terminal dialog.
        /// </summary>
        private async Task GetAvailablePaymentAndDevicesAsync()
        {
            // For devices need to call tenant api to obtain available devices.
            /*AvailableDevices.Clear();
            AvailableDevices.AddRange()*/

            // DO NOT REMOVE BELOW CODE : Below code fetches the allowed payment methods from tenant configuration and updates the AllowedPaymentMethods list.
            // Below code will be helpful in the Phase 2 changes.
            AllowedPaymentMethods.Clear();
            var payMethods = TerminalData.DataApi.StoreUser.Tenant.Config.PaymentMethods;
            var paymentMethodTypes = GetPaymentTypesFromString(payMethods);
            if (!paymentMethodTypes.IsNullOrEmpty())
            {
                AllowedPaymentMethods.Clear();
                AllowedPaymentMethods.AddRange(paymentMethodTypes);
            }
        }

        /// <summary>
        /// Converts a comma-separated string of payment method names into a list 
        /// of <see cref="PaymentMethodType"/> enums.
        /// 
        /// This method is used to parse the tenant's allowed payment methods from
        /// configuration and is called from <see cref="GetAvailablePaymentAndDevicesAsync"/> 
        /// and <see cref="GetPreSelectedPaymentMethods"/> to determine which payment
        /// methods are available or pre-selected for a terminal.
        /// </summary>
        /// 
        /// <param name="payMethods">
        /// A comma-separated string representing payment method names.
        /// </param>
        /// 
        /// <returns>
        /// A list of <see cref="PaymentMethodType"/> values parsed from the input
        /// string, excluding <see cref="PaymentMethodType.Unknown"/>.
        /// 
        /// Returns an empty list if the input string is null, empty, or contains no 
        /// valid payment methods.
        /// </returns>
        private List<PaymentMethodType> GetPaymentTypesFromString(string payMethods)
        {
            if (!string.IsNullOrWhiteSpace(payMethods))
            {
                var methodStrings = payMethods.Split(',', StringSplitOptions.RemoveEmptyEntries | StringSplitOptions.TrimEntries);
                var enumValues = new List<PaymentMethodType>();
                foreach (var method in methodStrings)
                {
                    if (System.Enum.TryParse<PaymentMethodType>(method.Trim(), ignoreCase: true, out var value) && value != PaymentMethodType.Unknown)
                    {
                        enumValues.Add(value);
                    }
                }
                return enumValues;
            }
            return [];
        }

        /// <summary>
        /// Populates the <c>AvailableDevices</c> list with predefined device models and display names.
        /// Also ensures that any devices already selected in <c>SelectedDevices</c> are included in <c>AvailableDevices</c>,
        /// avoiding duplicates. This method is used to prepare the device selection UI for the terminal.
        /// It is called from <c>OnAuthenticatedInitializedAsync</c> to initialize the available device options
        /// when the dialog is loaded for adding or editing a terminal.
        /// </summary>
        private void GetDeviceConfigModels()
        {
            AvailableDevices.Clear();
            DeviceModelDisplayNames.ForEach(device =>
            {
                AvailableDevices.Add
                (
                    new DeviceConfigModel
                    {
                        Model = device.Item1,
                        Name = device.Item2,
                    }
                );
            });

            if (!SelectedDevices.IsNullOrEmpty())
            {
                SelectedDevices.ForEach(selectedDevice =>
                {
                    var match = AvailableDevices.FirstOrDefault(d => d.Name == selectedDevice.Name);
                    if (match != null)
                    {
                        AvailableDevices.Remove(match);
                    }
                    AvailableDevices.Add(selectedDevice);
                });
            }
        }

        /// <summary>
        /// Fetches available dashboard layouts from the API
        /// </summary>
        private async Task FetchDashboardLayoutsAsync()
        {
            await IsBusyFor(async () =>
            {
                // Fetch all available screen layouts
                var responseWrapper = await TerminalData.DataApi.ScreenLayoutSearch(new ScreenLayoutSearchRequest());

                if (responseWrapper is { IsSuccess: true, Data: not null })
                {
                    DashboardLayouts = responseWrapper.Data ?? [];
                }
            });
        }

        /// <summary>
        /// Sets up the data to UI for editing an existing terminal.
        /// </summary>
        private void SetDataForEditFlow()
        {
            if (!IsEditMode)
                return;

            // Set dashboard layouts
            SelectedDashboardLayouts = DashboardLayouts.Where(dashboardLayout =>
                Terminal.ScreenLayoutIds.Contains(dashboardLayout.ScreenLayoutId));

            SelectedDefaultDashboardLayout = DashboardLayouts.FirstOrDefault(dashboardLayout =>
                dashboardLayout.ScreenLayoutId == Terminal.DefaultScreenLayoutId) ?? new ScreenLayoutInfoModel();

            // Set Checkout Features
            SetCheckoutFeature(); // <-- DO NOT REMOVE THIS AS THIS IS FOR PHASE 2

            // Set Default Location
            SelectedLocation =
                Locations.FirstOrDefault(l => l.LocationId == Terminal.TerminalConfig.DefaultLocationId);

            // Set Selected Devi
            SelectedDevices = Terminal.TerminalConfig.DeviceConfigs?.ToList() ?? [];

            // Set Payment Methods.
            SelectedPaymentMethods = GetPreSelectedPaymentMethods(Terminal.TerminalConfig.PaymentMethods ?? []);

            // Set Show Change Due
            ShowChangeDue = Terminal.TerminalConfig.ShowChange;

            // Set Auto Print Receipt
            AutoPrintReceipt = Terminal.TerminalConfig.PrintReceipt;

            // Set devices
            SelectedDevices = Terminal.TerminalConfig.DeviceConfigs?.ToList() ?? [];

            //Allow Change
            AllowChange = Terminal.TerminalConfig.AllowChange;
        }

        /// <summary>
        /// Determines the list of payment methods to pre-select for a terminal.
        /// 
        /// This method is used to filter the provided payment methods to only 
        /// those allowed by the tenant configuration.
        /// 
        /// If none of the provided methods are allowed, it defaults to all 
        /// tenant-allowed payment methods.
        /// 
        /// Called from <see cref="SetDataForEditFlow"/> to initialize the selected
        /// payment methods when editing a terminal.
        /// </summary>
        /// 
        /// <param name="methodType">
        /// The set of payment methods configured for the terminal.
        /// </param>
        /// 
        /// <returns>
        /// A list of payment methods that are both configured for the terminal and 
        /// allowed by the tenant; if none, returns all tenant-allowed payment methods.
        /// </returns>
        private List<PaymentMethodType> GetPreSelectedPaymentMethods(HashSet<PaymentMethodType> methodType)
        {
            var selectedPaymentMethod = methodType.ToList();
            //DO NOT REMOVE => below code will be helpful in the Phase 2 hence kept it here...
            /*var tenantAllowPaymentMethods = GetPaymentTypesFromString(TerminalData.DataApi.StoreUser.Tenant.Config.PaymentMethods);
            selectedPaymentMethod.RemoveAll(pm => !tenantAllowPaymentMethods.Contains(pm));
            if (selectedPaymentMethod.IsNullOrEmpty())
            {
                selectedPaymentMethod.AddRange(tenantAllowPaymentMethods);
            }*/
            return selectedPaymentMethod;
        }

        /// <summary>
        /// Returns a comma-separated string of selected values for display.
        /// </summary>
        /// <param name="selectedValues">List of selected values.</param>
        /// <returns>Comma-separated string.</returns>
        private string GetMultiSelectionText(List<string> selectedValues)
        {
            return $"{string.Join(", ", selectedValues)}";
        }

        /// <summary>
        /// Fetches the terminal details from the API based on the <see cref="TerminalId"/>.
        /// </summary>
        private async Task FetchTerminalAsync()
        {
            if (string.IsNullOrWhiteSpace(TerminalId))
                return;

            await IsBusyFor(async () =>
            {
                var request = new TerminalIdGetRequest
                {
                    TerminalId = TerminalId
                };

                var response = await TerminalData.DataApi.TerminalGet(request);

                if (response.IsError)
                {
                    await ShowDialog(title: Strings.TerminalError,
                        contentText: response.Error?.Message ?? string.Empty,
                        showNegativeButton: false,
                        positiveBtnText: Strings.Ok,
                        negativeBtnText: null);
                    return;
                }

                Terminal = response.Data ?? new TerminalModel();

                await InvokeAsync(StateHasChanged);
            });
        }

        /// <summary>
        /// Handles the save action for the dialog.
        /// Validates terminal name, dashboard layout selections, and uniqueness.
        /// If validation passes, creates or updates the terminal via API.
        /// Displays error messages for validation or API errors.
        /// Closes the dialog on completion, indicating if a new terminal was created.
        /// </summary>
        /// <returns>A task representing the asynchronous operation.</returns>
        private async Task OnSave()
        {
            NameErrorText = string.Empty;
            DashboardLayoutsErrorText = string.Empty;
            DefaultDashboardLayoutsErrorText = string.Empty;
            DefaultLocationErrorText = string.Empty;

            // Validate that at least one dashboard layout is selected
            if (!SelectedDashboardLayouts.Any())
            {
                DashboardLayoutsErrorText = string.Format(Strings.PleaseSelect, Strings.DashboardLayouts);
            }
            else
            {
                // If dashboard layouts are selected, ensure a default dashboard layout is also selected
                if (string.IsNullOrEmpty(SelectedDefaultDashboardLayout.ScreenLayoutId))
                {
                    DefaultDashboardLayoutsErrorText = Strings.DefaultDashboardLayoutNotSelected;
                }
            }

            if (SelectedLocation == null || SelectedLocation.LocationId.IsNullOrEmpty())
            {
                DefaultLocationErrorText = string.Format(Strings.PleaseSelect, Strings.DefaultLocation);
            }

            // Validate terminal name and handle save logic for the dialog.
            var terminalName = Terminal.Name.Trim();
            if (string.IsNullOrEmpty(terminalName))
            {
                // Show error if terminal name is required but missing.
                NameErrorText = string.Format(Strings.PleaseEnter, Strings.TerminalName);
            }

            // Ensures that save logic only proceeds if there are no validation errors for name, dashboard layouts, or default dashboard layout.
            if (!string.IsNullOrEmpty(NameErrorText) || !string.IsNullOrEmpty(DashboardLayoutsErrorText) ||
                !string.IsNullOrEmpty(DefaultDashboardLayoutsErrorText) || !string.IsNullOrEmpty(DefaultLocationErrorText))
            {
                _ = InvokeAsync(StateHasChanged);
                return;
            }

            await IsBusyFor(async () =>
            {
                // Search for terminals with the same name
                var responseWrapper = await TerminalData.DataApi.TerminalSearch(new()
                {
                    IncludeInactive = true,
                    SearchBy = $"\"{terminalName}\"",
                });

                // Filter out the current record if user is editing the record, since server returns all the records
                var filteredTerminals = responseWrapper.Data?
                    .Where(terminal => terminal.TerminalId != Terminal.TerminalId)
                    .ToList() ?? new();

                if (filteredTerminals.Any())
                {
                    // Show error if terminal name already exists
                    NameErrorText = string.Format(Strings.DataAlreadyExist, Strings.TerminalName);
                }

                // If any validation error exists, update the UI and exit the save handler
                if (!string.IsNullOrEmpty(NameErrorText))
                {
                    _ = InvokeAsync(StateHasChanged);
                    return;
                }

                // Assign the selected dashboard layout IDs to the terminal's ScreenLayoutIds property
                Terminal.ScreenLayoutIds = SelectedDashboardLayouts
                    .Select(dashboardLayout => dashboardLayout.ScreenLayoutId).ToHashSet();
                // Assign the selected default dashboard layout ID to the terminal's DefaultScreenLayoutId property
                Terminal.DefaultScreenLayoutId = SelectedDefaultDashboardLayout.ScreenLayoutId;

                // Assign the checkout features based on selected payment methods
                Terminal.TerminalConfig.CheckoutFeatures = BuildCheckoutFeature();

                // Assign selected Device configs supported by the terminal.
                Terminal.TerminalConfig.DeviceConfigs = SelectedDevices;

                // Assign selected Payment methods.
                Terminal.TerminalConfig.PaymentMethods = SelectedPaymentMethods.ToHashSet();

                //Assign AllowChange and ShowChangeDue propertis
                Terminal.TerminalConfig.AllowChange = AllowChange;

                // Assign whether to show change based on user selection
                Terminal.TerminalConfig.ShowChange = ShowChangeDue;

                // Assign whether to allow auto print after check out
                Terminal.TerminalConfig.PrintReceipt = AutoPrintReceipt;

                // Assign selected locations
                Terminal.TerminalConfig.DefaultLocationId = SelectedLocation?.LocationId ?? string.Empty;

                //Set Carry Out Status
                Terminal.TerminalConfig.CarryOutMode = SelectedCarryOutMode;

                Console.WriteLine($"Terminal to be saved: {JsonConvert.SerializeObject(Terminal)}");
                // If TerminalId is empty, create a new terminal; otherwise, update the existing terminal
                var terminalUpsertResponseWrapper = !IsEditMode
                    ? await TerminalData.DataApi.TerminalCreate(
                        new TerminalModelCreateUpdateRequest(Terminal)) // Call API to create terminal
                    : await TerminalData.DataApi.TerminalUpdate(
                        new TerminalModelCreateUpdateRequest(Terminal)); // Call API to update terminal

                if (terminalUpsertResponseWrapper is { IsSuccess: true, Data: not null })
                {
                    // Update the Terminal property with the response data.
                    Terminal = terminalUpsertResponseWrapper.Data;
                    SwitchLayoutService?.RefreshAsync();

                    NavigateTo(Routes.Terminal.Terminals);
                }
                else
                {
                    // Show error dialog if the API call failed.
                    await ShowDialog(Strings.Error, terminalUpsertResponseWrapper?.Error?.Message ?? string.Empty,
                        false, Strings.Ok, null);
                }

                await RefreshStoreUserIfCurrent();
            });
        }

        /// <summary>
        /// Refreshes the store user if the current terminal matches the store user's terminal.
        /// </summary>
        private async Task RefreshStoreUserIfCurrent()
        {
            var currentTerminalId = Terminal?.TerminalId;
            var userTerminalId = TerminalData.DataApi.StoreUser?.TerminalId;

            if (!string.IsNullOrEmpty(currentTerminalId) &&
                !string.IsNullOrEmpty(userTerminalId) &&
                string.Equals(currentTerminalId, userTerminalId, StringComparison.Ordinal))
            {
                await TerminalData.DataApi.PopulateStoreUser();
            }
        }

        /// <summary>
        /// Builds a dictionary of checkout features based on the selected payment methods.
        /// DO NOT REMOVE THIS METHOD AS THIS IS FOR PHASE 2
        /// </summary>
        /// <returns>A dictionary mapping payment methods to their corresponding checkout features.</returns>
        private Dictionary<PaymentMethodType, HashSet<CheckoutFeature>> BuildCheckoutFeature()
        {
            // Map of payment methods to their corresponding checkout features
            var featureMap = new Dictionary<HashSet<PaymentMethodType>, CheckoutFeature>
            {
                { TipEligiblePaymentMethods, CheckoutFeature.AllowTip },
                { DonationEligiblePaymentMethods, CheckoutFeature.AllowDonation }
            };

            var checkoutFeatures = new Dictionary<PaymentMethodType, HashSet<CheckoutFeature>>();

            foreach (var (methods, feature) in featureMap)
            {
                foreach (var method in methods.Where(method => method != PaymentMethodType.Unknown))
                {
                    if (!checkoutFeatures.TryGetValue(method, out var features))
                    {
                        checkoutFeatures[method] = [feature];
                    }
                    else
                    {
                        features.Add(feature);
                    }
                }
            }

            return checkoutFeatures;
        }

        /// <summary>
        /// Sets the checkout features based on the terminal's configuration.
        /// DO NOT REMOVE THIS METHOD AS THIS IS FOR PHASE 2
        /// </summary>
        private void SetCheckoutFeature()
        {
            TipEligiblePaymentMethods.Clear();
            DonationEligiblePaymentMethods.Clear();

            var checkoutFeatures = Terminal.TerminalConfig.CheckoutFeatures;
            if (checkoutFeatures is null)
                return;

            foreach (var (method, features) in checkoutFeatures)
            {
                if (method == PaymentMethodType.Unknown || !AllowedPaymentMethods.Contains(method))
                    continue;

                if (features.Contains(CheckoutFeature.AllowTip))
                    TipEligiblePaymentMethods.Add(method);

                if (features.Contains(CheckoutFeature.AllowDonation))
                    DonationEligiblePaymentMethods.Add(method);
            }
        }

        /// <summary>
        /// Handles the cancel action, navigating back without saving.
        /// </summary>
        /// <returns>A task representing the asynchronous operation.</returns>
        private void OnCancel()
        {
            NavigateTo(Routes.Terminal.Terminals);
        }

        /// <summary>
        /// Retrieves the available locations asynchronously.
        /// </summary>
        private async Task GetAvailableLocationsAsync()
        {
            await IsBusyFor(async () =>
            {
                //request
                var request = new LocationTreeRequest()
                {
                    Embed = "detail"
                };

                var response = await TerminalData.DataApi.LocationTree(request, returnDetail: true);

                if (response is { IsError: true })
                {
                    await ShowDialog(title: Strings.Error,
                        contentText: response.Error?.Message ?? string.Empty,
                        showNegativeButton: false,
                        positiveBtnText: Strings.Ok,
                        negativeBtnText: null);
                    return;
                }

                // Locations returned by API are the ones user can access.
                UserLocations = response.Data?.ToList() ?? [];

                // Select can still display default location even if user can't access it.
                Locations = UserLocations.ToList();

                // User has not access to default location
                // so adding inaccessible location to the list for UI.
                if (!HasUserDefaultLocationPermission)
                {
                    var inaccessibleLocation = new LocationModel
                    {
                        LocationId = DefaultLocationId,
                        Name = DefaultLocationName,                        
                    };

                    Locations.Add(inaccessibleLocation);
                }

                await InvokeAsync(StateHasChanged);
            });
        }

        /// <summary>
        /// Function to convert a PaymentMethodType to its display string.
        /// </summary>
        private static Func<PaymentMethodType, string> PaymentMethodToDisplayFunc => value =>
            value == PaymentMethodType.Unknown ? string.Empty : value.ToString().ToPascalSplit();

        private void TipEligibleSelectionChanged(List<PaymentMethodType> paymentMethod)
        {
            TipEligiblePaymentMethods = paymentMethod.ToHashSet();
        }

        private void DonationEligibleSelectionChanged(List<PaymentMethodType> paymentMethod)
        {
            DonationEligiblePaymentMethods = paymentMethod.ToHashSet();
        }

        /// <summary>
        /// This method returns the state of AllowChange checkbox, returns true when it is disabled
        /// </summary>
        /// <returns></returns>
        private bool GetAllowChangeCheckboxState()
        {
            return TerminalData.DataApi.StoreUser?.Tenant.Config.AllowChange == false;
        }

        /// <summary>
        /// This method returns the state of ShowChange checkbox ,returns true when it is disabled
        /// </summary>
        /// <returns></returns>
        private bool GetShowChangeCheckboxState()
        {
            // Disabled when tenant does not allow change
            var config = TerminalData.DataApi.StoreUser?.Tenant.Config;

            return (config?.AllowChange == false || config?.ShowChange == false || AllowChange == false);
        }

        /// <summary>
        /// This method sets the AllowChange and ShowChangeDue properties for new terminals
        /// </summary>
        private void SetAllowChangeAndChangeDue()
        {
            if (!IsEditMode)
            {
                AllowChange = TerminalData.DataApi.StoreUser?.Tenant.Config.AllowChange == true;
                ShowChangeDue = TerminalData.DataApi.StoreUser?.Tenant.Config.ShowChange == true;
            }

        }

        /// <summary>
        /// This method will set the CarryOutMode based on the edit or add flow.
        /// </summary>
        private void SetCarryOutMode()
        {
            SelectedCarryOutMode = IsEditMode ? Terminal.TerminalConfig.CarryOutMode : CarryOutMode.Both;
        }

        /// <summary>
        /// This is the helper method to convert CarryOutMode enum to display string.
        /// </summary>
        /// <param name="mode"></param>
        /// <returns></returns>
        private static string CarryOutModeToDisplay(CarryOutMode mode) => mode switch
        {
            CarryOutMode.CarryOut => Strings.Carry_Out,
            CarryOutMode.EatIn => Strings.Eat_In,
            CarryOutMode.Both => Strings.Both,
            _ => mode.ToString()
        };
    }
}