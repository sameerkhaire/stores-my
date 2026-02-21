using System.Data;
using System.Text.RegularExpressions;
using Common.Utility.Models.Transactions;
using Microsoft.AspNetCore.Components;
using MudBlazor;
using Nextended.Core.Extensions;
using SharpCompress;
using StoreApi;
using StoreInterface.Enums;
using StoreInterface.Models.Event;
using StoreInterface.Models.Location;
using StoreInterface.Models.Tenant;
using StoreInterface.Models.Trans;
using StoreInterface.Models.User;
using StoresUI.Shared.Resources;
using StoreUI.Pages.Interfaces;
using StoreUI.Pages.Navigation;
using StoreUI.Pages.Pages.Base;
using StoreUI.Pages.Print;
using StoreUI.Shared.Utils;

namespace StoreUI.Pages.Pages.Transaction
{
    public partial class TransactionsListingPage : AuthPageBase
    {
        #region Variables

        [Inject] public IAppStorageService? SessionStorageService { get; set; }

        [Inject] private IPrintService? PrintService { get; set; }

        [Inject] private ISnackbar? Snackbar { get; set; }

        [Inject] XlsxFileCloner? XlsFileCloner { get; set; }

        public ElementReference tablerecord { get; set; }

        /// <summary>
        /// Indicates whether the page has completed its initialization process.
        /// 
        /// What is this param:
        /// - This private boolean field tracks if the transaction listing page has finished its initial setup and data loading.
        /// 
        /// What is use of this param:
        /// - It is used to prevent certain actions (such as triggering data reloads or UI updates) from occurring before the page is fully initialized.
        /// - Ensures that dependent logic, such as updating records based on date changes, only runs after the initial load.
        /// 
        /// Where it is being used:
        /// - Used in property setters (e.g., <c>StartDate</c> and <c>EndDate</c>) and initialization methods to control when certain logic should execute.
        /// </summary>
        private bool _isInitialized = false;

        /// <summary>
        /// Indicates whether a transaction list fetch operation is currently in progress.
        /// 
        /// What is this param:
        /// - This private boolean field tracks if the application is currently fetching transaction records from the API or data source.
        /// 
        /// What is use of this param:
        /// - It is used to prevent multiple concurrent fetch operations, which could lead to race conditions or redundant API calls.
        /// - Ensures that only one transaction list fetch is active at a time, improving performance and reliability.
        /// 
        /// Where it is being used:
        /// - Used in the <c>GetTransactionRecords</c> method to check and set the fetching state before and after making API calls.
        /// </summary>
        private bool _isTransactionListFetchingInProgress = false;

        /// <summary>
        /// Indicates whether the transaction listing is sorted in descending order.
        /// 
        /// What is use of this param:
        /// - This parameter is used to control the sorting order of transactions 
        /// displayed in the listing.
        /// - If set to <c>true</c>, transactions are shown in descending order (e.g., newest first).
        /// - If set to <c>false</c>, transactions are shown in ascending order (e.g., oldest first).
        /// - It is toggled by the user through the UI to change the sort direction.
        /// - The value is also persisted in filter settings to maintain user preference
        /// across sessions.
        /// </summary>
        private bool IsSortByDescendingOrder = true;

        /// <summary>
        /// Indicates whether there is a validation error for the last 4 digits 
        /// field in the transaction filter.
        /// 
        /// What is use of this param:
        /// - This parameter is used to track if the user has entered an invalid value
        /// in the last 4 digits field (e.g., not exactly 4 digits).
        /// - It controls the display of validation error messages in the UI, helping 
        /// users correct their input before applying filters.
        /// - The value is set during filter validation and reset when the input becomes
        /// valid or filters are cleared.
        /// </summary>
        private bool IsErrorForProperLast4Digit = false;

        /// <summary>
        /// Stores the error message for the last 4 digits field validation in 
        /// the transaction filter.
        ///
        /// What is use of this param:
        /// - This parameter holds the specific error message to display when 
        /// the user enters an invalid value
        ///   in the last 4 digits field (e.g., not exactly 4 digits).
        /// - It is used to provide feedback in the UI, helping users understand 
        /// and correct their input.
        /// - The value is set during filter validation and cleared when the input
        /// becomes valid or filters are reset.
        /// </summary>
        private string IsErrorForProperLast4DigitMsg = string.Empty;

        /// <summary>
        /// This param is bound with the search field loader.
        /// 
        /// triggered when search is in progress.
        /// </summary>
        private bool IsShowLoader = true;

        /// <summary>
        /// This param is bound with the open and hide the filters
        /// drawers.
        /// 
        /// If set true, it will open the drawer.
        /// If set false, it will close the drawer.
        /// </summary>
        private bool OpenFilters = false;


        /// <summary>
        /// Indicates whether any filter is currently applied to the
        /// transaction listing.
        /// 
        /// This parameter is bound to the filter UI in the 
        /// TransactionsListingPage.razor file.
        /// 
        /// It is used to control the display of filtered results and 
        /// UI elements that depend on filter state.
        /// </summary>
        public bool FilterApplied { get; set; }

        /// <summary>
        /// Instance of <see cref="TransactionsApi"/> used to interact 
        /// with transaction-related API endpoints.
        /// 
        /// This parameter is responsible for:
        /// - Fetching transaction records and lists.
        /// - Managing table column selection and filter persistence.
        /// - Providing utility methods for transaction data formatting
        /// and filtering.
        /// 
        /// It acts as the main API service for all transaction operations 
        /// on this page.
        /// </summary>
        private TransactionsApi TransactionApi = new TransactionsApi();

        /// <summary>
        /// Stores the current filter criteria for transaction listing.
        /// 
        /// This parameter is used to:
        /// - Holding all filter values applied by the user (such as date 
        /// range, price, merchant, payment type, etc.).
        /// - Passed the filter criteria to API requests for fetching 
        /// filtered transaction records.
        /// - Persist and restore filter state between sessions using 
        /// storage services.
        /// - Control UI elements that depend on filter state 
        /// (e.g., showing filtered results, enabling/disabling filter 
        /// indicators).
        /// </summary>
        private TransactionFilter Filters = new TransactionFilter();

        /// <summary>
        /// Stores the list of merchants available for transaction 
        /// filtering and selection.
        /// 
        /// Use of this parameter:
        /// - Holds all merchant records fetched from the API for 
        /// the current tenant.
        /// - Used to populate merchant dropdowns and autocomplete 
        /// fields in the transaction filter UI.
        /// - Enables filtering transactions by merchant.
        /// - Provides merchant details for display and selection 
        /// throughout the page.
        /// </summary>
        private List<TenantMerchantModel> MerchantList = new List<TenantMerchantModel>();


        /// <summary>
        /// Stores the current search text entered by the user for 
        /// transaction listing.
        /// 
        /// Use of this param:
        /// - Holds the value typed in the search field for filtering 
        /// transaction records.
        /// - Passed to API requests to fetch transactions matching 
        /// the search criteria.
        /// - Controls the display of filtered results based on user 
        /// input.
        /// </summary>
        private string SearchText = string.Empty;

        /// <summary>
        /// Stores the current page number for the transaction listing.
        /// 
        /// Use of this param:
        /// - Tracks which page of transaction records is currently 
        /// being displayed.
        /// - Used to fetch the correct subset of transactions from 
        /// the API when paginating.
        /// - Controls the pagination UI and navigation between pages.
        /// - Reset to 1 when filters or search criteria are changed 
        /// to show results from the first page.
        /// </summary>
        private int CurrentPage = 1;

        /// <summary>
        /// Stores the number of rows to display per page in the 
        /// transaction listing.
        /// 
        /// Use of this param:
        /// - Controls the pagination size for transaction records.
        /// - Determines how many transactions are shown on each page.
        /// - Passed to API requests to fetch the correct subset 
        /// of transactions.
        /// - Can be adjusted to allow users to view more or fewer 
        /// records per page.
        /// </summary>
        private int RowsPerPage = 10;

        /// <summary>
        /// Stores the total number of pages available for the transaction 
        /// listing.
        /// 
        /// Use of this param:
        /// - Tracks the total number of pages based on the current
        /// filter and search criteria.
        /// - Used to control pagination UI and navigation between 
        /// pages.
        /// - Updated whenever transaction records are fetched from 
        /// the API.
        /// - Ensures correct display of page numbers and enables/disables 
        /// pagination controls.
        /// </summary>
        private int NumberOfPages;

        /// <summary>
        /// Stores the key of the currently selected merchant for transaction 
        /// filtering and selection.
        /// 
        /// Use of this param:
        /// - Holds the unique identifier (key) of the merchant chosen by the 
        /// user in the filter UI.
        /// - Used to filter transaction records by merchant when fetching 
        /// data from the API.
        /// - Passed to <see cref="TransactionFilter"/> and API requests to 
        /// ensure only transactions for the selected merchant are displayed.
        /// - Controls the merchant selection state in the UI and persists 
        /// the selection between sessions.
        /// </summary>
        private string SelectedMerchantKey = string.Empty;

        /// <summary>
        /// Stores the start date for filtering transaction records in the listing.
        /// 
        /// Use of this param:
        /// - Holds the value selected by the user for the start date filter.
        /// - Updates the <see cref="TransactionFilter.StartDate"/> property 
        /// to ensure API requests use the correct filter.
        /// - Triggers <see cref="UpdateRecordsBasedOnFromAndToDate"/> to 
        /// refresh the transaction list whenever the value changes.
        /// - Controls the UI state for date-based filtering.
        /// </summary>
        private DateTime? startDate;
        public DateTime? StartDate
        {
            get { return startDate; }
            set
            {
                startDate = value;
                Filters.StartDate = value;
                if (_isInitialized)
                {
                    UpdateRecordsBasedOnFromAndToDate();
                }
            }
        }

        /// <summary>
        /// Stores the end date for filtering transaction records in the 
        /// listing.
        /// 
        /// Use of this param:
        /// - Holds the value selected by the user for the end date filter.
        /// - Updates the <see cref="TransactionFilter.EndDate"/> property 
        /// to ensure API requests use the correct filter.
        /// - Triggers <see cref="UpdateRecordsBasedOnFromAndToDate"/> to 
        /// refresh the transaction list whenever the value changes.
        /// - Controls the UI state for date-based filtering.
        /// </summary>
        private DateTime? endDate;
        public DateTime? EndDate
        {
            get { return endDate; }
            set
            {
                if (value != null)
                {
                    endDate = new DateTime(value.Value.Year, value.Value.Month, value.Value.Day, 23, 59, 0);
                }
                else
                {
                    endDate = null;
                }
                Filters.EndDate = value;
                if (_isInitialized)
                {
                    UpdateRecordsBasedOnFromAndToDate();
                }
            }
        }

        /// <summary>
        /// Stores the minimum price value entered by the user for 
        /// transaction filtering.
        /// 
        /// Use of this param:
        /// - Holds the value typed in the minimum price field for 
        /// filtering transaction records.
        /// - Used to restrict the transaction listing to records 
        /// with an amount greater than or equal to this value.
        /// - Passed to API requests to fetch transactions matching 
        /// the minimum price criteria.
        /// - Controls the display of filtered results based on user 
        /// input.
        /// </summary>
        private string minimumPrice;
        public string MinimumPrice
        {
            get { return minimumPrice; }
            set
            {
                if (Regex.IsMatch(value, AppStrings.PriceTextFieldRegexTill7Digits) || value.IsEmpty())
                {
                    minimumPrice = value;
                }
            }
        }

