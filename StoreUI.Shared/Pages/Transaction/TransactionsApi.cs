using Common.Utility.Models.Transactions;
using EmbeddedApiInterface.Responses;
using EmbeddedApiInterface.Service;
using MudBlazor;
using Nextended.Core.Extensions;
using StoreApi;
using StoreInterface.Enums;
using StoreInterface.Models.Event;
using StoreInterface.Models.Location;
using StoreInterface.Models.Terminal;
using StoreInterface.Models.Trans;
using StoreInterface.Models.User;
using StoresUI.Shared.Resources;
using StoresUI.Shared.Utils;

namespace StoreUI.Pages.Pages.Transaction
{
    public class TransactionsApi
    {
        public TransactionsApi() { }

        /// <summary>
        /// Gets or sets the list of transactions.
        /// 
        /// This property is used to store and manage the collection
        /// of <see cref="TransactionModel"/> objects that represent 
        /// the transactions retrieved from the API or other data sources.
        /// 
        /// It is typically updated when transaction records are fetched 
        /// and is used for displaying transaction data in the UI.
        /// </summary>
        public List<TransactionModel> TransactionsList { get; set; } = [];


        /// <summary>
        /// Gets or sets the list of transactions for printing purposes.
        ///
        /// <para>Use of this param:</para>
        /// This property is used to store and manage the collection of 
        /// <see cref="TransactionModel"/> objects that are specifically
        /// selected or prepared for printing. It allows the application 
        /// to maintain a separate list of transactions that can be formatted 
        /// and sent to a print view or print service, without affecting 
        /// the main transaction list displayed in the UI.
        /// </summary>
        public List<TransactionModel> TransactionsListForPrint { get; set; } = [];

        /// <summary>
        /// Gets or sets the list of locations.
        /// 
        /// <para>What is this param:</para>
        /// This property holds a collection of <see cref="LocationModel"/>
        /// objects representing all available locations.
        /// 
        /// <para>What is use of this param:</para>
        /// It is used to store and manage the list of locations fetched from
        /// the backend API, including both active and inactive locations.
        /// 
        /// <para>Where it is being used:</para>
        /// This property is typically used in UI components or services 
        /// that require location data, such as filter dropdowns or location
        /// selection panels in transaction-related pages.
        /// </summary>
        public List<LocationModel> LocationList { get; set; } = [];

        /// <summary>
        /// Gets or sets the list of events.
        /// 
        /// <para>What is this param:</para>
        /// This property holds a collection of <see cref="EventModel"/> objects
        /// representing all available events.
        /// 
        /// <para>What is use of this param:</para>
        /// It is used to store and manage the list of events fetched from the 
        /// backend API, including both active and inactive events.
        /// 
        /// <para>Where it is being used:</para>
        /// This property is typically used in UI components or services that require
        /// event data, such as filter dropdowns or event selection panels in 
        /// transaction-related pages.
        /// </summary>
        public List<EventModel> EventsList { get; set; } = [];

        /// <summary>
        /// Gets or sets the list of terminals.
        /// 
        /// <para>What is this param:</para>
        /// This property holds a collection of <see cref="TerminalModel"/> objects
        /// representing all available terminals.
        /// 
        /// <para>What is use of this param:</para>
        /// It is used to store and manage the list of terminals fetched from the
        /// backend API, including both active and inactive terminals.
        /// 
        /// <para>Where it is being used:</para>
        /// This property is typically used in UI components or services that require
        /// terminal data, such as filter dropdowns or terminal selection panels in 
        /// transaction-related pages.
        /// </summary>
        public List<TerminalModel> TerminalsList { get; set; } = [];

        /// <summary>
        /// Gets or sets the list of users.
        /// 
        /// /// <para>What is this param:</para>
        /// This property holds a collection of <see cref="UserModel"/> objects
        /// representing all available terminals.
        /// 
        /// <para>What is use of this param:</para>
        /// It is used to store and manage the list of user fetched from the
        /// backend API, including both active and inactive users.
        /// 
        /// <para>Where it is being used:</para>
        /// This property is typically used in UI components or services that require
        /// user data, such as filter dropdowns or user selection panels in 
        /// transaction-related pages.
        /// </summary>
        public List<UserModel> UsersList { get; set; } = [];
        /// <summary>
        /// Gets or sets the session storage key used for storing 
        /// transaction filter settings.
        /// 
        /// This parameter is used to persist the user's selected 
        /// filter criteria for transactions in the browser's session 
        /// storage, allowing the filter state to be retained across 
        /// page reloads or navigation within the application.
        /// </summary>
        public string SessionStorageKeyForFilters = "Transaction-filters";


        /// <summary>
        /// Gets or sets the session storage key used for storing 
        /// transaction table column selection settings.
        /// 
        /// This parameter is used to persist the user's selected 
        /// table columns for transactions in the browser's session 
        /// storage, allowing the column selection state to be retained 
        /// across page reloads or navigation within the application.
        /// </summary>
        public string SessionStorageKeyForColumns = "Transaction-columns";

