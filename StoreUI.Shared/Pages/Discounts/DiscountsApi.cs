using StoreApi;
using StoreInterface.Enums;
using StoreInterface.Models.Discount;
using StoresUI.Shared.Resources;
using StoresUI.Shared.Utils;

namespace StoreUI.Pages.Pages.Discounts
{
    public class DiscountsApi
    {
        /// <param name="Discounts">
        /// The list of DiscountModel objects representing the discounts
        /// currently loaded or managed by the API.
        /// 
        /// This property is used to store and access the collection of 
        /// discounts retrieved from the backend, allowing the UI layer
        /// to display, update, or manipulate the list as needed.
        /// </param>
        public List<DiscountModel> Discounts { get; set; } = new List<DiscountModel>();

        /// <summary>
        /// Creates a DiscountSearchRequest object to search for 
        /// discounts based on the current page, number of rows 
        /// per page, and search text.
        /// 
        /// This method is called from the UI layer when fetching
        /// or refreshing the list of discounts.
        /// </summary>
        /// 
        /// <param name="currentPage">
        /// The current page number for pagination. Used to calculate
        /// the offset for the search request.
        /// </param>
        /// 
        /// <param name="rowsPerPage">
        /// The number of discount records to return per page. 
        /// Used to set the limit for the search request.
        /// </param>
        /// 
        /// <param name="searchText">
        /// The text to search for in discount records. 
        /// Used to filter the search results.
        /// </param>
        /// 
        /// <returns>
        /// Returns a DiscountSearchRequest object configured with the
        /// specified pagination and search parameters.
        /// </returns>
        public DiscountSearchRequest GetDiscountSearchRequest(
            int currentPage,
            int rowsPerPage,
            string searchText
        )
        {
            var request = new DiscountSearchRequest
            {
                Order = 1,
                ReturnCount = true,
                Limit = rowsPerPage,
                SearchBy = searchText,
                IncludeInactive = true,
                Offset = Math.Max(0, (currentPage - 1) * rowsPerPage),
            };
            return request;
        }

        /// <summary>
        /// Fetches all discount records from the API based on the
        /// provided search request.
        /// 
        /// This method is called from the UI layer when loading
        /// or refreshing the list of discounts.
        /// </summary>
        /// 
        /// <param name="request">
        /// The DiscountSearchRequest object containing pagination,
        /// search, and filter parameters for retrieving discounts.
        /// </param>
        /// 
        /// <returns>
        /// Returns the total number of pages available for the 
        /// current search criteria.
        /// </returns>
        public async Task<int> GetAllDiscountRecords(DiscountSearchRequest request)
        {
            int totalPages = 0;
            var response = await TerminalData.DataApi.DiscountSearch(request);
            if (response != null && response.IsSuccess && response.Data != null)
            {
                totalPages = Math.Max(1, (int)Math.Ceiling((double)(response.TotalCount ?? 0) / 10));
                Discounts.Clear();
                Discounts.AddRange(response.Data);
            }
            return totalPages;
        }

        /// <summary>
        /// Creates a DiscountIdRequest object using the provided
        /// discountId.
        /// 
        /// This method is used to prepare a request object for API
        /// calls that require a discount identifier,
        /// such as fetching or deleting a specific discount.
        /// 
        /// It is called from methods like GetDiscountDetails and
        /// DeleteDiscount within this class.
        /// </summary>
        /// 
        /// <param name="discountId">
        /// The unique identifier of the discount to be used in the
        /// request.
        /// </param>
        /// 
        /// <returns>
        /// Returns a DiscountIdRequest object initialized with the
        /// specified discountId.
        /// </returns>
        public DiscountIdRequest GetDiscountIdRequest(string discountId)
        {
            var request = new DiscountIdRequest() { DiscountId = discountId };
            return request;
        }

        /// <summary>
        /// Retrieves the details of a specific discount using its unique
        /// identifier.
        /// 
        /// This method is called from the UI layer when detailed information
        /// about a discount is required, such as when viewing or editing a
        /// discount.
        /// </summary>
        /// 
        /// <param name="discountId">
        /// The unique identifier of the discount whose details are to be fetched.
        /// </param>
        /// 
        /// <returns>
        /// Returns a DiscountModel object containing the details of the specified
        /// discount if found; otherwise, returns null.
        /// </returns>
        public async Task<DiscountModel?> GetDiscountDetails(string discountId)
        {
            var request = GetDiscountIdRequest(discountId);
            var response = await TerminalData.DataApi.DiscountGet(request);
            if (response != null && response.IsSuccess && response.Data != null)
            {
                return response.Data;
            }
            else
            {
                return null;
            }
        }