        /// <summary>
        /// Stores the maximum price value entered by the user for 
        /// transaction filtering.
        /// 
        /// Use of this param:
        /// - Holds the value typed in the maximum price field for 
        /// filtering transaction records.
        /// - Used to restrict the transaction listing to records 
        /// with an amount less than or equal to this value.
        /// - Passed to API requests to fetch transactions matching 
        /// the maximum price criteria.
        /// - Controls the display of filtered results based on user 
        /// input.
        /// </summary>
        private string maximumPrice;
        public string MaximumPrice
        {
            get { return maximumPrice; }
            set
            {
                if (Regex.IsMatch(value, AppStrings.PriceTextFieldRegexTill7Digits) || value.IsEmpty())
                {
                    maximumPrice = value;
                }
            }
        }

        /// <summary>
        /// Stores the name of the currently selected merchant for 
        /// transaction filtering and selection.
        /// 
        /// Use of this param:
        /// - Holds the merchant name chosen by the user in the filter
        /// UI.
        /// - Used to update <see cref="SelectedMerchantKey"/> by matching
        /// the name to the corresponding merchant in <see cref="MerchantList"/>.
        /// - Enables filtering transactions by merchant and controls the
        /// merchant selection state in the UI.
        /// </summary>
        private string selectedMerchantName = string.Empty;
        public string SelectedMerchantName
        {
            get
            {
                return selectedMerchantName;
            }
            set
            {
                selectedMerchantName = value;
                SelectedMerchantKey = MerchantList.FirstOrDefault(merchant => merchant.MerchantName.Equals(value))?.MerchantKey ?? string.Empty;
            }
        }

        /// <summary>
        /// Stores the currently selected location for transaction filtering
        /// and selection.
        /// 
        /// What is use of this param:
        /// - Holds the location value chosen by the user in the filter UI.
        /// 
        /// - Used to filter transaction records by location when fetching 
        /// data from the API.
        /// 
        /// - Passed to <see cref="TransactionFilter"/> and API requests to 
        /// ensure only transactions for the selected location are displayed.
        /// 
        /// - Controls the location selection state in the UI and persists the
        /// selection between sessions.
        /// </summary>
        private string selectedLocation;
        public string SelectedLocation
        {
            get { return selectedLocation; }
            set { selectedLocation = value; }
        }

        /// <summary>
        /// Stores the list of location IDs selected for transaction filtering.
        /// 
        /// What is use of this param:
        /// - This parameter is used to keep track of the location IDs that the
        /// user has selected in the filter UI.
        /// 
        /// - It enables filtering the transaction listing by specific locations,
        /// ensuring only transactions associated with the selected locations are
        /// displayed.
        /// 
        /// - The list is updated whenever the user changes their location filter
        /// selections and is used in API requests to fetch filtered transaction 
        /// data.
        /// </summary>
        private List<string> LocationIdsList = new();

        /// <summary>
        /// Stores the list of user IDs selected for transaction filtering.
        /// </summary>
        private List<string> UserIdsList = new();

        /// <summary>
        /// Stores the currently selected location options for transaction 
        /// filtering.
        /// 
        /// What is use of this param:
        /// - This parameter holds the set of location values chosen by the
        /// user in the filter UI.
        /// 
        /// - It is used to filter transaction records by multiple locations
        /// when fetching data from the API.
        /// 
        /// - The selected locations are passed to the <see cref="TransactionFilter"/>
        /// and API requests to ensure only transactions for the selected 
        /// locations are displayed.
        /// 
        /// - It controls the location selection state in the UI and persists 
        /// the selection between sessions.
        /// </summary>
        private IEnumerable<string> _selectedLocationOptions = new HashSet<string>();
        private IEnumerable<string> SelectedLocationOptions
        {
            get => _selectedLocationOptions;
            set
            {
                _selectedLocationOptions = value;
                FillLocationsListWithIds(value);
            }
        }

        /// <summary>
        /// Stores the name of the currently selected event for transaction filtering 
        /// and selection.
        /// 
        /// What is use of this param:
        /// - Holds the event value chosen by the user in the filter UI.
        /// 
        /// - Used to filter transaction records by event when fetching data from 
        /// the API.
        /// 
        /// - Passed to <see cref="TransactionFilter"/> and API requests to ensure 
        /// only transactions for the selected event are displayed.
        /// 
        /// - Controls the event selection state in the UI and persists the selection
        /// between sessions.
        /// </summary>
        private string selectedEvent;
        public string SelectedEvent
        {
            get { return selectedEvent; }
            set { selectedEvent = value; }
        }

        /// <summary>
        /// Stores the list of event IDs selected for transaction filtering.
        /// 
        /// What is use of this param:
        /// - This parameter is used to keep track of the event IDs that the 
        /// user has selected in the filter UI.
        /// 
        /// - It enables filtering the transaction listing by specific events, 
        /// ensuring only transactions associated with the selected events are 
        /// displayed.
        /// 
        /// - The list is updated whenever the user changes their event filter 
        /// selections and is used in API requests to fetch filtered transaction
        /// data.
        /// </summary>
        private List<string> EventIdsList = new();

        /// <summary>
        /// Stores the currently selected event options for transaction filtering.
        /// 
        /// What is use of this param:
        /// - This parameter holds the set of event values chosen by the user in 
        /// the filter UI.
        /// 
        /// - It is used to filter transaction records by multiple events when 
        /// fetching data from the API.
        /// 
        /// - The selected events are passed to the <see cref="TransactionFilter"/>
        /// and API requests to ensure only transactions for the selected events 
        /// are displayed.
        /// 
        /// - It controls the event selection state in the UI and persists the 
        /// selection between sessions.
        /// </summary>
        private IEnumerable<string> _selectedEventOptions = new HashSet<string>();
        private IEnumerable<string> SelectedEventOptions
        {
            get => _selectedEventOptions;
            set
            {
                _selectedEventOptions = value;
                FillEventListWithIds(value);
            }
        }

        /// <summary>
        /// Stores the ID of the currently selected terminal for transaction filtering and selection.
        /// 
        /// What is this param:
        /// - This private string field holds the terminal ID chosen by the user in the filter UI.
        /// 
        /// What is use of this param:
        /// - It is used to filter transaction records by terminal when fetching data from the API.
        /// - The value is also persisted in filter settings to maintain user preference across sessions.
        /// 
        /// Where it is being used:
        /// - Used in the <c>SelectedTerminalName</c> property setter to update the selected terminal ID.
        /// - Utilized in filter application and reset logic to manage terminal-based filtering.
        /// </summary>
        private string selectedTerminalId = string.Empty;

        /// <summary>
        /// Stores the name of the currently selected terminal for transaction 
        /// filtering and selection.
        /// 
        /// What is this param:
        /// - This private string field holds the terminal name chosen by the 
        /// user in the filter UI.
        /// 
        /// What is use of this param:
        /// - It is used to update the selected terminal ID by matching the name
        /// to the corresponding terminal in the <see cref="TransactionApi.TerminalsList"/>.
        /// - Enables filtering transactions by terminal and controls the terminal
        /// selection state in the UI.
        /// - The value is also persisted in filter settings to maintain user 
        /// preference across sessions.
        /// 
        /// Where it is being used:
        /// - Used in the <c>SelectedTerminalName</c> property setter to update
        /// the selected terminal ID.
        /// - Utilized in filter application and reset logic to manage terminal-based
        /// filtering.
        /// </summary>
        private string selectedTerminalName = string.Empty;

        public string SelectedTerminalName
        {
            get => selectedTerminalName; 
            set 
            {
                selectedTerminalName = value; 
                selectedTerminalId = TransactionApi.TerminalsList.FirstOrDefault(terminal => terminal.Name.Equals(value, StringComparison.OrdinalIgnoreCase))?.TerminalId ?? string.Empty;
            }
        }

        /// <summary>
        /// Stores the name of the currently selected user for transaction 
        /// filtering and selection.
        /// </summary>
        private UserModel? selectedUser;
        public UserModel? SelectedUser
        {
            get => selectedUser;
            set
            {
                selectedUser = value;               
            }
        }

        private IEnumerable<UserModel> _selectedUserList = new HashSet<UserModel>();
        private IEnumerable<UserModel> SelectedUserList
        {
            get => _selectedUserList;
            set
            {
                _selectedUserList = value;
                FillUsersListWithIds();
            }
        }
        /// <summary>
        /// Stores the currently selected payment status options for 
        /// transaction filtering.
        /// 
        /// Use of this param:
        /// - Holds the set of payment status values chosen by the 
        /// user in the filter UI.
        /// - Used to filter transaction records by payment status 
        /// when fetching data from the API.
        /// - Passed to <see cref="TransactionFilter.SelectedPaymentStatus"/> 
        /// to ensure only transactions matching the selected statuses are displayed.
        /// - Controls the payment status selection state in the UI 
        /// and persists the selection between sessions.
        /// </summary>
        private IEnumerable<string> _selectedPaymentStatusOptions = new HashSet<string>();
        private IEnumerable<string> SelectedPaymentStatusOptions
        {
            get => _selectedPaymentStatusOptions;
            set
            {
                _selectedPaymentStatusOptions = value;
            }
        }

        /// <summary>
        /// Stores the currently selected payment type options for 
        /// transaction filtering.
        /// 
        /// Use of this param:
        /// - Holds the set of payment type values chosen by the user 
        /// in the filter UI.
        /// - Used to filter transaction records by payment type when 
        /// fetching data from the API.
        /// - Passed to <see cref="TransactionFilter.SelectedPaymentType"/> 
        /// to ensure only transactions matching the selected payment 
        /// types are displayed.
        /// - Controls the payment type selection state in the UI and 
        /// persists the selection between sessions.
        /// </summary>
        private IEnumerable<string> _selectedPaymentTypeOptions = new HashSet<string>();
        private IEnumerable<string> SelectedPaymentTypeOptions
        {
            get => _selectedPaymentTypeOptions;
            set
            {
                _selectedPaymentTypeOptions = value;
            }
        }

        /// <summary>
        /// Stores the currently selected card type options for transaction
        /// filtering.
        /// 
        /// Use of this param:
        /// - Holds the set of card type values chosen by the user in the 
        /// filter UI.
        /// - Used to filter transaction records by card type when fetching
        /// data from the API.
        /// - Passed to <see cref="TransactionFilter.SelectedCardType"/> to
        /// ensure only transactions matching the selected card types are
        /// displayed.
        /// - Controls the card type selection state in the UI and persists 
        /// the selection between sessions.
        /// </summary>
        private IEnumerable<string> _selectedCardTypeOptions = new HashSet<string>();
        private IEnumerable<string> SelectedCardTypeOptions
        {
            get => _selectedCardTypeOptions;
            set
            {
                _selectedCardTypeOptions = value;
            }
        }

        /// <summary>
        /// Stores the name of the currently selected payment status for 
        /// transaction filtering and selection.
        /// 
        /// Use of this param:
        /// - Holds the payment status value chosen by the user in the 
        /// filter UI.
        /// - Used to filter transaction records by payment status when 
        /// fetching data from the API.
        /// - Passed to <see cref="TransactionFilter.SelectedPaymentStatus"/> 
        /// to ensure only transactions matching the selected status are
        /// displayed.
        /// - Controls the payment status selection state in the UI and
        /// persists the selection between sessions.
        /// </summary>
        private string selectedPaymentStatus;
        public string SelectedPaymentStatus
        {
            get { return selectedPaymentStatus; }
            set { selectedPaymentStatus = value; }
        }