        /// <summary>
        /// Gets or sets the list of table column fields for the transactions table.
        /// 
        /// This parameter is used to define the available columns that can be displayed
        /// in the transactions table UI. Each <see cref="TableColumnData"/> object specifies
        /// the column's name, type, and whether it is selected for display.
        /// 
        /// The collection allows dynamic configuration of which columns are visible to the user,
        /// supporting user preferences and customization of the transaction table view.
        /// </summary>
        ///      

        public List<TableColumnData> TableColumnFields =
        [
            new () { IsSelected = false, ColumnName = Strings.CustomerName, ColumnType = TransactionsListColumnField.CustomerName },
            new () { IsSelected = true, ColumnName = Strings.TransactionIDAndDateTime, ColumnType = TransactionsListColumnField.TransactionIDAndDateTime},
            new () { IsSelected = true, ColumnName = Strings.User, ColumnType = TransactionsListColumnField.UserId },
            new () { IsSelected = true, ColumnName = Strings.MerchantAccount, ColumnType = TransactionsListColumnField.MerchantAccount },
            new () { IsSelected = true, ColumnName = Strings.Amount, ColumnType = TransactionsListColumnField.Amount },
            new () { IsSelected = true, ColumnName = Strings.ConvenienceFee, ColumnType = TransactionsListColumnField.ConvenienceFee },
            new () { IsSelected = true, ColumnName = Strings.Status, ColumnType = TransactionsListColumnField.Status },
            new () { IsSelected = true, ColumnName = Strings.PaymentType, ColumnType = TransactionsListColumnField.PaymentType },
            new () { IsSelected = false, ColumnName = Strings.EmailAddress, ColumnType = TransactionsListColumnField.EmailAddress },
            new () { IsSelected = false, ColumnName = Strings.Last4, ColumnType = TransactionsListColumnField.Last4 },
            new () { IsSelected = false, ColumnName = Strings.CardType, ColumnType = TransactionsListColumnField.CardType },
            new () { IsSelected = false, ColumnName = Strings.AVSResponse, ColumnType = TransactionsListColumnField.AVSResponse },
            new () { IsSelected = false, ColumnName = Strings.CVVResponse, ColumnType = TransactionsListColumnField.CVVResponse },
            new () { IsSelected = false, ColumnName = Strings.StatusDate, ColumnType = TransactionsListColumnField.StatusDate },
            new () { IsSelected = false, ColumnName = Strings.StatusMessage, ColumnType = TransactionsListColumnField.StatusMessage },
            new () { IsSelected = false, ColumnName = Strings.BillingAddress, ColumnType = TransactionsListColumnField.BillingAddress },
            new () { IsSelected = false, ColumnName = Strings.Location, ColumnType = TransactionsListColumnField.Location },
            new () { IsSelected = false, ColumnName = Strings.Event, ColumnType = TransactionsListColumnField.Event },
            new () { IsSelected = false, ColumnName = Strings.Terminal, ColumnType = TransactionsListColumnField.Terminal },
            new () { IsSelected = false, ColumnName = Strings.Phone, ColumnType = TransactionsListColumnField.Phone },

        ];

        /// <summary>
        /// Retrieves a list of supported card types for transactions.
        /// 
        /// Use of this method:
        /// This method is used to provide a list of available card 
        /// types (such as MasterCard, Visa, Discover, etc.) for filtering 
        /// or displaying transaction data in the UI.
        /// 
        /// Where it is being called:
        /// Typically called from UI components or services that require
        /// a list of card types, such as dropdowns or filter panels in 
        /// the transaction pages.
        /// 
        /// Return type:
        /// Returns a <see cref="List{EnumAndText}"/> containing card type
        /// enum values and their display text.
        /// </summary>
        public List<EnumAndText> GetCardTypes() => new List<EnumAndText>()
        {
            new EnumAndText { EnumType = PaymentMethodSubType.Mc, EnumText = "MasterCard" },
            new EnumAndText { EnumType = PaymentMethodSubType.Visa, EnumText = "Visa" },
            new EnumAndText { EnumType = PaymentMethodSubType.Disc, EnumText = "Discover" },
            new EnumAndText { EnumType = PaymentMethodSubType.Amx, EnumText = "American Express" },
            new EnumAndText { EnumType = PaymentMethodSubType.Jcb, EnumText = "JCB" },
            new EnumAndText { EnumType = PaymentMethodSubType.Diner, EnumText = "Diners Club" },
            new EnumAndText { EnumType = PaymentMethodSubType.Cup, EnumText = "China UnionPay" },
            new EnumAndText { EnumType = PaymentMethodSubType.Maestro, EnumText = "Maestro" }
        };