        /// <summary>
        /// Creates a DiscountCreateUpdateRequest object from the provided
        /// DiscountModel.
        /// 
        /// This method is used to prepare a request object for creating 
        /// or updating a discount record via the API.
        /// 
        /// It is called from the UpdateDiscount method within this class.
        /// </summary>
        /// 
        /// <param name="discount">
        /// The DiscountModel containing the details of the discount to 
        /// be created or updated.
        /// </param>
        /// 
        /// <returns>
        /// Returns a DiscountCreateUpdateRequest object populated with 
        /// the values from the provided DiscountModel.
        /// </returns>
        public DiscountCreateUpdateRequest GetCreateOrUpdateDiscountRequest(DiscountModel discount)
        {
            var request = new DiscountCreateUpdateRequest
            {
                Active = discount.Active,
                Amount = discount.Amount,
                Codes = discount.Codes,
                Description = discount.Description,
                DiscountId = discount.DiscountId,
                EndDate = discount.EndDate,
                MaxDiscount = discount.MaxDiscount,
                MinimumTransactionAmount = discount.MinimumTransactionAmount,
                Name = discount.Name,
                Percentage = discount.Percentage,
                StartDate = discount.StartDate,
            };
            return request;
        }

        /// <summary>
        /// Updates an existing discount or creates a new one using the 
        /// provided DiscountModel.
        /// 
        /// This method is called from the UI layer when a discount is
        /// being created or updated.
        /// </summary>
        /// 
        /// <param name="discount">
        /// The DiscountModel containing the details of the discount to
        /// be created or updated.
        /// </param>
        /// 
        /// <returns>
        /// Returns the updated DiscountModel object as returned by the 
        /// API if the operation is successful; 
        /// otherwise, returns the original DiscountModel passed to the 
        /// method.
        /// </returns>
        public async Task<DiscountModel> UpdateDiscount(DiscountModel discount)
        {
            var request = GetCreateOrUpdateDiscountRequest(discount);
            var response = await TerminalData.DataApi.DiscountUpdate(request);
            if (response != null && response.IsSuccess && response.Data != null)
            {
                return response.Data;
            }
            else
            {
                return discount;
            }
        }

        ///<summary>
        /// Deletes a discount record using the provided DiscountModel.
        /// 
        /// This method is called from the UI layer when a user requests
        /// to delete a discount.
        /// 
        /// After successful deletion, it refreshes the list of discounts
        /// based on the current page, rows per page, and search text.
        /// </summary>
        /// 
        /// <param name="discount">
        /// The DiscountModel representing the discount to be deleted.
        /// </param>
        /// 
        /// <param name="currentPage">
        /// The current page number for pagination. Used to fetch the
        /// updated list after deletion.
        /// </param>
        /// 
        /// <param name="rowsPerPage">
        /// The number of discount records to return per page. 
        /// Used to fetch the updated list after deletion.
        /// </param>
        /// 
        /// <param name="searchText">
        /// The text to search for in discount records. 
        /// Used to filter the updated list after deletion.
        /// </param>
        public async Task DeleteDiscount(
            DiscountModel discount,
            int currentPage,
            int rowsPerPage,
            string searchText
        )
        {
            var request = GetDiscountIdRequest(discount.DiscountId);
            var response = await TerminalData.DataApi.DiscountDelete(request);
            if (response != null && response.IsSuccess && response.Data != null)
            {
                await GetAllDiscountRecords(GetDiscountSearchRequest(currentPage, rowsPerPage, searchText));
            }
        }