        /// <summary>
        /// Stores the name of the currently selected payment type for 
        /// transaction filtering and selection.
        /// 
        /// Use of this param:
        /// - Holds the payment type value chosen by the user in the 
        /// filter UI.
        /// - Used to filter transaction records by payment type when 
        /// fetching data from the API.
        /// - Passed to <see cref="TransactionFilter.SelectedPaymentType"/> 
        /// to ensure only transactions matching the selected payment 
        /// type are displayed.
        /// - Controls the payment type selection state in the UI and 
        /// persists the selection between sessions.
        /// </summary>
        private string selectedPaymentType;
        public string SelectedPaymentType
        {
            get { return selectedPaymentType; }
            set { selectedPaymentType = value; }
        }

        /// <summary>
        /// Stores the name of the currently selected card type for 
        /// transaction filtering and selection.
        /// 
        /// Use of this param:
        /// - Holds the card type value chosen by the user in the 
        /// filter UI.
        /// - Used to filter transaction records by card type when 
        /// fetching data from the API.
        /// - Passed to <see cref="TransactionFilter.SelectedCardType"/>
        /// to ensure only transactions matching the selected card type 
        /// are displayed.
        /// - Controls the card type selection state in the UI and persists
        /// the selection between sessions.
        /// </summary>
        private string selectedCardType;
        public string SelectedCardType
        {
            get { return selectedCardType; }
            set { selectedCardType = value; }
        }

        /// <summary>
        /// Stores the transaction ID value entered by the user for 
        /// transaction filtering and selection.
        /// 
        /// Use of this param:
        /// - Holds the transaction ID typed in the filter or search
        /// field for filtering transaction records.
        /// - Used to restrict the transaction listing to records 
        /// with a matching transaction ID.
        /// - Passed to API requests to fetch transactions matching
        /// the transaction ID criteria.
        /// - Controls the display of filtered results based on user
        /// input.
        /// </summary>
        private string _transactionId = string.Empty;
        public string TransactionId
        {
            get => _transactionId;
            set
            {
                if (Regex.IsMatch(value, AppStrings.OnlyAlphaNumericPattern) || value.IsEmpty())
                {
                    _transactionId = value;
                }
            }
        }

        /// <summary>
        /// Stores the last 4 digits of the card number entered by 
        /// the user for transaction filtering and selection.
        /// 
        /// Use of this param:
        /// - Holds the value typed in the last 4 digits field for
        /// filtering transaction records.
        /// - Used to restrict the transaction listing to records 
        /// with a matching card number ending.
        /// - Passed to API requests to fetch transactions matching
        /// the last 4 digits criteria.
        /// - Controls the display of filtered results based on user 
        /// input.
        /// 
        /// What it does:
        /// - Validates that the input contains up to 4 digits or 
        /// is empty.
        /// - Updates the backing field <c>last4Digits</c> only if 
        /// the input is valid.
        /// </summary>
        private string last4Digits;
        public string Last4Digits
        {
            get { return last4Digits; }
            set
            {
                if (Regex.IsMatch(value, @"^\d{0,4}$") || value.IsEmpty())
                {
                    last4Digits = value;
                    if (value.Length == 4)
                    {
                        ResetValidationFlags();
                    }
                }
            }
        }

        /// <summary>
        /// Stores the last name value entered by the user for transaction
        /// filtering and selection.
        /// 
        /// Use of this param:
        /// - Holds the last name typed in the filter or search field for
        /// filtering transaction records.
        /// - Used to restrict the transaction listing to records with a 
        /// matching customer last name.
        /// - Passed to API requests to fetch transactions matching the 
        /// last name criteria.
        /// - Controls the display of filtered results based on user input.
        /// </summary>
        private string lastName;
        public string LastName
        {
            get { return lastName; }
            set { lastName = value; }
        }

        /// <summary>
        /// Stores the value indicating whether only void/refund transactions 
        /// should be shown in the transaction listing.
        /// 
        /// What is use of this param:
        /// - Holds the boolean value set by the user in the filter UI to
        /// restrict the transaction listing to only void or refund transactions.
        /// - Used to filter transaction records by void/refund status when 
        /// fetching data from the API.
        /// - Passed to <see cref="TransactionFilter.VoidRefundOnly"/> 
        /// to ensure only transactions matching the void/refund criteria are displayed.
        /// - Controls the display of filtered results and UI elements 
        /// that depend on this filter state.
        /// </summary>
        private bool voidRefundOnly;
        public bool VoidRefundOnly
        {
            get { return voidRefundOnly; }
            set { voidRefundOnly = value; }
        }

        #endregion

        /// <summary>
        /// Initialized method called when launched the screen.
        /// </summary>
        /// <returns></returns>
        protected override async Task OnAuthenticatedInitializedAsync()
        {
            if (MainLayout != null)
            {
                MainLayout.AppBarTitle = Strings.Transactions;
            }
            await IsBusyFor(async () =>
            {
                await GetMerchantsList();
                await GetLocations();
                await GetEvents();
                await GetTerminals();
                await GetUsers();
                await FetchPreviouslyConfiguredFilters(TransactionApi.SessionStorageKeyForFilters);
                await FetchPreviouslyConfiguredColumnSelection(TransactionApi.SessionStorageKeyForColumns);
                var request = TransactionApi.GetTransactionSearchRequest(CurrentPage, RowsPerPage, SearchText, Filters, IsSortByDescendingOrder);
                
                await GetTransactionRecords(request);

                _isInitialized = true;
                IsSortByDescendingOrder = Filters.IsSortByDescendingOrder;
            });
        }

        #region OnClick Methods

        /// <summary>
        /// Handles the order change (sorting direction) for the 
        /// transaction listing.
        /// 
        /// What is use of this param:
        /// - This method toggles the sorting order (ascending/descending)
        /// of the transaction list.
        /// - It updates the filter's sort order flag and persists
        /// the change in session storage.
        /// - Refreshes the transaction records based on the new 
        /// sort order.
        /// 
        /// From where it is being called:
        /// - Called from the transaction listing page's UI, typically
        /// bound to the sort order button's click event.
        /// 
        /// There are no parameters accepted by this method.
        /// The method has a void return type.
        /// </summary>
        private async void OnClickOfOrderChange()
        {
            IsSortByDescendingOrder = !IsSortByDescendingOrder;
            Filters.IsSortByDescendingOrder = IsSortByDescendingOrder; // This filter flag is for saving in storage service
            await IsBusyFor(async () =>
            {
                var request = TransactionApi.GetTransactionSearchRequest(CurrentPage, RowsPerPage, SearchText, Filters, IsSortByDescendingOrder);
                await GetTransactionRecords(request);
                await SetConfiguredFiltersToSession(TransactionApi.SessionStorageKeyForFilters);
            });
        }

        /// <summary>
        /// Handles the export action for the transaction listing.
        /// 
        /// What is use of this param:
        /// - This method is triggered when the user clicks the 
        /// "Export" button in the transaction listing UI.
        /// - Intended to initiate the export process for the 
        /// currently displayed transaction records, such as 
        /// exporting to CSV, Excel, or other formats.
        /// 
        /// From where it is being called:
        /// - Called from the transaction listing page's UI, 
        /// typically bound to the export button's click event.
        /// 
        /// There are no parameters accepted by this method.
        /// 
        /// The method has a void return type.
        /// </summary>
        private async Task OnClickOfExport()
        {
            if (!(TransactionApi.TransactionsList.Count > 0))
            {
                return;
            }
            var request = TransactionApi.GetTransactionSearchRequest(CurrentPage, RowsPerPage, SearchText, Filters, IsSortByDescendingOrder, true);
            var response = await TransactionApi.GetExportedExcelSheetStream(request);
            if (response.Item1.IsNullOrEmpty())
            {
                var bytesData = response.Item2;
                var memoryStream = new MemoryStream(bytesData ?? []);
                if (memoryStream != null && XlsFileCloner != null && JS != null)
                {
                    var fileName = $"transactions_export_{DateTime.Now:yyyy-MM-dd hh:mm:ss tt}.csv";
                    await XlsFileCloner!.DownloadXlsxAsync(JS, memoryStream, $"{fileName}", "text/csv");
                }
                else
                {
                    if (Snackbar != null)
                    {
                        Snackbar.Configuration.PositionClass = Defaults.Classes.Position.BottomLeft;
                        Snackbar?.Add(message: Strings.ExportFailed, Severity.Error);
                    }
                }
            }
            else
            {
                if (Snackbar != null)
                {
                    Snackbar.Configuration.PositionClass = Defaults.Classes.Position.BottomLeft;
                    Snackbar?.Add(message: response.Item1, Severity.Error);
                }
            }
        }

        ///<summary>
        /// Handles the print action for the transaction listing.
        /// 
        /// What is use of this param:
        /// - This method is triggered when the user clicks the 
        /// "Print List" button in the transaction listing UI.
        /// 
        /// - Intended to initiate the print process for the 
        /// currently displayed transaction records, such as 
        /// sending the list to a printer or generating a
        /// print-friendly view.
        /// 
        /// From where it is being called:
        /// - Called from the transaction listing page's UI, 
        /// typically bound to the print button's click event.
        /// 
        /// There are no parameters accepted by this method.
        /// The method has a void return type.
        /// </summary>
        private async void OnClickOfPrintList()
        {

            if (!(TransactionApi.TransactionsList.Count > 0))
            {
                return;
            }
            await IsBusyFor(async () =>
            {
                var request = TransactionApi.GetTransactionSearchRequest(CurrentPage, RowsPerPage, SearchText, Filters, IsSortByDescendingOrder, true);
                var response = await TransactionApi.CallApiToGetTransactionList(request);
                if (response != null && response.IsSuccess && response.Data != null)
                {
                    TransactionApi.TransactionsListForPrint.Clear();
                    TransactionApi.TransactionsListForPrint.AddRange(response.Data);
                    await InvokeAsync(StateHasChanged);
                    await Task.Delay(1000); // Wait for the print UI to update before printing
                    if (PrintService != null)
                    {
                        await PrintService.PrintAsync();
                    }
                }
            });
        }

        /// <summary>
        /// Handles the email action for the transaction listing.
        ///
        /// What is use of this param:
        /// - This method is triggered when the user clicks the 
        /// "Email" button in the transaction listing UI.
        /// - Intended to initiate the process of emailing the 
        /// currently displayed transaction records, such as 
        /// sending the list to a specified email address.
        ///
        /// From where it is being called:
        /// - Called from the transaction listing page's UI, 
        /// typically bound to the email button's click event.
        ///
        /// There are no parameters accepted by this method.
        ///
        /// The method has a void return type.
        /// </summary>
        private async void OnClickOfEmailList()
        {
            if (!(TransactionApi.TransactionsList.Count > 0))
            {
                return;
            }
            var parameters = new DialogParameters<TransactionsListEmailDialog>
            {
                {dialog => dialog.Request, TransactionApi.GetTransactionSearchRequest(CurrentPage, RowsPerPage, SearchText, Filters, IsSortByDescendingOrder, true)},
                {dialog => dialog.TransactionApi, TransactionApi},
            };
            var options = new DialogOptions()
            {
                BackdropClick = false,
                CloseButton = false,
                NoHeader = true,
                MaxWidth = MaxWidth.Small
                ,
                CloseOnEscapeKey = false,
                FullWidth = true,
                BackgroundClass = "my-custom-class"
            };
            var dialog = await DialogService.ShowAsync<TransactionsListEmailDialog>(string.Empty, parameters, options);
            var result = await dialog.Result;
        }