        /// <summary>
        /// Retrieves the list of locations from the API and updates the 
        /// <see cref="LocationList"/> property.
        /// 
        /// Use of this param:
        /// This method is used to fetch all available locations, including
        /// inactive ones, from the backend API.
        /// 
        /// From where it is being called:
        /// Typically called from UI components or services that require
        /// the list of locations, such as filter dropdowns or location 
        /// selection panels in transaction-related pages.
        /// 
        /// Return type:
        /// Returns a <see cref="Task{string}"/> representing the asynchronous
        /// operation. 
        /// 
        /// The result is an empty string if successful, or an error message if 
        /// the fetch fails.
        /// </summary>
        public async Task<string> GetLocationsList()
        {
            var request = new LocationSearchRequest()
            {
                Offset = 0,
                ReturnCount = true,
                Limit = int.MaxValue,
                Order = 1,
                IncludeInactive = true,
                SearchBy = string.Empty
            };

            Console.WriteLine("\n\nLocations Fetching REQ ==> \n\n" + Utilities.SerializedModelDataToString(request));
            ResponseWrapper<List<LocationModel>> responseWrapper = await TerminalData.DataApi.LocationSearch(request);
            Console.WriteLine("\n\nLocations Fetching RES ==> \n\n" + Utilities.SerializedModelDataToString(responseWrapper));

            if (responseWrapper != null && responseWrapper.IsSuccess && responseWrapper.Data != null)
            {
                LocationList.Clear();
                LocationList.AddRange(responseWrapper.Data);
                return string.Empty;
            }
            else
            {
                return responseWrapper.Error.Errors.First().Message;
            }
        }

        /// <summary>
        /// Retrieves the list of events from the API and updates the 
        /// <see cref="EventsList"/> property.
        /// 
        /// Use of this param:
        /// This method is used to fetch all available events, including
        /// inactive ones, from the backend API.
        /// 
        /// From where it is being called:
        /// Typically called from UI components or services that require
        /// the list of events, such as filter dropdowns or event selection
        /// panels in transaction-related pages.
        /// 
        /// Return type:
        /// Returns a <see cref="Task{string}"/> representing the 
        /// asynchronous operation.
        /// 
        /// The result is an empty string if successful, or an error
        /// message if the fetch fails.
        /// </summary>
        public async Task<string> GetEventsList()
        {
            var request = new EventSearchRequest()
            {
                Offset = 0,
                ReturnCount = true,
                Limit = int.MaxValue,
                Order = 1,
                IncludeInactive = true,
                SearchBy = string.Empty
            };

            Console.WriteLine("\n\nEvents Fetching REQ ==> \n\n" + Utilities.SerializedModelDataToString(request));
            ResponseWrapper<List<EventModel>> responseWrapper = await TerminalData.DataApi.EventSearch(request);
            Console.WriteLine("\n\nEvents Fetching RES ==> \n\n" + Utilities.SerializedModelDataToString(responseWrapper));

            if (responseWrapper != null && responseWrapper.IsSuccess && responseWrapper.Data != null)
            {
                EventsList.Clear();
                EventsList.AddRange(responseWrapper.Data);
                return string.Empty;
            }
            else
            {
                return responseWrapper.Error.Errors.First().Message;
            }
        }

        /// <summary>
        /// Fetches the list of terminals from the API and updates the 
        /// <see cref="TerminalsList"/> property.
        /// 
        /// This method is used to retrieve all available terminals, 
        /// including inactive ones, from the backend API.
        /// 
        /// Typically called from UI components or services that require
        /// the list of terminals, such as filter dropdowns or terminal 
        /// selection panels in transaction-related pages.
        /// </summary>
        /// 
        /// <param name="request">
        /// The <see cref="TerminalSearchRequest"/> object containing 
        /// search and filter criteria for retrieving terminals.
        /// </param>
        /// 
        /// <returns>
        /// Returns a <see cref="Task{string?}"/> representing the 
        /// asynchronous operation. 
        /// 
        /// The result is <c>null</c> if successful, or an error message
        /// if the fetch fails.
        /// </returns>
        public async Task<string?> FetchTerminalsData(TerminalSearchRequest request)
        {
            var response = await TerminalData.DataApi.TerminalSearch(request);
            if (response != null && response.IsSuccess && response.Data != null)
            {
                TerminalsList.Clear();
                TerminalsList.AddRange(response.Data);
                return null;
            }
            else
            {
                return response?.Error?.Errors?.FirstOrDefault()?.Message ?? Strings.SomethingWentWrongForTerminalsLoad;
            }
        }