        /// <summary>
        /// Determines the current status of a discount 
        /// (Future, Active, or Expired) based on its start and end dates.
        /// 
        /// This method is used to display the status of a discount 
        /// in the UI and is called from methods such as GetStatusStyle
        /// and GetStatusOfDiscount within this class.
        /// </summary>
        /// 
        /// <param name="discount">
        /// The DiscountModel object whose status is to be determined.
        /// Used to access the start and end dates of the discount.
        /// </param>
        /// 
        /// <returns>
        /// Returns a DiscountStatusEnum value indicating whether the 
        /// discount is Future, Active, or Expired.
        /// </returns>
        public DiscountStatusEnum GetCurrentStatusOfDiscount(DiscountModel discount)
        {
            if (discount == null)
            {
                return DiscountStatusEnum.Future;
            }

            var now = DateTime.UtcNow;
            var hasStart = discount.StartDate.HasValue;
            var hasEnd = discount.EndDate.HasValue;

            if (hasStart && hasEnd)
            {
                if (now < discount.StartDate.Value)
                    return DiscountStatusEnum.Future;
                if (now <= discount.EndDate.Value)
                    return DiscountStatusEnum.Active;
                return DiscountStatusEnum.Expired;
            }
            if (!hasStart && hasEnd)
            {
                if (now <= discount.EndDate.Value)
                    return DiscountStatusEnum.Active;
                return DiscountStatusEnum.Expired;
            }
            if (hasStart && !hasEnd)
            {
                if (now < discount.StartDate.Value)
                    return DiscountStatusEnum.Future;
            }
            return DiscountStatusEnum.Active;
        }

        /// <summary>
        /// Converts a nullable UTC DateTime to the user's local date
        /// and time string.
        /// 
        /// This method is used to display date and time values in the
        /// user's local time zone format.
        /// 
        /// It is called from the UI layer when rendering discount date
        /// fields.
        /// </summary>
        /// 
        /// <param name="date">
        /// The nullable UTC DateTime to be converted to local time.
        /// </param>
        /// 
        /// <returns>
        /// Returns a string representing the local date and time in 
        /// "MM/dd/yyyy hh:mm:ss tt" format, or a dash ("-") if the input
        /// date is null or conversion fails.
        /// </returns>
        public string GetLocalDateTime(DateTime? date)
        {
            if (date == null)
            {
                return Strings.Dash;
            }
            var localDateAndTime = TerminalData.DataApi.StoreUser.TimeUtcToUser(date);
            return localDateAndTime != null ? localDateAndTime?.ToString("MM/dd/yyyy hh:mm:ss tt") : Strings.Dash;
        }

        /// <summary>
        /// Returns the CSS style string for the status of a discount.
        /// 
        /// This method is used to determine the appropriate style for
        /// displaying the discount status in the UI.
        /// 
        /// It is called from the UI layer when rendering the status 
        /// of a discount.
        /// </summary>
        /// 
        /// <param name="discount">
        /// The DiscountModel object whose status style is to be determined.
        /// Used to access the status of the discount for styling.
        /// </param>
        /// 
        /// <returns>
        /// Returns a string representing the CSS class for the discount 
        /// status (active, expired, or future).
        /// </returns>
        public string GetStatusStyle(DiscountModel discount)
        {
            var status = GetCurrentStatusOfDiscount(discount);
            switch (status)
            {
                case DiscountStatusEnum.Active:
                    return "font-12-weight-600 active-status-text-style px-3 py-1";
                case DiscountStatusEnum.Expired:
                    return "font-12-weight-600 expired-status-text-style px-3 py-1";
                default:
                    return "font-12-weight-600 future-status-text-style px-3 py-1";
            }
        }

        /// <summary>
        /// Returns the status of the specified discount as a string.
        /// 
        /// This method is used to display the status of a discount 
        /// in the UI.
        /// 
        /// It is called from the UI layer when rendering the status
        /// of a discount.
        /// </summary>
        /// 
        /// <param name="discount">
        /// The DiscountModel object whose status is to be determined.
        /// Used to access the start and end dates of the discount.
        /// </param>
        /// 
        /// <returns>
        /// Returns a string representing the status of the discount
        /// ("Future", "Active", or "Expired").
        /// </returns>
        public string GetStatusOfDiscount(DiscountModel discount)
        {
            return GetCurrentStatusOfDiscount(discount).ToString();
        }

        /// <summary>
        /// Checks if the current user has the specified permission.
        /// </summary>
        public bool HasPermission(Permission permission)
        {
            var permissions = new Permission[]
            {
                permission,
            };
            return TerminalData.DataApi.StoreUser.HasAllPermissions(permissions);
        }
    }

    public enum DiscountStatusEnum
    {
        Future,
        Active,
        Expired
    }
}