        /// <summary>
        /// Toggles the visibility of the filter side sheet in
        /// the transaction listing UI.
        /// 
        /// What is use of this method:
        /// - This method is used to open or close the filter 
        /// drawer (side sheet) that allows users to apply 
        /// filters to the transaction listing.
        /// - It updates the <c>OpenFilters</c> boolean property,
        /// which controls the UI state of the filter side sheet.
        ///
        /// From where it is being called:
        /// - Called from the transaction listing page's UI,
        /// typically bound to filter button click events or 
        /// actions that require showing/hiding the filter drawer.
        ///
        /// There are no parameters accepted by this method.
        /// The method has a void return type.
        /// </summary>
        private void ToggleFilterSideSheet()
        {
            OpenFilters = !OpenFilters;
        }

        /// <summary>
        /// Handles the search text change event for the transaction
        /// listing.
        /// 
        /// What is use of this method:
        /// - This method is triggered when the user modifies the 
        /// search field in the transaction listing UI.
        /// - It updates the search text, resets the current page 
        /// to 1, and fetches the filtered transaction records from 
        /// the API.
        /// - Intended to refresh the transaction list based on the 
        /// user's search input.
        ///
        /// From where it is being called:
        /// - Called from the transaction listing page's UI, typically
        /// bound to the search field's change or input event.
        ///
        /// Parameters accepted by this method:
        /// - <paramref name="searchText"/>: The new search text entered
        /// by the user for filtering transaction records.
        /// </summary>
        private async Task OnSearchTextChanged(string searchText)
        {
            try
            {
                IsShowLoader = false;
                SearchText = searchText;
                CurrentPage = 1;
                var request = TransactionApi.GetTransactionSearchRequest(CurrentPage, RowsPerPage, SearchText, Filters, IsSortByDescendingOrder);
                await GetTransactionRecords(request);

                await InvokeAsync(StateHasChanged);
            }
            catch (Exception e)
            {

            }
            finally
            {
                IsShowLoader = true;
            }
        }

        /// <summary>
        /// Returns a comma-separated string of selected values
        /// for multi-selection filter display.
        /// 
        /// What is use of this method:
        /// - Used to format a list of selected filter values 
        /// (such as payment status, payment type, or card type)
        /// into a single string for display or storage.
        /// - Helps in presenting selected options in a readable 
        /// format in the UI or for passing to API requests.
        ///
        /// From where it is being called:
        /// - Called internally when setting filter fields, 
        /// specifically for converting selected options into
        /// a string for the <c>TransactionFilter</c> object.
        ///
        /// Parameters accepted by this method:
        /// - <paramref name="selectedValues"/>: The list of
        /// selected values to be joined into a string.
        ///
        /// The return type of the method:
        /// - Returns a <see cref="string"/> containing the 
        /// comma-separated selected values.
        /// </summary>
        private string GetMultiSelectionString(List<string> selectedValues)
        {
            return $"{string.Join(", ", selectedValues.Select(x => x))}";
        }


        /// <summary>
        /// Searches for merchants by name for use in transaction
        /// filtering.
        /// 
        /// What is use of this method:
        /// - This method is used to provide a filtered list of 
        /// merchant names based on user input, typically for 
        /// autocomplete or dropdown selection in the transaction 
        /// filter UI.
        /// - It enables users to quickly find and select merchants 
        /// when applying filters to the transaction listing.
        ///
        /// From where it is being called:
        /// - Called from the transaction listing page's UI, typically
        /// bound to the merchant search/autocomplete field's input 
        /// or change event.
        ///
        /// What are the parameters that are accepted:
        /// - <paramref name="value"/>: The search text entered by 
        /// the user for filtering merchant names.
        /// - <paramref name="token"/>: A cancellation token for 
        /// managing async operation cancellation.
        ///
        /// What is the return type of the method:
        /// - Returns an <see cref="Task{IEnumerable{string}}"/> 
        /// containing the filtered list of merchant names.
        /// </summary>
        private async Task<IEnumerable<string>> SearchMerchant(string value, CancellationToken token)
        {
            var merchantList = MerchantList;
            if (string.IsNullOrEmpty(value))
            {
                return MerchantList.Select(item => item.MerchantName ?? string.Empty).ToList();
            }
            var filteredMerchant = MerchantList.Select(item => item.MerchantName ?? string.Empty).ToList().Where(x => x.Contains(value, StringComparison.InvariantCultureIgnoreCase)).ToList();
            return filteredMerchant;
        }

        /// <summary>
        /// Searches for terminals by name for use in transaction filtering.
        /// 
        /// What is use of this method:
        /// - This method is used to provide a filtered list of terminal names
        /// based on user input, typically for autocomplete or dropdown selection 
        /// in the transaction filter UI.
        /// 
        /// - It enables users to quickly find and select terminals when applying 
        /// filters to the transaction listing.
        ///
        /// From where it is being called:
        /// - Called from the transaction listing page's UI, typically bound to
        /// the terminal search/autocomplete field's input or change event.
        ///
        /// What are the parameters that are accepted:
        /// <param name="value">
        /// The search text entered by the user for filtering terminal names.
        /// </param>
        /// 
        /// <param name="token">
        /// A cancellation token for managing async operation cancellation.
        /// </param>
        /// 
        /// The return type of the method:
        /// - Returns a <see cref="Task{IEnumerable{string}}"/> containing the
        /// filtered list of terminal names.
        /// </summary>
        private async Task<IEnumerable<string>> SearchTerminal(string value, CancellationToken token)
        {
            var terminalList = TransactionApi.TerminalsList;
            if (string.IsNullOrEmpty(value))
            {
                return TransactionApi.TerminalsList.Select(item => item.Name ?? string.Empty).ToList();
            }
            var filteredTerminals = TransactionApi.TerminalsList.Select(item => item.Name ?? string.Empty).ToList().Where(x => x.Contains(value, StringComparison.InvariantCultureIgnoreCase)).ToList();
            return filteredTerminals;
        }

        /// <summary>
        /// Searches for user by name for use in transaction filtering.
        /// 
        /// What is use of this method:
        /// - This method is used to provide a filtered list of user names
        /// based on user input, typically for autocomplete or dropdown selection 
        /// in the transaction filter UI.
        /// 
        /// - It enables users to quickly find and select users when applying 
        /// filters to the transaction listing.
        /// What are the parameters that are accepted:
        /// <param name="value">
        /// The search text entered by the user for filtering terminal names.
        /// </param>
        /// 
        /// <param name="token">
        /// A cancellation token for managing async operation cancellation.
        /// </param>
        /// 
        /// The return type of the method:
        /// - Returns a <see cref="Task{IEnumerable{UserModel}}"/> containing the
        /// filtered list of user names.
        /// </summary>
        private async Task<IEnumerable<UserModel>> SearchUser(string value, CancellationToken token)
        {
            try
            {
                var userList = TransactionApi.UsersList;
                if (string.IsNullOrEmpty(value))
                {
                    return TransactionApi.UsersList;
                }
                var filteredUsers = TransactionApi.UsersList.Where(item => item.Name.Contains(value, StringComparison.InvariantCultureIgnoreCase));
                return filteredUsers;
            }
            catch(Exception ex)
            {
                Console.WriteLine($"Exception in select user:- {ex.Message}");
                return TransactionApi.UsersList;
            }
        }

        /// <summary>
        /// Closes the filter side sheet in the transaction listing UI.
        /// 
        /// What is use of this method:
        /// - This method is used to close the filter drawer (side sheet) 
        /// and reset filter values to their current state.
        /// - It updates the filter UI state and ensures that the filter
        /// values are restored from the existing filter configuration.
        /// 
        /// From where it is being called:
        /// - Called from the transaction listing page's UI, typically 
        /// bound to the close button or action for the filter drawer.
        /// 
        /// There are no parameters accepted by this method.
        /// The method has a void return type.
        /// </summary>
        private void OnClickOfCloseFilter()
        {
            SetAllFiltersValues(false);
            ToggleFilterSideSheet();
        }


        /// <summary>
        /// Handles the reset action for transaction filters in the
        /// listing UI.
        /// 
        /// What is use of this method:
        /// - This method is used to clear all filter fields and reset
        /// the filter state to default values.
        /// - It ensures that any previously applied filters are removed
        /// and the transaction list is refreshed accordingly.
        /// 
        /// From where it is being called:
        /// - Called from the transaction listing page's UI, typically
        /// bound to the "Reset Filters" button or action.
        /// 
        /// There are no parameters accepted by this method.
        /// The method has a void return type.
        /// </summary>
        private async Task OnClickOfResetFilters()
        {
            ResetFiltersFields();
            FilterApplied = false;
            CurrentPage = 1;
            ToggleFilterSideSheet();
            if (!Filters.Equals(new TransactionFilter()))
            {
                Filters = new TransactionFilter();
                Filters.StartDate = StartDate;
                Filters.EndDate = EndDate;
                await IsBusyFor(async () =>
                {
                    var request = TransactionApi.GetTransactionSearchRequest(CurrentPage, RowsPerPage, SearchText, Filters, IsSortByDescendingOrder);
                    await GetTransactionRecords(request);
                });
            }
            await SetConfiguredFiltersToSession(TransactionApi.SessionStorageKeyForFilters);
            ResetValidationFlags();
        }

        /// <summary>
        /// Handles the apply filters action for the transaction 
        /// listing.
        /// 
        /// What is use of this method:
        /// - This method is used to apply the currently selected 
        /// filter values to the transaction listing.
        /// - It updates the filter state, swaps minimum and maximum
        /// price if needed, sets filter fields, fetches filtered 
        /// transaction records, and persists the filter configuration.
        /// - Ensures the transaction list is refreshed according 
        /// to the applied filters and updates the filter applied state.
        ///
        /// From where it is being called:
        /// - Called from the transaction listing page's UI, typically
        /// bound to the "Apply Filters" button or action in the filter 
        /// drawer.
        ///
        /// There are no parameters accepted by this method.
        /// The method has a void return type.
        /// </summary>
        private async void OnClickOfApplyFilters()
        {
            if (!AllFieldsValid())
            {
                return;
            }
            ToggleFilterSideSheet();
            await IsBusyFor(async () =>
            {
                if (!MinimumPrice.IsNullOrEmpty() && !MaximumPrice.IsNullOrEmpty() && decimal.Parse(MinimumPrice) > decimal.Parse(MaximumPrice))
                {
                    var temp = MinimumPrice;
                    MinimumPrice = MaximumPrice;
                    MaximumPrice = temp;
                }
                SetFiltersFields();
                CurrentPage = 1;
                var request = TransactionApi.GetTransactionSearchRequest(CurrentPage, RowsPerPage, SearchText, Filters, IsSortByDescendingOrder);
                await GetTransactionRecords(request);
                await SetConfiguredFiltersToSession(TransactionApi.SessionStorageKeyForFilters);
            });
            FilterApplied = !(Filters.Equals(new TransactionFilter()));
            await InvokeAsync(StateHasChanged);
        }