        /// <summary>
        /// Constructs a <see cref="TerminalSearchRequest"/> object for
        /// searching terminals.
        /// 
        /// This method is used to build a search request for terminals,
        /// applying default criteria such as including inactive terminals
        /// and no search text.
        /// 
        /// Typically called from UI components or services that need to 
        /// fetch a list of terminals, such as terminal listing or filter 
        /// dropdowns in transaction-related pages.
        /// </summary>
        /// 
        /// <returns>
        /// Returns a <see cref="TerminalSearchRequest"/> object containing
        /// the search and filter parameters.
        /// </returns>
        public TerminalSearchRequest GetTerminalSearchRequest()
        {
            return new TerminalSearchRequest()
            {
                Order = 1,
                Limit = int.MaxValue,
                ReturnCount = false,
                IncludeInactive = true,
                SearchBy = string.Empty,
                Offset = 0,
            };
        }
        /// <summary>
        /// Constructs a <see cref="UserSearchRequest"/> object for
        /// searching users.
        /// 
        /// This method is used to build a search request for user,
        /// 
        /// Typically called from UI components or services that need to 
        /// fetch a list of useer, such as user listing or filter 
        /// dropdowns in transaction-related pages.
        /// </summary>
        /// 
        /// <returns>
        /// Returns a <see cref="UserSearchRequest"/> object containing
        /// the search and filter parameters.
        /// </returns>
        public UserSearchRequest GetUserSearchRequest()
        {
            return new UserSearchRequest()
            {
                Order = 1,
                Limit = int.MaxValue,
                ReturnCount = false,
                IncludeInactive = true,
                SearchBy = string.Empty,
                Offset = 0,
            };
        }
        /// <summary>
        /// Constructs a <see cref="TransactionSearchRequest"/> 
        /// object for searching transactions.
        ///
        /// Use of this param:
        /// This method is used to build a search request for 
        /// transactions, applying pagination, search text, and
        /// filter criteria.
        ///
        /// From where it is being called:
        /// Typically called from UI components or services that
        /// need to fetch a filtered and paginated list of transactions,
        /// such as transaction listing pages.
        ///
        /// Parameters accepted:
        /// <paramref name="currentPage"/>: The current page number for pagination.
        /// <paramref name="rowsPerPage"/>: The number of rows to display per page.
        /// <paramref name="searchText"/>: The text to search for in transactions.
        /// <paramref name="filters"/>: The filter criteria to apply to the transaction search.
        ///
        /// Return type:
        /// Returns a <see cref="TransactionSearchRequest"/> 
        /// object containing the search and filter parameters.
        /// </summary>
        public TransactionSearchRequest GetTransactionSearchRequest(
            int currentPage, 
            int rowsPerPage, 
            string searchText, 
            TransactionFilter filters, 
            bool isDescendingOrder,
            bool isFetchAllEntries = false)
        {
            var request = new TransactionSearchRequest
            {
                Offset = isFetchAllEntries ? 0 : Math.Max(0, (currentPage - 1) * rowsPerPage),
                ReturnCount = true,
                Limit = isFetchAllEntries ? int.MaxValue : rowsPerPage,
                Order = isDescendingOrder ? -1 : 1,
                IncludeInactive = true,
                SearchBy = searchText,
            };
            request = GetTransactionRequestWithFilters(filters, request);
            return request;
        }

        /// <summary>
        /// Constructs a <see cref="TransactionSearchRequest"/> object with 
        /// applied filter criteria.
        /// 
        /// Use of this param:
        /// This method is used to apply filter values from a 
        /// <see cref="TransactionFilter"/> to a <see cref="TransactionSearchRequest"/>
        /// object, enabling advanced search and filtering of transaction
        /// records based on user-selected criteria.
        /// 
        /// From where it is being called:
        /// Typically called internally from methods that build or execute
        /// transaction search requests, such as <see cref="GetTransactionSearchRequest"/>.
        /// 
        /// Parameters accepted:
        /// <paramref name="filters"/>: The filter criteria to apply to 
        /// the transaction search.
        /// <paramref name="request"/>: The base search request object to
        /// which filters will be applied.
        /// 
        /// Return type:
        /// Returns a <see cref="TransactionSearchRequest"/> 
        /// object containing the search and filter parameters.
        /// </summary>
        private TransactionSearchRequest GetTransactionRequestWithFilters(TransactionFilter filters, TransactionSearchRequest request)
        {
            var requestWithFilter = request;
            var priceRange = string.Empty;
            if (!filters.MinimumPrice.IsNullOrEmpty() && !filters.MaximumPrice.IsNullOrEmpty())
            {
                requestWithFilter.FromAmount = ConvertStringToDecimal(filters.MinimumPrice ?? string.Empty);
                requestWithFilter.ToAmount = ConvertStringToDecimal(filters.MaximumPrice ?? string.Empty);
            }
            else if (filters.MinimumPrice.IsNullOrEmpty() && !filters.MaximumPrice.IsNullOrEmpty())
            {
                requestWithFilter.FromAmount = ConvertStringToDecimal("");
                requestWithFilter.ToAmount = ConvertStringToDecimal(filters.MaximumPrice ?? string.Empty);
            }
            else if (!filters.MinimumPrice.IsNullOrEmpty() && filters.MaximumPrice.IsNullOrEmpty())
            {
                requestWithFilter.FromAmount = ConvertStringToDecimal(filters.MinimumPrice ?? string.Empty);
                requestWithFilter.ToAmount = decimal.MaxValue;
            }
            requestWithFilter.SearchBy = $"{request.SearchBy} {filters.TransactionId} {priceRange}".Trim();
            requestWithFilter.MerchantKey = filters.SelectedMerchantKey ?? string.Empty;
            requestWithFilter.PaymentMethod = GetFormattedStringForFilter(filters.SelectedPaymentType ?? string.Empty);
            requestWithFilter.PaymentSubType = GetCardTypeStringForFilter(filters.SelectedCardType ?? string.Empty);
            requestWithFilter.TransactionStatuses = GetFormattedStringForFilter(filters.SelectedPaymentStatus ?? string.Empty);
            requestWithFilter.LastFour = filters.Last4Digits ?? string.Empty;
            requestWithFilter.Name = filters.LastName ?? string.Empty;
            requestWithFilter.FromDate = filters.StartDate;
            requestWithFilter.ToDate = filters.EndDate;
            requestWithFilter.LocationIds = filters.LocationIds ?? string.Empty;
            requestWithFilter.EventIds = filters.EventIds ?? string.Empty;
            requestWithFilter.TerminalId = filters.TerminalId ?? string.Empty;
            requestWithFilter.UserId = filters.UserId ?? string.Empty;
            return requestWithFilter;
        }

        /// <summary>
        /// Retrieves transaction records based on the provided search
        /// request.
        /// 
        /// Use of this param:
        /// This method is used to fetch a paginated and filtered list 
        /// of transactions from the API,
        /// updating the <see cref="TransactionsList"/> property with 
        /// the results for display in the UI.
        /// 
        /// From where it is being called:
        /// Typically called from UI components or services that require
        /// transaction data, such as transaction listing pages or data 
        /// refresh actions.
        /// 
        /// Parameters accepted:
        /// <paramref name="request"/>: The <see cref="TransactionSearchRequest"/>
        /// object containing search, filter, and pagination criteria for
        /// retrieving transactions.
        /// 
        /// Return type:
        /// Returns an <see cref="int"/> representing the total number of
        /// pages available for the current search and filter criteria.
        /// </summary>
        public async Task<Tuple<int, string>> GetTransactionRecords(TransactionSearchRequest request)
        {
            int totalPages = 0;
            string errorMessage = string.Empty;
            var response = await CallApiToGetTransactionList(request);
            if (response != null && response.IsSuccess && response.Data != null)
            {
                totalPages = Math.Max(1, (int)Math.Ceiling((double)(response.TotalCount ?? 0) / 10));
                TransactionsList.Clear();
                TransactionsList.AddRange(response.Data);
            }
            else
            {
                errorMessage = response.Error.Errors.First().Message;
            }
            return new Tuple<int, string>(totalPages, errorMessage);
        }

        /// <summary>
        /// Calls the API to retrieve a list of transaction records
        /// based on the provided search request.
        /// 
        /// Use of this param:
        /// This method is used to fetch transaction data from the 
        /// backend API using the specified search and filter criteria.
        /// 
        /// From where it is being called:
        /// Typically called internally from methods that require 
        /// transaction data, such as transaction listing or data 
        /// refresh actions.
        /// 
        /// Parameters accepted:
        /// <paramref name="request"/>: The <see cref="TransactionSearchRequest"/>
        /// object containing search, filter, and pagination criteria 
        /// for retrieving transactions.
        /// 
        /// Return type:
        /// Returns a <see cref="Task{ResponseWrapper{List{TransactionModel}}}"/> 
        /// representing the asynchronous operation to fetch transaction records.
        /// </summary>
        public async Task<ResponseWrapper<List<TransactionModel>>?> CallApiToGetTransactionList(TransactionSearchRequest request)
        {
            var response = await TerminalData.DataApi.TransactionSearch(request);
            return response;
        }

        /// <summary>
        /// Retrieves the exported transaction data as a byte array 
        /// stream in CSV format.
        /// 
        /// Use of this param:
        /// This method is used to export transaction records based 
        /// on the provided search and filter criteria, returning 
        /// the data as a downloadable CSV file stream for reporting
        /// or archival purposes.
        /// 
        /// From where it is being called:
        /// Typically called from UI components or services that 
        /// require exporting transaction data, such as export buttons 
        /// or reporting features in transaction listing pages.
        /// 
        /// Parameters accepted:
        /// <paramref name="request"/>: 
        /// The <see cref="TransactionSearchRequest"/> 
        /// object containing search, filter, and export format criteria
        /// for retrieving transactions.
        /// 
        /// Return type:
        /// Returns a <see cref="Task{byte[]}"/> representing the exported
        /// transaction data as a byte array stream, or <c>null</c> if 
        /// the export fails or no data is available.
        /// </summary>
        public async Task<Tuple<string, byte[]?>> GetExportedExcelSheetStream(TransactionSearchRequest request)
        {
            request.ExportFormat = "csv";
            request.ExportFields = GetExportFieldsForExportSheets();
            var response = await TerminalData.DataApi.TransactionSearchDownload(request, true);
            if (response != null && response.IsSuccess && response.Data != null)
            {
                return new Tuple<string, byte[]?>(string.Empty, response.Data);
            }
            else
            {
                return new Tuple<string, byte[]?>(response?.Error?.Errors?.FirstOrDefault()?.Message ?? Strings.SomethingWentWrong, null);
            }
        }