        /// <summary>
        /// Handles navigation to the transaction details page for a
        /// specific transaction.
        /// 
        /// What is use of this method:
        /// - This method is used to redirect the user to the details 
        /// view of a selected transaction.
        /// - It constructs the navigation URL using the provided 
        /// transaction ID and initiates navigation.
        /// 
        /// From where it is being called:
        /// - Called from the transaction listing page's UI, typically 
        /// bound to a "View Details" button or link for each transaction.
        /// 
        /// What are the parameters that are accepted:
        /// - <paramref name="transactionId"/>: The unique identifier 
        /// of the transaction to view details for.
        /// </summary>
        private void OnClickOfViewDetails(string transactionId)
        {
            NavigationManager?.NavigateTo(
                Routes.Transaction.TransactionDetails.Replace("{transactionId}", transactionId)
            );
        }


        /// <summary>
        /// Handles the print receipt action for a specific transaction.
        /// 
        /// What is use of this method:
        /// - This method is triggered when the user clicks the "Print Receipt"
        /// button in the transaction listing UI.
        /// - Intended to initiate the print process for the receipt of the 
        /// selected transaction, such as sending the receipt to a printer or
        /// generating a print-friendly view.
        /// 
        /// From where it is being called:
        /// - Called from the transaction listing page's UI, typically bound
        /// to the print receipt button's click event for each transaction.
        /// 
        /// What are the parameters that are accepted:
        /// - <paramref name="transactionId"/>: The unique identifier of the 
        /// transaction for which the receipt should be printed.
        /// 
        /// The method has a void return type.
        /// </summary>
        private async Task OnClickOfPrintReceipt(string transactionId)
        {
            _ = await ShowManagePrinterDialog(transactionId);
        }

        /// <summary>
        /// Handles the email receipt action for a specific transaction.
        /// 
        /// What is use of this method:
        /// - This method is triggered when the user clicks the "Email Receipt"
        /// button in the transaction listing UI.
        /// - Intended to initiate the process of emailing the receipt for the 
        /// selected transaction, such as sending the receipt to a specified 
        /// email address.
        /// 
        /// From where it is being called:
        /// - Called from the transaction listing page's UI, typically bound
        /// to the email receipt button's click event for each transaction.
        /// 
        /// What are the parameters that are accepted:
        /// - <paramref name="transactionId"/>: The unique identifier of the 
        /// transaction for which the receipt should be emailed.
        /// 
        /// The method has a void return type.
        /// </summary>
        private async Task OnClickOfEmailReceipt(string transactionId)
        {
            if (DialogService == null)
                return;

            var parameters = new DialogParameters<EmailReceiptDialog>
            {
                { x => x.TransactionId, transactionId },
            };

            await DialogService.ShowAsync<EmailReceiptDialog>(null, parameters, EmailReceiptDialog.DefaultDialogOptions());
        }

        /// <summary>
        /// Handles the selection change event for transaction table columns.
        /// 
        /// What is use of this method:
        /// - This method is used to update the selection state of a specific
        /// table column in the transaction listing UI.
        /// - It modifies the <c>IsSelected</c> property of the corresponding 
        /// <see cref="TableColumnData"/> object.
        /// - Persists the updated column selection to session storage and 
        /// refreshes the UI.
        ///
        /// From where it is being called:
        /// - Called from the transaction listing page's UI, typically bound 
        /// to the column selection checkbox or toggle event.
        ///
        /// What are the parameters that are accepted:
        /// - <paramref name="column"/>: The table column whose selection state 
        /// is being changed.
        /// - <paramref name="IsSelected"/>: The new selection state (true if
        /// selected, false otherwise).
        /// </summary>
        private async void OnChangeOfColumnSelection(TableColumnData column, bool IsSelected)
        {
            TransactionApi.TableColumnFields.ForEach(tableColumn =>
            {
                if (tableColumn.ColumnType == column.ColumnType)
                {
                    tableColumn.IsSelected = IsSelected;
                }
            });
            await SetConfiguredColumnSelectionsToSession(TransactionApi.SessionStorageKeyForColumns);
            await InvokeAsync(StateHasChanged);
        }

        #endregion

        #region Data Load Methods

        private string GetSortingIcon()
        {
            return IsSortByDescendingOrder ? "Icons.Material.Rounded.ArrowDownward" : "Icons.Material.Rounded.ArrowUpward";
        }

        /// <summary>
        /// Updates the transaction records based on the selected start 
        /// and end date filters.
        /// 
        /// What is use of this method:
        /// - This method is used to refresh the transaction listing 
        /// whenever the user changes the start or end date filter values.
        /// - It constructs a new transaction search request with the 
        /// current filter criteria, including the updated date range, 
        /// and fetches the corresponding transaction records from the API.
        /// - It also persists the updated filter configuration to session 
        /// storage to maintain filter state across sessions.
        ///
        /// From where it is being called:
        /// - Called internally from the <c>StartDate</c> and <c>EndDate</c> 
        /// property setters whenever the date values are changed by the user
        /// in the filter UI.
        ///
        /// There are no parameters accepted by this method.
        /// The method has a void return type.
        /// </summary>
        private async void UpdateRecordsBasedOnFromAndToDate()
        {
            await IsBusyFor(async () =>
            {
                CurrentPage = 1;
                var request = TransactionApi.GetTransactionSearchRequest(CurrentPage, RowsPerPage, SearchText, Filters, IsSortByDescendingOrder);
                request.FromDate = StartDate;
                request.ToDate = EndDate;
                await GetTransactionRecords(request);
                await SetConfiguredFiltersToSession(TransactionApi.SessionStorageKeyForFilters);
            });
        }

        /// <summary>
        /// Loads transaction records for the transaction listing page.
        /// 
        /// What is use of this method:
        /// - This method is used to fetch transaction records from the API 
        /// based on the provided search request.
        /// - It updates the total number of pages available for pagination
        /// and triggers a UI refresh.
        /// 
        /// From where it is being called:
        /// - Called internally from various event handlers and initialization
        /// logic in the transaction listing page, such as when filters are 
        /// applied, search text is changed, or the page is loaded.
        /// 
        /// What are the parameters that are accepted:
        /// - <paramref name="request"/>: The <see cref="TransactionSearchRequest"/>
        /// object containing search and filter criteria for fetching transaction 
        /// records.
        /// 
        /// What is the return type of the method:
        /// - Returns a <see cref="Task"/> representing the asynchronous operation.
        /// </summary>
        private async Task GetTransactionRecords(TransactionSearchRequest request)
        {
            if (_isTransactionListFetchingInProgress)
            {
                return;
            }
            _isTransactionListFetchingInProgress = true;
            var response = await TransactionApi.GetTransactionRecords(request);
            if (response.Item2.IsNullOrEmpty())
            {
                NumberOfPages = response.Item1;
            }
            else
            {
                if (Snackbar != null)
                {
                    Snackbar.Configuration.PositionClass = Defaults.Classes.Position.BottomLeft;
                    Snackbar?.Add(message: response.Item2, Severity.Error);
                }
            }
            await InvokeAsync(StateHasChanged);
            _isTransactionListFetchingInProgress = false;
        }

        /// <summary>
        /// Returns the inverse value of the <c>IsShowLoader</c> flag to 
        /// indicate whether the loader should be displayed in the transaction
        /// listing UI.
        /// 
        /// What is use of this method:
        /// - This method is used to determine the visibility of the 
        /// loader/spinner in the transaction listing page.
        /// - It provides a convenient way to bind the loader state to 
        /// UI elements, ensuring the loader is shown or hidden based on
        /// ongoing operations.
        /// 
        /// From where it is being called:
        /// - Called from the transaction listing page's UI, typically bound 
        /// to loader visibility logic in the .razor file.
        /// 
        /// What is the return type of the method:
        /// - Returns a <see cref="bool"/> indicating whether the loader
        /// should be shown (true) or hidden (false).
        /// </summary>
        public bool GetIsShowLoader()
        {
            return !IsShowLoader;
        }

        /// <summary>
        /// Loads the list of merchants for the current tenant.
        /// 
        /// What is use of this method:
        /// - This method is used to fetch all merchant records associated 
        /// with the current tenant from the API.
        /// - It populates the <c>MerchantList</c> property, which is used 
        /// for merchant selection and filtering in the transaction listing UI.
        /// - Ensures the merchant dropdowns and autocomplete fields are 
        /// up-to-date with available merchants.
        /// 
        /// From where it is being called:
        /// - Called during page initialization in <c>OnAuthenticatedInitializedAsync</c>
        /// to ensure merchant data is loaded when the transaction listing page 
        /// is displayed.
        /// </summary>
        private async Task GetMerchantsList()
        {
            var response = await TerminalData.DataApi.TenantMerchantSearch(new TenantMerchantSearchRequest()
            {
                Limit = int.MaxValue,
                Order = 1,
                Offset = 0,
                IncludeInactive = false,
                TenantId = TerminalData.LocalTerminalConfig.TenantId,
            });
            MerchantList = response?.Data ?? new();
            await InvokeAsync(StateHasChanged);
        }

        /// <summary>
        /// Loads the list of locations for the current tenant.
        /// 
        /// What is use of this param:
        /// - This method is used to fetch all available locations,
        /// including inactive ones, from the backend API.
        /// 
        /// - It populates the locations data used for filtering
        /// or selection in the transaction listing UI.
        /// 
        /// - Ensures the location dropdowns and autocomplete 
        /// fields are up-to-date with available locations.
        /// 
        /// From where it is being called:
        /// - Called during page initialization in 
        /// <c>OnAuthenticatedInitializedAsync</c> to ensure
        /// location data is loaded when the transaction listing
        /// page is displayed.
        /// </summary>
        private async Task GetLocations()
        {
            try
            {
                var errorMessage = string.Empty;
                await IsBusyFor(async () =>
                {
                    var errorMessage = await TransactionApi.GetLocationsList();
                });
                if (errorMessage.IsNullOrEmpty())
                {
                    await InvokeAsync(StateHasChanged);
                }
                else
                {
                    await DialogService.ShowMessageBox(Strings.Error, errorMessage, Strings.Ok);
                }
            }
            catch (Exception ex)
            {
                Console.WriteLine(ex.ToString());
            }
        }

        /// <summary>
        /// Loads the list of events for the current tenant.
        /// 
        /// What is use of this param:
        /// - This method is used to fetch all available events, 
        /// including inactive ones, from the backend API.
        /// 
        /// - It populates the events data used for filtering or 
        /// selection in the transaction listing UI.
        /// 
        /// - Ensures the event dropdowns and autocomplete fields 
        /// are up-to-date with available events.
        /// 
        /// From where it is being called:
        /// - Called during page initialization in 
        /// <c>OnAuthenticatedInitializedAsync</c> to ensure 
        /// event data is loaded when the transaction listing 
        /// page is displayed.
        /// </summary>
        private async Task GetEvents()
        {
            try
            {
                var errorMessage = string.Empty;
                await IsBusyFor(async () =>
                {
                    var errorMessage = await TransactionApi.GetEventsList();
                });
                if (errorMessage.IsNullOrEmpty())
                {
                    await InvokeAsync(StateHasChanged);
                }
                else
                {
                    await DialogService.ShowMessageBox(Strings.Error, errorMessage, Strings.Ok);
                }
            }
            catch (Exception ex)
            {
                Console.WriteLine(ex.ToString());
            }
        }