        /// <summary>
        /// Retrieves a comma-separated string of export field mappings
        /// for the selected columns in the transactions table.
        ///
        /// Use of this param:
        /// This method is used to generate the export field mapping 
        /// string for exporting transaction data to CSV or other formats,
        /// based on the user's selected columns in the transactions 
        /// table UI.
        ///
        /// From where it is being called:
        /// Typically called internally from export-related methods, 
        /// such as <see cref="GetExportedExcelSheetStream"/>, to determine
        /// which fields should be included in the exported transaction 
        /// data.
        ///
        /// Return type:
        /// Returns a <see cref="string"/> containing the comma-separated
        /// export field mappings for the selected columns.
        /// </summary>
        private string GetExportFieldsForExportSheets()
        {
            var exportFields = string.Empty;
            foreach (var column in TableColumnFields)
            {
                if (column.IsSelected)
                {
                    switch (column.ColumnType)
                    {
                        case TransactionsListColumnField.CustomerName : 
                            exportFields += "BillingAddress.FirstName:First Name,BillingAddress.LastName: Last Name,";
                            break;

                        case TransactionsListColumnField.TransactionIDAndDateTime :
                            exportFields += "TransactionId:Transaction Id,";
                            exportFields += "TransactionDate:Transaction Date And Time,";
                            break;

                        case TransactionsListColumnField.UserId:
                            exportFields += "UserName:User Name,UserId:User Id,";
                            break;

                        case TransactionsListColumnField.MerchantAccount :
                            exportFields += "MerchantName:Merchant Account,";
                            break;

                        case TransactionsListColumnField.Amount :
                            exportFields += "Amount: Amount ($),";  
                            break;

                        case TransactionsListColumnField.ConvenienceFee :
                            exportFields += "ConvenienceFee:Convenience Fee ($),";
                            break;

                        case TransactionsListColumnField.Status :
                            exportFields += "Status:Status,";
                            break;

                        case TransactionsListColumnField.PaymentType :
                            exportFields += "PaymentMethod:Payment Type,";
                            break;

                        case TransactionsListColumnField.EmailAddress :
                            exportFields += "CustomerEmail:Email,";
                            break;

                        case TransactionsListColumnField.Last4 :
                            exportFields += "LastFour:Last Four,";
                            break;

                        case TransactionsListColumnField.CardType :
                            exportFields += "PaymentSubType:Card Type,";
                            break;

                        case TransactionsListColumnField.AVSResponse :
                            exportFields += "AvsResponse:AVS Response,";
                            break;

                        case TransactionsListColumnField.CVVResponse :
                            exportFields += "CvvResponse:CVV Response,";
                            break;

                        case TransactionsListColumnField.StatusDate :
                            exportFields += "StatusDate:Status Date,";
                            break;

                        case TransactionsListColumnField.StatusMessage : 
                            exportFields += "StatusMessage:Status Message,";
                            break;

                        case TransactionsListColumnField.BillingAddress :
                            exportFields += "BillingAddress.Address1:Address1,BillingAddress.Address2:Address2,BillingAddress.City:City,BillingAddress.State:State,BillingAddress.PostalCode:PostalCode,BillingAddress.Country:Country,";
                            break;

                        case TransactionsListColumnField.Location:
                            exportFields += "LocationName:Location,";
                            break;

                        case TransactionsListColumnField.Event:
                            exportFields += "EventName:Event,";
                            break;

                        case TransactionsListColumnField.Terminal:
                            exportFields += "TerminalName:Terminal,";
                            break;

                        case TransactionsListColumnField.Phone:
                            exportFields += "CustomerPhone:Phone,";
                            break;
                    }
                }
            }
            return exportFields;
        }

        /// <summary>
        /// Sends transaction records to the user's email address
        /// based on the provided search request.
        /// 
        /// Use of this param:
        /// This method is used to email transaction data to the 
        /// currently logged-in user's email address,
        /// utilizing the search and filter criteria specified in 
        /// the <see cref="TransactionSearchRequest"/>.
        /// 
        /// From where it is being called:
        /// Typically called from UI components or services that 
        /// require emailing transaction data,
        /// such as export or report features in transaction listing pages.
        /// 
        /// Parameters accepted:
        /// <paramref name="request"/>: The <see cref="TransactionSearchRequest"/> object containing
        /// search, filter, and email criteria for sending transaction records.
        /// 
        /// Return type:
        /// Returns a <see cref="Task{bool}"/> indicating whether 
        /// the email was sent successfully.
        /// </summary>
        public async Task<ResponseWrapper<MessageResponse>?> GetTransactionThroughEmail(TransactionSearchRequest request)
        {
            //request.EmailTo = TerminalData.DataApi.StoreUser.Email;
            request.ExportFormat = "csv";
            request.ExportFields = GetExportFieldsForExportSheets();
            var response = await TerminalData.DataApi.TransactionSearchSendEmail(request, true);
            return response;
        }