        /// <summary>
        /// Loads the list of terminals for the current tenant.
        /// 
        /// What is use of this method:
        /// - This method is used to fetch all available terminals, including inactive ones, from the backend API.
        /// - It populates the terminals data used for filtering or selection in the transaction listing UI.
        /// - Ensures the terminal dropdowns and autocomplete fields are up-to-date with available terminals.
        /// 
        /// From where it is being called:
        /// - Called during page initialization in <c>OnAuthenticatedInitializedAsync</c> 
        /// to ensure terminal data is loaded when the transaction listing page is displayed.
        /// </summary>
        private async Task GetTerminals()
        {
            try
            {
                string? errorMessage = await TransactionApi.FetchTerminalsData(TransactionApi.GetTerminalSearchRequest());
                if (errorMessage.IsNullOrEmpty())
                {
                    await InvokeAsync(StateHasChanged);
                }
                else
                {
                    await ShowDialog(Strings.Error, errorMessage ?? Strings.SomethingWentWrongForTerminalsLoad, false, Strings.Ok, null);
                }
            } 
            catch (Exception ex)
            {
                Console.WriteLine(ex.ToString());
            }
        }

        /// <summary>
        /// Loads the list of users for the current tenant
        /// </summary>
        /// <returns></returns>
        private async Task GetUsers()
        {
            try
            {
                string? errorMessage = await TransactionApi.FetchUsersData(TransactionApi.GetUserSearchRequest());
                if (errorMessage.IsNullOrEmpty())
                {
                    await InvokeAsync(StateHasChanged);
                }
                else
                {
                    await ShowDialog(Strings.Error, errorMessage ?? Strings.SomethingWentWrongForTerminalsLoad, false, Strings.Ok, null);
                }
            }
            catch (Exception ex)
            {
                Console.WriteLine(ex.ToString());
            }
        }
        /// <summary>
        /// Returns the display text for a given enum value.
        /// 
        /// What is use of this method:
        /// - This method is used to retrieve the user-friendly
        /// text associated with an enum value, typically for 
        /// displaying in the UI (such as dropdowns, tables, or labels).
        /// - It searches the list of enum-text pairs provided
        /// by the <see cref="TransactionsApi"/> service and returns
        /// the corresponding text for the specified enum value.
        /// 
        /// From where it is being called:
        /// - Called internally from the transaction listing page's UI
        /// and helper methods, wherever enum values need to be 
        /// converted to display text.
        /// 
        /// What are the parameters that are accepted:
        /// - <paramref name="enumData"/>: The enum value for which 
        /// the display text is required.
        /// 
        /// What is the return type of the method:
        /// - Returns a <see cref="string"/> containing the display 
        /// text for the given enum value, or a dash ("-") if no matching 
        /// text is found.
        /// </summary>
        private string GetEnumText<T>(T enumData) where T : Enum
        {
            var method = TransactionApi.GetEnumAndTextList<T>()
                .FirstOrDefault(type => Convert.ToInt32(type.EnumType) == Convert.ToInt32(enumData));
            return method?.EnumText ?? Strings.Dash;
        }

        /// <summary>
        /// Returns the CSS style string for a given transaction status.
        /// 
        /// What is use of this method:
        /// - This method is used to determine the appropriate CSS class
        /// for displaying the transaction status in the UI.
        /// - It maps each <see cref="TransactionStatus"/> value to a 
        /// specific style string for consistent visual representation.
        ///
        /// From where it is being called:
        /// - Called from the transaction listing page's UI, typically 
        /// when rendering the status column for each transaction.
        /// 
        /// What are the parameters that are accepted:
        /// - <paramref name="status"/>: The <see cref="TransactionStatus"/>
        /// value for which the style string is required.
        /// </summary>
        private string GetStatusStyle(TransactionStatus status)
        {
            switch (status)
            {
                case TransactionStatus.Unknown:
                case TransactionStatus.Pending:
                    return "font-12-weight-400 pending-text-yellow-color status-width-restrict";
                case TransactionStatus.Error or TransactionStatus.Declined:
                    return "font-12-weight-400 error-text-red-color status-width-restrict";
                default:
                    return "font-12-weight-400 success-text-green-color status-width-restrict";
            }
        }

        /// <summary>
        /// Returns the display text for a given card type enum value.
        /// 
        /// What is use of this method:
        /// - This method is used to retrieve the user-friendly text 
        /// associated with a <see cref="PaymentMethodSubType"/> card type value,
        /// typically for displaying in the UI (such as dropdowns, tables, or labels).
        /// - It searches the list of card type enum-text pairs provided by the
        /// <see cref="TransactionsApi"/> service and returns the corresponding text 
        /// for the specified card type.
        /// 
        /// From where it is being called:
        /// - Called internally from the transaction listing page's UI and helper 
        /// methods, wherever card type values need to be converted to display text.
        /// 
        /// What are the parameters that are accepted:
        /// - <paramref name="type"/>: The <see cref="PaymentMethodSubType"/> card 
        /// type enum value for which the display text is required.
        /// 
        /// What is the return type of the method:
        /// - Returns a <see cref="string"/> containing the display text for the 
        /// given card type, or a dash ("-") if no matching text is found.
        /// </summary>
        private string GetCardType(PaymentMethodSubType type)
        {
            var cardType = TransactionApi.GetCardTypes().FirstOrDefault(card => Convert.ToInt32(card.EnumType) == Convert.ToInt32(type));
            return cardType?.EnumText ?? Strings.Dash;
        }

        /// <summary>
        /// Returns the latest status message from a transaction's status
        /// history.
        /// 
        /// What is use of this method:
        /// - This method is used to retrieve the most recent status 
        /// message for a transaction, typically for display in the 
        /// transaction listing UI.
        /// - It ensures that if the status history is empty or the 
        /// latest message is missing, a dash ("-") is returned as 
        /// a fallback.
        /// 
        /// From where it is being called:
        /// - Called internally from the transaction listing page's 
        /// UI and helper methods, wherever the latest transaction 
        /// status message needs to be displayed.
        /// 
        /// What are the parameters that are accepted:
        /// - <paramref name="statusHistory"/>: The list of 
        /// <see cref="TransactionStatusModel"/> objects representing
        /// the status history of a transaction.
        /// 
        /// What is the return type of the method:
        /// - Returns a <see cref="string"/> containing the latest
        /// status message, or a dash ("-") if no message is available.
        /// </summary>
        private string GetStatusMessage(List<TransactionStatusModel> statusHistory)
        {
            if (statusHistory.IsNullOrEmpty())
            {
                return Strings.Dash;
            }
            var latestStatus = statusHistory.LastOrDefault();
            return latestStatus == null || latestStatus.Message.IsNullOrEmpty() ? Strings.Dash : latestStatus.Message;
        }

        /// <summary>
        /// Returns the full customer name for a given transaction.
        /// 
        /// What is use of this method:
        /// - This method is used to retrieve and format the customer's
        /// full name (first and last name) from the billing address 
        /// associated with a transaction.
        /// - If the name is missing or empty, it returns a dash ("-") 
        /// as a fallback.
        /// 
        /// From where it is being called:
        /// - Called internally from the transaction listing page's UI 
        /// and helper methods, wherever the customer name needs to be 
        /// displayed.
        /// 
        /// What are the parameters that are accepted:
        /// - <paramref name="transaction"/>: The <see cref="TransactionModel"/>
        /// object containing billing address details.
        /// 
        /// What is the return type of the method:
        /// - Returns a <see cref="string"/> containing the formatted customer 
        /// name, or a dash ("-") if not available.
        /// </summary>
        private string GetCustomerName(TransactionModel transaction)
        {
            var name = $"{transaction?.BillingAddress?.FirstName} {transaction?.BillingAddress?.LastName}";
            return name.Trim().IsNullOrEmpty() ? Strings.Dash : name;
        }

        #endregion

        #region General Methods

        /// <summary>
        /// Handles the page change event for the transaction listing.
        /// 
        /// What is use of this method:
        /// - This method is used to update the current page number and 
        /// fetch the corresponding transaction records from the API.
        /// - It ensures that the transaction list is refreshed according 
        /// to the selected page in the pagination UI.
        /// 
        /// From where it is being called:
        /// - Called from the transaction listing page's UI, typically 
        /// bound to the pagination control's page change event.
        /// 
        /// What are the parameters that are accepted:
        /// - <paramref name="i"/>: The new page number selected by the user.
        /// </summary>
        private async void PageChanged(int i)
        {
            await IsBusyFor(async () =>
            {
                try
                {
                    CurrentPage = i;
                    await IsBusyFor(async () =>
                    {
                        var request = TransactionApi.GetTransactionSearchRequest(CurrentPage, RowsPerPage, SearchText, Filters, IsSortByDescendingOrder);
                        await GetTransactionRecords(request);
                    });
                }
                catch (Exception ex)
                {
                    Console.WriteLine(ex.ToString());
                }
                finally
                {
                    await InvokeAsync(StateHasChanged);
                }
            });
        }

        /// <summary>
        /// Determines whether the checkbox for a table column should
        /// be disabled if only one column is left selected.
        /// 
        /// What is use of this param:
        /// - This method is used to prevent the user from deselecting
        /// the last remaining selected column in the transaction table
        /// column selection UI.
        /// - It ensures that at least one column remains selected at 
        /// all times, maintaining the integrity of the table display.
        ///
        /// From where it is being called:
        /// - Called from the transaction listing page's UI, typically 
        /// bound to the checkbox or toggle control for table column 
        /// selection.
        ///
        /// What are the parameters that are accepted:
        /// - <paramref name="filterOption"/>: The <see cref="TableColumnData"/>
        /// object representing the column whose checkbox state is being 
        /// evaluated.
        ///
        /// What is the return type of the method:
        /// - Returns a <see cref="bool"/> indicating whether the checkbox
        /// should be disabled (true if only one column is selected, false 
        /// otherwise).
        /// </summary>
        private bool DisableCheckBoxIfSingleCheckLeft(TableColumnData filterOption)
        {
            if (filterOption.IsSelected)
            {
                int selectedCount = TransactionApi.TableColumnFields.Count(field => field.IsSelected);
                return selectedCount == 1;
            }
            return false;
        }

        /// <summary>
        /// Resets all filter fields to their default values in the 
        /// transaction listing page.
        /// 
        /// What is use of this param:
        /// - This method is used to clear all filter criteria applied
        /// by the user, restoring the filter fields to their initial
        /// state.
        /// - It ensures that any previously set filters (such as price,
        /// merchant, payment type, card type, transaction ID, last 4 
        /// digits, last name, void/refund only, and date range) are 
        /// removed.
        /// - Prepares the UI for a fresh filter application or to display
        /// unfiltered transaction records.
        ///
        /// From where it is being called:
        /// - Called internally from the transaction listing page's UI, 
        /// typically bound to the "Reset Filters" button or action.
        /// - Invoked when the user wants to clear all filters and view the
        /// default transaction list.
        ///
        /// There are no parameters accepted by this method.
        /// The method has a void return type.
        /// </summary>
        private void ResetFiltersFields()
        {
            MinimumPrice = string.Empty;
            MaximumPrice = string.Empty;
            SelectedMerchantKey = string.Empty;
            SelectedMerchantName = string.Empty;
            SelectedPaymentType = string.Empty;
            SelectedCardType = string.Empty;
            _selectedPaymentStatusOptions = Enumerable.Empty<string>();
            _selectedPaymentTypeOptions = Enumerable.Empty<string>();
            _selectedCardTypeOptions = Enumerable.Empty<string>();
            TransactionId = string.Empty;
            Last4Digits = string.Empty;
            LastName = string.Empty;
            VoidRefundOnly = false;
            _selectedLocationOptions = Enumerable.Empty<string>();
            _selectedEventOptions = Enumerable.Empty<string>();
            selectedTerminalId = string.Empty;
            SelectedTerminalName = string.Empty;
        }

        /// <summary>
        /// Sets the filter fields in the <see cref="Filters"/> object
        /// based on the current UI values.
        /// 
        /// What is use of this param:
        /// - This method is used to update the <see cref="TransactionFilter"/>
        /// object with the latest filter criteria entered or selected
        /// by the user in the transaction listing UI.
        /// - It ensures that all filter fields (such as price, merchant,
        /// payment type, card type, payment status, transaction ID, 
        /// last 4 digits, last name, void/refund only, and date range)
        /// are correctly set before making API requests or persisting 
        /// filter state.
        /// 
        /// From where it is being called:
        /// - Called internally from the transaction listing page's UI logic,
        /// typically before applying filters, fetching transaction records, 
        /// or saving filter configuration to session storage.
        /// </summary>
        private void SetFiltersFields()
        {
            Filters.MinimumPrice = MinimumPrice;
            Filters.MaximumPrice = MaximumPrice;
            Filters.SelectedMerchantKey = SelectedMerchantKey;
            Filters.SelectedPaymentType = SelectedPaymentType;
            Filters.SelectedCardType = SelectedCardType;
            Filters.SelectedPaymentStatus = GetMultiSelectionString([.. SelectedPaymentStatusOptions]);
            Filters.TransactionId = TransactionId;
            Filters.Last4Digits = Last4Digits;
            Filters.LastName = LastName;
            Filters.VoidRefundOnly = VoidRefundOnly;
            Filters.StartDate = StartDate;
            Filters.EndDate = EndDate;
            Filters.LocationIds = string.Join(",", LocationIdsList);
            Filters.EventIds = string.Join(",", EventIdsList);
            Filters.TerminalId = selectedTerminalId;
            Filters.UserId = string.Join(",", UserIdsList);
        }

        /// <summary>
        /// Sets all filter field values in the transaction listing 
        /// page based on the current <see cref="Filters"/> object.
        /// 
        /// What is use of this param:
        /// - This method is used to update all filter-related UI 
        /// fields (such as date range, price, merchant, payment 
        /// type, card type, payment status, transaction ID, 
        /// last 4 digits, last name, and void/refund only) with
        /// the values stored in the <see cref="Filters"/> object.
        /// - It ensures that the filter UI reflects the current 
        /// filter configuration, either when restoring filters 
        /// from session storage or resetting filter values.
        /// 
        /// From where it is being called:
        /// - Called internally from the transaction listing page's
        /// logic, such as when fetching previously configured filters
        /// from session storage or when closing the filter side sheet.
        /// 
        /// What are the parameters that are accepted:
        /// - <paramref name="isSetAllFilters"/>: A boolean value 
        /// indicating whether to set the date filters (<c>true</c> 
        /// to set <c>StartDate</c> and <c>EndDate</c>, <c>false</c> 
        /// to skip setting them).
        /// </summary>
        private void SetAllFiltersValues(bool isSetAllFilters = true)
        {
            if (isSetAllFilters)
            {
                StartDate = Filters.StartDate;
                EndDate = Filters.EndDate;
            }
            MinimumPrice = Filters.MinimumPrice ?? string.Empty;
            MaximumPrice = Filters.MaximumPrice ?? string.Empty;
            SelectedMerchantKey = Filters.SelectedMerchantKey ?? string.Empty;
            if (!SelectedMerchantKey.IsNullOrEmpty())
            {
                SelectedMerchantName = MerchantList.FirstOrDefault(merchant => merchant.MerchantKey.Equals(SelectedMerchantKey))?.MerchantName ?? string.Empty;
            }
            else
            {
                SelectedMerchantName = string.Empty;
            }
            _selectedPaymentStatusOptions = (Filters.SelectedPaymentStatus ?? string.Empty)
                .Split(',', StringSplitOptions.RemoveEmptyEntries | StringSplitOptions.TrimEntries);
            _selectedPaymentTypeOptions = (Filters.SelectedPaymentType ?? string.Empty)
                .Split(',', StringSplitOptions.RemoveEmptyEntries | StringSplitOptions.TrimEntries);
            _selectedCardTypeOptions = (Filters.SelectedCardType ?? string.Empty)
                .Split(',', StringSplitOptions.RemoveEmptyEntries | StringSplitOptions.TrimEntries);
            _selectedLocationOptions = GetListOfLocationNameFromId(Filters.LocationIds ?? string.Empty, TransactionApi.LocationList);
            _selectedEventOptions = GetListOfEventNameFromId(Filters.EventIds ?? string.Empty, TransactionApi.EventsList);
            TransactionId = Filters.TransactionId ?? string.Empty;
            Last4Digits = Filters.Last4Digits ?? string.Empty;
            LastName = Filters.LastName ?? string.Empty;
            VoidRefundOnly = Filters.VoidRefundOnly;
            SelectedUserList = GetListOfUserNameFromId(Filters.UserId ?? string.Empty,TransactionApi.UsersList);
            SelectedTerminalName = TransactionApi.TerminalsList.FirstOrDefault(terminal => terminal.TerminalId.Equals(Filters.TerminalId ?? string.Empty))?.Name ?? string.Empty;
            ResetValidationFlags();
        }

        private IEnumerable<UserModel> GetListOfUserNameFromId(string idsWithComma, List<UserModel> list)
        {
            var dataList = new List<UserModel>();
            var ids = (idsWithComma).Split(',', StringSplitOptions.RemoveEmptyEntries | StringSplitOptions.TrimEntries);
            ids.ForEach(id =>
            {
                var item = list.FirstOrDefault(item => item.UserId == id);
                if (item!=null)
                {
                    dataList.Add(item);
                }
            });
            return dataList;
        }

        /// <summary>
        /// Returns a list of location names corresponding to the provided comma-separated location IDs.
        /// 
        /// What is use of this method:
        /// - This method is used to map a string of comma-separated location IDs to their respective location names from a provided list.
        /// - It helps in displaying user-friendly location names in the UI based on stored or selected location IDs.
        /// 
        /// From where it is being called:
        /// - Called internally when setting filter fields or restoring filter state, specifically to convert stored location IDs to display names.
        /// 
        /// <param name="idsWithComma">A string containing comma-separated location IDs.</param>
        /// <param name="list">A list of <see cref="LocationModel"/> objects to search for matching IDs.</param>
        /// <returns>
        /// Returns an <see cref="IEnumerable{string}"/> containing the location names that match the provided IDs.
        /// </returns>
        /// </summary>
        private IEnumerable<string> GetListOfLocationNameFromId(string idsWithComma, List<LocationModel> list)
        {
            var dataList = new List<string>();
            var ids = (idsWithComma).Split(',', StringSplitOptions.RemoveEmptyEntries | StringSplitOptions.TrimEntries);
            ids.ForEach(id =>
            {
                var name = list.FirstOrDefault(item => item.LocationId == id)?.Name;
                if (!name.IsNullOrEmpty())
                {
                    dataList.Add(name ?? string.Empty);
                }
            });
            return dataList;
        }

        /// <summary>
        /// Returns a list of event names corresponding to the provided comma-separated event IDs.
        /// 
        /// What is use of this method:
        /// - This method is used to map a string of comma-separated event IDs to their respective event names from a provided list.
        /// - It helps in displaying user-friendly event names in the UI based on stored or selected event IDs.
        /// 
        /// From where it is being called:
        /// - Called internally when setting filter fields or restoring filter state, specifically to convert stored event IDs to display names.
        /// 
        /// <param name="idsWithComma">A string containing comma-separated event IDs.</param>
        /// <param name="list">A list of <see cref="EventModel"/> objects to search for matching IDs.</param>
        /// <returns>
        /// Returns an <see cref="IEnumerable{string}"/> containing the event names that match the provided IDs.
        /// </returns>
        /// </summary>
        private IEnumerable<string> GetListOfEventNameFromId(string idsWithComma, List<EventModel> list)
        {
            var dataList = new List<string>();
            var ids = (idsWithComma).Split(',', StringSplitOptions.RemoveEmptyEntries | StringSplitOptions.TrimEntries);
            ids.ForEach(id =>
            {
                var name = list.FirstOrDefault(item => item.EventId == id)?.Name;
                if (!name.IsNullOrEmpty())
                {
                    dataList.Add(name ?? string.Empty);
                }
            });
            return dataList;
        }

        /// <summary>
        /// Loads previously configured transaction filter settings 
        /// from session storage.
        /// 
        /// What is use of this param:
        /// - This method is used to restore the user's previously
        /// applied filter criteria for transactions from session 
        /// storage, ensuring that filter state is retained across 
        /// page reloads or navigation.
        /// - It updates the <c>Filters</c> object with the stored 
        /// filter values and sets all filter-related UI fields 
        /// accordingly.
        /// - It also updates the <c>FilterApplied</c> flag to 
        /// indicate whether any filters are currently active.
        /// 
        /// From where it is being called:
        /// - Called during page initialization in <c>OnAuthenticatedInitializedAsync</c>
        /// to ensure filter state is restored
        ///   when the transaction listing page is displayed.
        /// 
        /// What are the parameters that are accepted:
        /// - <paramref name="key"/>: The session storage key 
        /// used to retrieve the stored filter settings.
        /// </summary>
        private async Task FetchPreviouslyConfiguredFilters(string key)
        {
            try
            {
                Filters = await SessionStorageService!.GetItemAsync<TransactionFilter>(key) ?? new TransactionFilter();
                SetAllFiltersValues();
                FilterApplied = !(Filters.Equals(new TransactionFilter()));
            }
            catch (Exception ex)
            {
                Console.WriteLine(ex);
                Filters = new TransactionFilter();
            }
        }

        /// <summary>
        /// Stores the current transaction filter configuration 
        /// in session storage.
        /// 
        /// What is use of this param:
        /// - This method is used to persist the user's selected 
        /// filter criteria for transactions in the browser's session 
        /// storage.
        /// - It ensures that the filter state is retained across 
        /// page reloads or navigation within the application.
        /// 
        /// From where it is being called:
        /// - Called internally from the transaction listing page's 
        /// logic, typically after filters are applied or updated.
        /// 
        /// What are the parameters that are accepted:
        /// - <paramref name="key"/>: The session storage key used 
        /// to store the filter settings.
        /// </summary>
        private async Task SetConfiguredFiltersToSession(string key)
        {
            try
            {
                await SessionStorageService!.SetItemAsync<TransactionFilter>(key, Filters);
            }
            catch (Exception ex)
            {
                Console.WriteLine(ex);
            }
        }