        /// <summary>
        /// Converts a payment type string into a formatted string 
        /// suitable for filtering transactions.
        /// 
        /// Use of this param:
        /// This method is used to process and format the payment 
        /// type filter value, ensuring it is in the correct format
        /// for transaction search requests.
        /// 
        /// From where it is being called:
        /// Typically called internally from methods that build or
        /// execute transaction search requests, such as 
        /// <see cref="GetTransactionRequestWithFilters"/>.
        /// 
        /// Parameters accepted:
        /// <paramref name="paymentType"/>: The payment type string 
        /// to be formatted for filtering.
        /// 
        /// Return type:
        /// Returns a <see cref="string"/> containing the formatted 
        /// payment type filter value.
        /// </summary>
        private string GetFormattedStringForFilter(string data)
        {
            if (string.IsNullOrWhiteSpace(data))
                return string.Empty;

            var typeList = data
                .Split(',', StringSplitOptions.RemoveEmptyEntries)
                .Select(pt => pt.Replace(" ", ""))
                .Where(pt => !string.IsNullOrEmpty(pt))
                .ToList();

            return string.Join(", ", typeList);
        }

        /// <summary>
        /// Converts a card type string containing card type display names into a
        /// string containing the corresponding card type enum values.
        /// 
        /// Use of this param:
        /// This method is used to process and format the card type filter value,
        /// replacing display names (e.g., "Visa", "MasterCard") with their 
        /// corresponding enum values for transaction search requests.
        /// 
        /// From where it is being called:
        /// Typically called internally from methods that build or execute 
        /// transaction search requests, such as <see cref="GetTransactionRequestWithFilters"/>.
        /// 
        /// Parameters accepted:
        /// <paramref name="cardType"/>: The card type string to be formatted
        /// for filtering. It may contain one or more card type display names.
        /// 
        /// Return type:
        /// Returns a <see cref="string"/> containing the formatted card type
        /// filter value, where display names are replaced with enum values.
        /// </summary>
        private string GetCardTypeStringForFilter(string cardType)
        {
            GetCardTypes().ForEach(card =>
            {
                if (cardType.Contains(card.EnumText, StringComparison.OrdinalIgnoreCase))
                {
                    cardType = cardType.Replace(card.EnumText, card.EnumType.ToString(), StringComparison.OrdinalIgnoreCase);
                }
            });
            return cardType;
        }

        /// <summary>
        /// Retrieves a list of enum values and their display text 
        /// for a given enum type.
        /// 
        /// Use of this param:
        /// This method is used to generate a list of enum values 
        /// and their corresponding display text, which can be 
        /// utilized for populating dropdowns, filter panels, 
        /// or other UI elements that require a user-friendly 
        /// representation of enum values.
        /// 
        /// From where it is being called:
        /// Typically called from UI components or services that
        /// need to display or process enum values, such as filter
        /// controls or selection lists in transaction-related pages.
        /// 
        /// Return type:
        /// Returns a <see cref="List{EnumAndText}"/> containing the 
        /// enum values and their display text.
        /// </summary>
        public List<EnumAndText> GetEnumAndTextList<T>() where T : Enum
        {
            var enumAndTextList = Enum.GetValues(typeof(T))
                .Cast<T>()
                .Select(e => new EnumAndText
                {
                    EnumType = e,
                    EnumText = System.Text.RegularExpressions.Regex.Replace(
                        e.ToString(),
                        "(?<!^)([A-Z])",
                        " $1"
                    )
                })
                .Where(et => !et.EnumText.Contains("Unknown", StringComparison.OrdinalIgnoreCase))
                .ToList();
            return enumAndTextList;
        }

        /// <summary>
        /// Converts a list of enum display texts to their corresponding 
        /// enum values.
        /// 
        /// Use of this param:
        /// This method is used to map user-friendly enum display texts 
        /// (such as those shown in dropdowns or filter panels) back to 
        /// their corresponding enum values, enabling conversion from UI
        /// selections to strongly-typed enum values for further processing
        /// or filtering.
        /// 
        /// From where it is being called:
        /// Typically called from UI components or services that need to
        /// convert user-selected display texts into enum values, such
        /// as when applying filters or processing form submissions 
        /// in transaction-related pages.
        /// 
        /// Parameters accepted:
        /// <paramref name="enumTexts"/>: A list of display texts representing 
        /// enum values to be converted.
        /// 
        /// Return type:
        /// Returns a <see cref="List{T}"/> containing the enum values that
        /// correspond to the provided display texts.
        /// </summary>
        public string GetEnumValuesFromTexts<T>(List<string> enumTexts) where T : struct, Enum
        {
            var result = new List<T>();
            foreach (var enumText in enumTexts)
            {
                foreach (var value in Enum.GetValues(typeof(T)).Cast<T>())
                {
                    var formatted = System.Text.RegularExpressions.Regex.Replace(
                        value.ToString(),
                        "(?<!^)([A-Z])",
                        " $1"
                    );
                    if (string.Equals(formatted, enumText, StringComparison.OrdinalIgnoreCase))
                    {
                        result.Add(value);
                        break;
                    }
                }
            }
            return string.Join(", ", result.Select(e => e.ToString()));
        }
        