        /// <summary>
        /// Loads previously configured transaction table column
        /// selection settings from session storage.
        /// 
        /// What is use of this param:
        /// - This method is used to restore the user's previously 
        /// selected table columns for transactions from session 
        /// storage, ensuring that column selection state is retained 
        /// across page reloads or navigation.
        /// - It updates the <c>TableColumnFields</c> property of 
        /// <c>TransactionApi</c> with the stored column selection 
        /// and triggers a UI refresh.
        /// 
        /// From where it is being called:
        /// - Called during page initialization in 
        /// <c>OnAuthenticatedInitializedAsync</c> to ensure column 
        /// selection state is restored when the transaction listing
        /// page is displayed.
        /// 
        /// What are the parameters that are accepted:
        /// - <paramref name="key"/>: The session storage key used 
        /// to retrieve the stored column selection settings.
        /// </summary>
        private async Task FetchPreviouslyConfiguredColumnSelection(string key)
        {
            try
            {
                var tableColumnData = await SessionStorageService!.GetItemAsync<List<TableColumnData>>(key) ?? new();
                if (!tableColumnData.IsNullOrEmpty())
                {
                    TransactionApi.TableColumnFields.Clear();
                    TransactionApi.TableColumnFields.AddRange(tableColumnData);
                    await InvokeAsync(StateHasChanged);
                }
            }
            catch (Exception ex)
            {
                Console.WriteLine(ex);
            }
        }

        /// <summary>
        /// Stores the current transaction table column selection 
        /// configuration in session storage.
        /// 
        /// What is use of this param:
        /// - This method is used to persist the user's selected 
        /// table columns for transactions in the browser's session
        /// storage.
        /// - It ensures that the column selection state is retained
        /// across page reloads or navigation within the application.
        /// 
        /// From where it is being called:
        /// - Called internally from the transaction listing page's 
        /// logic, typically after the user changes the column selection
        /// in the UI.
        /// 
        /// What are the parameters that are accepted:
        /// - <paramref name="key"/>: The session storage key used to 
        /// store the column selection settings.
        /// </summary>
        private async Task SetConfiguredColumnSelectionsToSession(string key)
        {
            try
            {
                await SessionStorageService!.SetItemAsync<List<TableColumnData>>(key, TransactionApi.TableColumnFields);
            }
            catch (Exception ex)
            {
                Console.WriteLine(ex);
            }
        }

        /// <summary>
        /// Validates the filter fields for the transaction listing 
        /// page, specifically the last 4 digits field.
        /// 
        /// What is use of this param:
        /// - This method is used to ensure that the last 4 digits 
        /// field, if entered, contains exactly 4 digits.
        /// - It sets error flags and messages if the validation 
        /// fails, which are used to display validation feedback 
        /// in the UI.
        /// 
        /// From where it is being called:
        /// - Called internally from the transaction listing page's 
        /// logic, typically before applying filters to ensure all 
        /// fields are valid.
        /// 
        /// What is the return type of the method:
        /// - Returns a <see cref="bool"/> indicating whether all 
        /// fields are valid (true if valid, false otherwise).
        /// </summary>
        private bool AllFieldsValid()
        {
            bool isValid = true;
            if (!Last4Digits.IsNullOrEmpty() && Last4Digits.Length != 4)
            {
                IsErrorForProperLast4Digit = true;
                IsErrorForProperLast4DigitMsg = Strings.Last4DigitValidationMsg;
                isValid = false;
            }
            else
            {
                ResetValidationFlags();
            }
            return isValid;
        }

        /// <summary>
        /// Resets the validation flags for the transaction filter 
        /// fields.
        /// 
        /// What is use of this param:
        /// - This method is used to clear any validation error 
        /// flags and messages related to the filter fields, 
        /// specifically the last 4 digits validation.
        /// - It ensures that the UI does not display stale validation
        /// errors after the user has corrected input or when filters are reset.
        /// 
        /// From where it is being called:
        /// - Called internally from the transaction listing page's 
        /// logic, such as when setting all filter values or resetting 
        /// filters.
        /// </summary>
        private void ResetValidationFlags()
        {
            IsErrorForProperLast4Digit = false;
            IsErrorForProperLast4DigitMsg = string.Empty;
        }

        /// <summary>
        /// Returns the local date and time string for a given UTC date.
        /// 
        /// What is use of this param:
        /// - This method is used to convert a UTC <see cref="DateTime"/>
        /// value to the user's local date and time string,
        /// formatted as "MM/dd/yyyy hh:mm:ss tt".
        ///   
        /// - It ensures that all date and time values displayed in the UI
        /// are shown in the user's local time zone, improving readability 
        /// and user experience.
        ///
        /// From where it is being called:
        /// - Called from the transaction listing page's UI and helper 
        /// methods wherever a transaction date/time needs to be displayed
        /// in the user's local time zone.
        ///
        /// <param name="date">
        /// The UTC <see cref="DateTime"/> value to convert to local time.
        /// </param>
        /// 
        /// <returns>
        /// Returns a <see cref="string"/> representing the local date and
        /// time in "MM/dd/yyyy hh:mm:ss tt" format, or a dash ("-") if the 
        /// conversion fails.
        /// </returns>
        private string GetLocalDateTime(DateTime date)
        {
            var localDateAndTime = TerminalData.DataApi.StoreUser.TimeUtcToUser(date);
            return localDateAndTime != null ? localDateAndTime.ToString("MM/dd/yyyy hh:mm tt") : Strings.Dash;
        }

        /// <summary>
        /// Returns the provided data string if it is not null or empty; 
        /// otherwise, returns a dash ("-").
        /// 
        /// What is use of this param:
        /// - This method is used to ensure that when displaying data 
        /// in the UI, a dash ("-") is shown in place of null or empty
        /// values for better user readability.
        ///
        /// From where it is being called:
        /// - Called from the transaction listing page's UI and helper
        /// methods wherever a string value may be null or empty and a
        /// fallback display value is needed.
        ///
        /// <param name="data">
        /// The string data to check for null or empty.
        /// </param>
        /// 
        /// <returns>
        /// Returns the original string if it is not null
        /// or empty; otherwise, returns a dash ("-").
        /// </returns>
        private string GetDataOrDash(string? data)
        {
            if (data != null)
            {
                return data.IsNullOrEmpty() ? Strings.Dash : data;
            }
            else
            {
                return Strings.Dash;
            }
        }

        /// <summary>
        /// Returns the display name of the location associated with the
        /// given transaction.
        /// 
        /// What is use of this method:
        /// - This method is used to obtain the location name for a transaction,
        /// either from the transaction data itself or by looking up the 
        /// location in the loaded location list.
        /// 
        /// From where it is being called:
        /// - Typically called from UI components or services that need to
        /// display the location name for a transaction in transaction-related 
        /// pages.
        /// </summary>
        /// 
        /// <param name="transaction">
        /// The transaction model for which the location name is to be retrieved.
        /// </param>
        /// 
        /// <returns>
        /// Returns a <see cref="string"/> representing the location name 
        /// if available, or a dash ("-") if not found.
        /// </returns>
        private string GetLocationData(TransactionModel transaction)
        {
            return GetDataOrDash(TransactionApi.GetLocationData(transaction));
        }

        /// <summary>
        /// Returns the display name of the event associated with the 
        /// given transaction.
        /// 
        /// What is use of this method:
        /// - This method is used to obtain the event name for a transaction,
        /// either from the transaction data itself or by looking up the
        /// event in the loaded events list.
        /// 
        /// From where it is being called:
        /// - Typically called from UI components or services that need
        /// to display the event name for a transaction in transaction-related
        /// pages.
        /// </summary>
        /// 
        /// <param name="transaction">
        /// The transaction model for which the event name is to be retrieved.
        /// </param>
        /// 
        /// <returns>
        /// Returns a <see cref="string"/> representing the event name if 
        /// available, or a dash ("-") if not found.
        /// </returns>
        private string GetEventData(TransactionModel transaction)
        {
            return GetDataOrDash(TransactionApi.GetEventData(transaction));
        }

        /// <summary>
        /// Returns the display name of the terminal associated with the
        /// given transaction.
        /// 
        /// What is use of this method:
        /// - This method is used to obtain the terminal name for a transaction,
        /// either from the transaction data itself or by looking up the terminal
        /// in the loaded terminals list.
        /// 
        /// From where it is being called:
        /// - Typically called from UI components or services that need to 
        /// display the terminal name for a transaction in transaction-related
        /// pages.
        /// </summary>
        /// <param name="transaction">
        /// The transaction model for which the terminal name is to be retrieved.
        /// </param>
        /// 
        /// <returns>
        /// Returns a <see cref="string"/> representing the terminal name if 
        /// available, or a dash ("-") if not found.
        /// </returns>
        private string GetTerminalData(TransactionModel transaction)
        {
            return GetDataOrDash(TransactionApi.GetTerminalData(transaction));
        }

        /// <summary>
        /// Fills the <c>EventIdsList</c> with event IDs corresponding to the
        /// provided event names.
        /// 
        /// What is use of this param:
        /// - This method is used to map a collection of selected event names 
        /// to their corresponding event IDs.
        /// - It updates the <c>EventIdsList</c> property, which is used for 
        /// filtering transactions by selected events.
        /// 
        /// From where it is being called:
        /// - Called internally when the user selects or changes event filter 
        /// options in the transaction listing UI.
        /// 
        /// <param name="chosenEventsNames">
        /// A collection of event names selected by the user for filtering.
        /// </param>
        /// 
        /// There is no return value as the method updates the <c>EventIdsList</c>
        /// property directly.
        /// </summary>
        private void FillEventListWithIds(IEnumerable<string> chosenEventsNames)
        {
            var nameList = chosenEventsNames?.ToList() ?? new List<string>();
            EventIdsList = TransactionApi.EventsList
                .Where(e => nameList.Contains(e.Name, StringComparer.InvariantCultureIgnoreCase))
                .Select(e => e.EventId)
                .ToList();
        }
        /// <summary>
        /// Fills the <c>LocationIdsList</c> with location IDs corresponding to
        /// the provided location names.
        /// 
        /// What is use of this param:
        /// - This method is used to map a collection of selected location names
        /// to their corresponding location IDs.
        /// - It updates the <c>LocationIdsList</c> property, which is used for
        /// filtering transactions by selected locations.
        /// 
        /// From where it is being called:
        /// - Called internally when the user selects or changes location filter
        /// options in the transaction listing UI.
        /// </summary>
        /// 
        /// <param name="chosenLocationsNames">
        /// A collection of location names selected by the user for filtering.
        /// </param>
        private void FillLocationsListWithIds(IEnumerable<string> chosenLocationsNames)
        {
            var nameList = chosenLocationsNames?.ToList() ?? new List<string>();
            LocationIdsList = TransactionApi.LocationList
                .Where(e => nameList.Contains(e.Name, StringComparer.InvariantCultureIgnoreCase))
                .Select(e => e.LocationId)
                .ToList();
        }

        /// <summary>
        /// Fills the <c>UserIdsList</c> with user IDs corresponding to
        /// the provided user names.
        /// </summary>
        private void FillUsersListWithIds()
        {
            if (SelectedUserList == null || !SelectedUserList.Any())
            {
                UserIdsList = new List<string>();
                return;
            }
            var nameList = SelectedUserList.Select(x=>x.Name).ToList();
            UserIdsList = TransactionApi.UsersList
                .Where(e => nameList.Contains(e.Name, StringComparer.InvariantCultureIgnoreCase))
                .Select(e => e.UserId)
                .ToList();    
        }
        #endregion
    }
}