        // Converts a string to decimal, returns 0 if conversion fails.
        private decimal ConvertStringToDecimal(string value)
        {
            if (value.IsNullOrEmpty())
                return 0m;
            if (decimal.TryParse(value, out var result))
                return result;
            return 0m;
        }

        /// <summary>
        /// Retrieves the display name of the location associated with the 
        /// given transaction.
        /// 
        /// Use of this method:
        /// This method is used to obtain the location name for a transaction,
        /// either from the transaction data itself or by looking up the 
        /// location in the loaded location list.
        /// 
        /// From where it is being called:
        /// Typically called from UI components or services that need to 
        /// display the location name for a transaction in transaction-related
        /// pages.
        /// </summary>
        /// 
        /// <param name="transaction">
        /// The transaction model for which the location name is to be retrieved.
        /// </param>
        /// 
        /// <returns>
        /// Returns a <see cref="string"/> representing the location name if 
        /// available, or a dash ("-") if not found.
        /// </returns>
        public string? GetLocationData(TransactionModel transaction)
        {
            if (!transaction.LocationName.IsNullOrEmpty())
            {
                return transaction.LocationName;
            }
            if (transaction.LocationId.IsNullOrEmpty())
            {
                return Strings.Dash;
            }
            var locationData = LocationList.FirstOrDefault(location => transaction.LocationId == location.LocationId);
            return locationData?.Name;
        }

        /// <summary>
        /// Retrieves the display name of the event associated with the 
        /// given transaction.
        /// 
        /// Use of this method:
        /// This method is used to obtain the event name for a transaction,
        /// either from the transaction data itself or by looking up the 
        /// event in the loaded events list.
        /// 
        /// From where it is being called:
        /// Typically called from UI components or services that need to 
        /// display the event name for a transaction in transaction-related
        /// pages.
        /// </summary>
        /// <param name="transaction">
        /// The transaction model for which the
        /// event name is to be retrieved.
        /// </param>
        /// 
        /// <returns>
        /// Returns a <see cref="string"/> representing the event name if 
        /// available, or a dash ("-") if not found.
        /// </returns>
        public string? GetEventData(TransactionModel transaction)
        {
            if (!transaction.EventName.IsNullOrEmpty())
            {
                return transaction.EventName;
            }
            if (transaction.EventId.IsNullOrEmpty())
            {
                return Strings.Dash;
            }
            var eventData = EventsList.FirstOrDefault(_event => transaction.EventId == _event.EventId);
            return eventData?.Name;
        }

        /// <summary>
        /// Retrieves the display name of the terminal associated with the
        /// given transaction.
        /// 
        /// Use of this method:
        /// This method is used to obtain the terminal name for a transaction,
        /// either from the transaction data itself or by looking up the 
        /// terminal in the loaded terminals list.
        /// 
        /// From where it is being called:
        /// Typically called from UI components or services that need to display
        /// the terminal name for a transaction in transaction-related pages.
        /// </summary>
        /// 
        /// <param name="transaction">
        /// The transaction model for which the terminal name is to be retrieved.
        /// </param>
        /// 
        /// <returns>
        /// Returns a <see cref="string"/> representing the terminal name if
        /// available, or a dash ("-") if not found.
        /// </returns>
        public string? GetTerminalData(TransactionModel transaction)
        {
            if (!transaction.TerminalName.IsNullOrEmpty())
            {
                return transaction.TerminalName;
            }
            if (transaction.EventId.IsNullOrEmpty())
            {
                return Strings.Dash;
            }
            var terminalData = TerminalsList.FirstOrDefault(_terminal => transaction.TerminalId == _terminal.TerminalId);
            return terminalData?.Name;
        }

        /// <summary>
        /// Retrieves the display name of the user associated with the
        /// given transaction.
        /// </summary>
        public async Task<string?> FetchUsersData(UserSearchRequest request)
        {
            var response = await TerminalData.DataApi.UserSearch(request);
            if (response != null && response.IsSuccess && response.Data != null)
            {
                UsersList.Clear();
                UsersList.AddRange(response.Data);
                return null;
            }
            else
            {
                return response?.Error?.Errors?.FirstOrDefault()?.Message ?? Strings.SomethingWentWrongLoadingUser;
            }
        }
    }

    public class EnumAndText
    {
        public string EnumText { get; set; } = string.Empty;
        public Enum EnumType { get; set; }
        public int EnumTypeValue { get; set; }
    }

    public class TableColumnData
    {
        public TransactionsListColumnField ColumnType { get; set; }
        public string ColumnName { get; set; } = string.Empty;
        public bool IsSelected { get; set; } = false;
    }
}
