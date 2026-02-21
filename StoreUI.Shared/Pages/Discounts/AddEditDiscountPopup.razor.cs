using Common.Utility.Models.Discounts;
using Microsoft.AspNetCore.Components;
using Microsoft.AspNetCore.Components.Web;
using MudBlazor;
using MudBlazor.Utilities;
using StoreApi;
using StoreInterface.Models.Discount;
using StoresUI.Shared.Resources;
using StoresUI.Shared.Utils;
using StoreUI.Pages.Pages.CommonComponents;
using StoreUI.Pages.Resources;
using System.ComponentModel.DataAnnotations;

namespace StoreUI.Pages.Pages.Discounts
{
    public partial class AddEditDiscountPopup
    {
        [CascadingParameter] private MudDialogInstance? MudDialog { get; set; }
        [Inject] private StoreTheme Theme { get; set; }
        [Inject] private ISnackbar? Snackbar { get; set; }
        [Inject] private IDialogService DialogService { get; set; }
        /// <summary>
        /// This parameter is used to pass the discount data when editing an existing discount.
        /// </summary>
        [Parameter] public DiscountModel? DiscountData { get; set; }
        [Parameter, Required]
        public DiscountsApi DiscountApi { get; set; } = new DiscountsApi();


        private bool IsLoading = false;

        private bool _isDiscountTabSelected;
        public bool IsDiscountTabSelected
        {
            get => _isDiscountTabSelected;
            set
            {
                _isDiscountTabSelected = value;
                _ = InvokeAsync(StateHasChanged);
            }
        }
        private decimal? _fixDollarValue;
        public decimal? FixDollarValue
        {
            get
            {
                return _fixDollarValue;
            }
            set
            {
                _fixDollarValue = value;
                if (FixDollarValue != null)
                {
                    IsErrorForFixedDollarAmount = false;
                    IsErrorForPercentageAmount = false;
                }
            }
        }
        private decimal? _percentage;
        public decimal? Percentage
        {
            get
            {
                return _percentage;
            }
            set
            {
                _percentage = value;
                if (Percentage != null)
                {
                    IsErrorForFixedDollarAmount = false;
                    IsErrorForPercentageAmount = false;
                }
            }
        }
        private string? DiscountName { get; set; }
        private string? Description { get; set; }
        private decimal? MaximumDiscountLimit { get; set; }
        private decimal? MinimumCartValue { get; set; }
        private DateTime MinDate { get; set; } = DateTime.Now.Date;
        private DateTime? StartDate { get; set; }
        private DateTime? ExpiryDate { get; set; }
        private TimeSpan? StartTime { get; set; }
        private TimeSpan? ExpiryTime { get; set; }
        private string? PromoCode { get; set; }
        private int? UsageLimit { get; set; }
        private int? RedemptionsPerUser { get; set; }
        private bool IsErrorForProperName = false;
        private bool IsErrorForFixedDollarAmount = false;
        private bool IsErrorForPercentageAmount = false;
        private bool IsErrorForStartDate = false;
        private bool IsErrorForExpiryDate = false;
        private bool IsErrorForStartTime = false;
        private bool IsErrorForExpiryTime = false;
        private bool IsErrorForStartOrExpiryDate = false;
        private bool IsErrorForPromocode = false;
        private bool IsErrorForUsageLimit = false;
        private bool IsErrorForRedemption = false;
        private bool EditPromocodeError = false;
        private bool IsStartDateAndTimeValidationVisible = false;
        private string NameFieldValidationMessage = string.Empty;
        private string ExpiryDateValidation = string.Empty;
        private string PromocodeValidationMessage = string.Empty;
        private string UsageLimitValidationMessage = string.Empty;
        private string RedemptionValidationMessage = string.Empty;
        private string EditPromocodeValidationMessage = string.Empty;
        private string EditUsageLimitValidationMessage = string.Empty;
        private string EditRedemptionValidationMessage = string.Empty;

        private List<EditablePromocodeModel> PromocodesList = new List<EditablePromocodeModel>();

        protected override async Task OnInitializedAsync()
        {
            IsDiscountTabSelected = true; // Set the initial state of the discount tab
            await SetupInitialDetails();
        }

        /// <summary>
        ///  This method will be called to setup the initial details of the discount in case of Edit Discount flow.
        /// </summary>
        /// <returns></returns>
        private async Task SetupInitialDetails()
        {
            if (DiscountData != null)
            {

                DiscountName = DiscountData.Name;
                FixDollarValue = DiscountData.Amount;
                Percentage = DiscountData.Percentage;
                Description = DiscountData.Description;
                MaximumDiscountLimit = DiscountData.MaxDiscount;
                MinimumCartValue = DiscountData.MinimumTransactionAmount;
                var startDateAndTime = TerminalData.DataApi.StoreUser.TimeUtcToUser(DiscountData.StartDate);
                var endDateAndTime = TerminalData.DataApi.StoreUser.TimeUtcToUser(DiscountData.EndDate);
                if (startDateAndTime != null)
                {
                    StartDate = startDateAndTime.Value.Date;
                    StartTime = startDateAndTime.Value.TimeOfDay;
                }
                if (endDateAndTime != null)
                {
                    ExpiryDate = endDateAndTime.Value.Date;
                    ExpiryTime = endDateAndTime.Value.TimeOfDay;
                }
                await FetchDiscountDetails();

            }
        }

        /// <summary>
        /// This method is used to fetch the discount details to load promocodes list
        /// </summary>
        /// <returns></returns>
        private async Task FetchDiscountDetails()
        {
            IsLoading = true;
            await InvokeAsync(StateHasChanged);
            var discountModel = await DiscountApi.GetDiscountDetails(DiscountData.DiscountId);
            if (discountModel != null && discountModel.Codes.Any())
            {
                PromocodesList = discountModel.Codes.Select(item => new EditablePromocodeModel()
                {
                    IsInEditMode = false,
                    Promocode = item
                }).ToList();
            }
            IsLoading = false;
            await InvokeAsync(StateHasChanged);

        }

        /// <summary>
        /// This method is called when Save button is clicked.
        /// </summary>
        /// <param name="args"></param>
        /// <returns></returns>
        private async Task OnSaveClicked(MouseEventArgs args)
        {
            try
            {


                if (IsDiscountTabSelected)
                {
                    if (await ValidateDiscountSection())
                    {
                        IsErrorForProperName = false;
                        IsDiscountTabSelected = !IsDiscountTabSelected;
                        await InvokeAsync(StateHasChanged);
                    }
                }
                else
                {
                    if (PromocodesList.Any())
                    {
                        if (PromocodesList.Any(x => x.IsInEditMode))
                        {
                            return;
                        }

                        if (DiscountData != null)
                        {
                            IsLoading = true;
                            await InvokeAsync(StateHasChanged);

                            if (DiscountName != DiscountData.Name)
                            {
                                var existingDiscount = await TerminalData.DataApi.DiscountSearch(new DiscountSearchRequest()
                                {
                                    SearchBy = DiscountName,
                                    IncludeInactive = true,

                                });
                                if (existingDiscount != null && existingDiscount.IsSuccess && existingDiscount.Data?.Count > 0)
                                {
                                    if (Snackbar != null)
                                    {
                                        Snackbar.Configuration.PositionClass = Defaults.Classes.Position.BottomCenter;
                                        Snackbar.Add(Strings.DiscountAlreadyExists, Severity.Error);
                                    }
                                    return;
                                }
                            }

                            // Update existing discount
                            var discountObj = new DiscountCreateUpdateRequest()
                            {
                                Name = DiscountName,
                                MaxDiscount = Convert.ToDecimal(MaximumDiscountLimit),
                                MinimumTransactionAmount = Convert.ToDecimal(MinimumCartValue),
                                Percentage = Convert.ToDecimal(Percentage),
                                Amount = Convert.ToDecimal(FixDollarValue),
                                Active = DiscountData.Active,
                                Description = Description,
                                Codes = PromocodesList.Select(x => x.Promocode).ToList(),
                                DiscountId = DiscountData.DiscountId
                            };
                            if (StartDate.HasValue && StartTime.HasValue)
                            {
                                discountObj.StartDate = TerminalData.DataApi.StoreUser.TimeUserToUtc(StartDate.Value.Date + StartTime.Value);
                            }
                            if (ExpiryDate.HasValue && ExpiryTime.HasValue)
                            {
                                discountObj.EndDate = TerminalData.DataApi.StoreUser.TimeUserToUtc(ExpiryDate.Value.Date + ExpiryTime.Value);
                            }

                            var result = await TerminalData.DataApi.DiscountUpdate(discountObj);
                            if (result != null && result.IsSuccess && result.Data != null)
                            {
                                MudDialog?.Close(DialogResult.Ok(result.Data));
                            }
                            else
                            {
                                if (Snackbar != null)
                                {
                                    Snackbar.Configuration.PositionClass = Defaults.Classes.Position.BottomCenter;
                                    Snackbar.Add(result.Error.Message, Severity.Error);
                                }
                            }
                        }
                        else
                        {
                            IsLoading = true;
                            await InvokeAsync(StateHasChanged);

                            //check if discount name already exists
                            var existingDiscount = await TerminalData.DataApi.DiscountSearch(new DiscountSearchRequest()
                            {
                                SearchBy = DiscountName,
                                IncludeInactive = true,

                            });
                            if (existingDiscount != null && existingDiscount.IsSuccess && existingDiscount.Data?.Count > 0)
                            {
                                if (Snackbar != null)
                                {
                                    Snackbar.Configuration.PositionClass = Defaults.Classes.Position.BottomCenter;
                                    Snackbar.Add(Strings.DiscountAlreadyExists, Severity.Error);
                                }
                                return;
                            }

                            // Create new discount
                            var discountObj = new DiscountCreateUpdateRequest()
                            {
                                Name = DiscountName,
                                MaxDiscount = Convert.ToDecimal(MaximumDiscountLimit),
                                MinimumTransactionAmount = Convert.ToDecimal(MinimumCartValue),
                                Percentage = Convert.ToDecimal(Percentage),
                                Amount = Convert.ToDecimal(FixDollarValue),
                                Active = true,
                                Description = Description ?? string.Empty,
                                Codes = PromocodesList.Select(x => x.Promocode).ToList(),
                            };
                            if (StartDate.HasValue && StartTime.HasValue)
                            {
                                discountObj.StartDate = TerminalData.DataApi.StoreUser.TimeUserToUtc(StartDate.Value.Date + StartTime.Value);
                            }
                            if (ExpiryDate.HasValue && ExpiryTime.HasValue)
                            {
                                discountObj.EndDate = TerminalData.DataApi.StoreUser.TimeUserToUtc(ExpiryDate.Value.Date + ExpiryTime.Value);
                            }
                            Console.WriteLine("Add Discount Request : " + Utilities.SerializedModelDataToString(discountObj));
                            var result = await TerminalData.DataApi.DiscountCreate(discountObj);
                            Console.WriteLine("Add Discount Response : " + Utilities.SerializedModelDataToString(result));
                            if (result != null && result.IsSuccess && result.Data != null)
                            {
                                MudDialog?.Close(DialogResult.Ok(result.Data));
                            }
                            else
                            {
                                if (Snackbar != null)
                                {
                                    Snackbar.Configuration.PositionClass = Defaults.Classes.Position.BottomCenter;
                                    Snackbar.Add(result.Error.Message, Severity.Error);
                                }
                            }
                        }
                    }
                }
            }
            catch (Exception ex)
            {
                if (Snackbar != null)
                {
                    Snackbar.Configuration.PositionClass = Defaults.Classes.Position.BottomCenter;
                    Snackbar.Add(ex.Message, Severity.Error);
                }
            }
            finally
            {
                IsLoading = false;
                await InvokeAsync(StateHasChanged);
            }
        }

        /// <summary>
        ///  This method close the popup
        /// </summary>
        private void OnCloseIconClicked()
        {
            MudDialog?.Cancel();
        }
        /// <summary>
        /// Handles the cancel button click event. Cancels the dialog without saving changes.
        /// </summary>
        /// <param name="args">Mouse event arguments from the button click event.</param>
        private async Task OnCancelClicked(MouseEventArgs args)
        {
            await ShowCancelBtnDialog();
        }
        /// <summary>
        /// This method will be called upon click of the delete icon action button.
        /// </summary>
        /// <param name="item"></param>
        private async void OnClickOfDeleteAction(DiscountCodeValueModel item)
        {
            PromocodesList.Remove(PromocodesList.FirstOrDefault(x => x.Promocode.Code == item.Code));
        }

        /// <summary>
        /// This method is for editing the item.
        /// </summary>
        /// <param name="item"></param>
        private async void OnClickOfEditAction(EditablePromocodeModel item)
        {
            try
            {
                if (!item.IsInEditMode)
                {
                    item.IsInEditMode = !item.IsInEditMode;
                }
                else
                {
                    item.IsPromocodeError = item.IsUsageLimitError = item.IsRedemptionError = false;
                    var matchedItem = PromocodesList.FirstOrDefault(x => x.Promocode.Code == item.Promocode.Code);

                    StoresUI.Shared.Validator.Discount.DiscountCodeRequestValidator validator = new();
                    var validationResult = await validator.ValidateAsync(new DiscountCodeRequest() { Code = item.Promocode.Code });

                    if (validationResult.Errors.Any())
                    {
                        item.IsPromocodeError = true;
                        var errormessage = validationResult.GetErrorForProperty(nameof(DiscountCodeRequest.Code));
                        EditPromocodeValidationMessage = errormessage;
                        return;
                    }

                    else if (matchedItem != null && PromocodesList.IndexOf(matchedItem) != PromocodesList.IndexOf(item))
                    {
                        item.IsPromocodeError = true;
                        EditPromocodeValidationMessage = Strings.PromocodeExists;
                        return;
                    }
                    if (string.IsNullOrEmpty(item.Promocode.UsageLimit.ToString()))
                    {
                        item.IsUsageLimitError = true;
                        EditUsageLimitValidationMessage = Strings.UsageLimitValidation;
                        return;
                    }
                    if (string.IsNullOrEmpty(item.Promocode.UsagePerUser.ToString()))
                    {
                        item.IsRedemptionError = true;
                        EditRedemptionValidationMessage = Strings.RedemptionPerUserValidation;
                        return;
                    }
                    var index = PromocodesList.IndexOf(item);
                    item.IsInEditMode = !item.IsInEditMode;
                }
            }
            catch (Exception ex)
            {
                Console.WriteLine(ex.Message);
            }
            finally
            {
                GetSaveButtonClass();
                GetSaveButtonState();
                await InvokeAsync(StateHasChanged);
            }

        }
        /// <summary>
        /// This handles the toggle button change for an item
        /// </summary>
        /// <param name="value"></param>
        /// <param name="item"></param>
        private void OnSwitchChanged(bool value, DiscountCodeValueModel item)
        {
            item.Active = value;
        }


        /// <summary>
        /// This method handles the tab change event with validation
        /// </summary>
        /// <param name="index"></param>
        private async void OnTabChanged(int index)
        {
            if (IsDiscountTabSelected && await ValidateDiscountSection())
            {
                IsDiscountTabSelected = !IsDiscountTabSelected;
            }
            else if (!IsDiscountTabSelected)
            {
                IsDiscountTabSelected = !IsDiscountTabSelected;
            }
        }

        /// <summary>
        /// This method is called when the Add Promo Code button is clicked.
        /// </summary>

        private void OnAddPromoCodeClicked()
        {
            ValidatePromocodeInput();

            IsErrorForUsageLimit = (UsageLimit == null);
            UsageLimitValidationMessage = IsErrorForUsageLimit ? string.Format(Strings.PleaseEnter, Strings.UsageLimit) : string.Empty;

            IsErrorForRedemption = (RedemptionsPerUser == null);
            RedemptionValidationMessage = IsErrorForRedemption ? string.Format(Strings.PleaseEnter, Strings.RedemptionsPerUser) : string.Empty;

            if (!IsErrorForPromocode && !IsErrorForUsageLimit && !IsErrorForRedemption)
            {
                PromocodesList.Insert(0, new EditablePromocodeModel
                {
                    IsInEditMode = false,
                    Promocode = new DiscountCodeValueModel
                    {
                        Active = true,
                        Code = PromoCode,
                        UsageLimit = Convert.ToInt16(UsageLimit),
                        UsagePerUser = Convert.ToInt16(RedemptionsPerUser)
                    }
                });

                PromoCode = string.Empty; UsageLimit = RedemptionsPerUser = null;
            }
        }

        /// <summary>
        /// This function is fired upon click of the cancel button.
        /// </summary>
        /// <returns></returns>
        private async Task ShowCancelBtnDialog()
        {
            var parameters = new DialogParameters<StoreGeneralDialog>
            {
                { dialog => dialog.ContentText, AppStrings.ChangesNotSavedMsg },
                { dialog => dialog.PositiveBtnTxt, AppStrings.KeepEditing },
                { dialog => dialog.NegativeBtnTxt, AppStrings.DiscardChanges },
                { dialog => dialog.Color, Color.Error },
                { dialog => dialog.IsShowNegativeButton, true},
                { dialog => dialog.DialogTitle, AppStrings.ChangesNotSavedTitle},
                { dialog => dialog.VariantData, Variant.Text}
            };

            var confirmationDialog = await DialogService.ShowAsync<StoreGeneralDialog>(null, parameters, StoreGeneralDialog.GetDialogOptions());

            var result = await confirmationDialog.Result;

            if (result != null && result.Canceled)
            {
                MudDialog.Cancel();
            }
        }

        /// <summary>
        ///  this method handles the validation of the discount section.
        /// </summary>
        /// <returns></returns>

        private async Task<bool> ValidateDiscountSection()
        {
            // Validate Discount Name
            IsErrorForProperName = string.IsNullOrWhiteSpace(DiscountName);
            NameFieldValidationMessage = IsErrorForProperName ? string.Format(Strings.PleaseEnter, Strings.DiscountName) : string.Empty;

            // Validate Discount Type (FixDollar or Percentage)
            bool isFixDollarEmpty = (FixDollarValue == null);
            bool isPercentageEmpty = (Percentage == null);

            bool isDiscountValueEmpty = isFixDollarEmpty && isPercentageEmpty;
            IsErrorForFixedDollarAmount = isDiscountValueEmpty;
            IsErrorForPercentageAmount = isDiscountValueEmpty;

            // Combine date and time validation
            bool hasAnyDateOrTime = StartDate.HasValue || ExpiryDate.HasValue || StartTime.HasValue || ExpiryTime.HasValue;
            IsErrorForStartDate = IsErrorForStartTime = IsErrorForExpiryDate = IsErrorForExpiryTime = IsStartDateAndTimeValidationVisible = IsErrorForStartOrExpiryDate = false;
            bool hasStartDate = StartDate.HasValue;
            bool hasStartTime = StartTime.HasValue;
            bool hasExpiryDate = ExpiryDate.HasValue;
            bool hasExpiryTime = ExpiryTime.HasValue;
            if (hasAnyDateOrTime)
            {

                if (hasStartDate && hasStartTime && !hasExpiryDate && !hasExpiryTime)
                {
                    // Only start date/time present – allowed
                    IsErrorForStartOrExpiryDate = false;
                }
                else if (hasStartDate && hasStartTime && hasExpiryDate && hasExpiryTime)
                {
                    DateTime startDateTime = StartDate.Value.Date + StartTime.Value;
                    DateTime expiryDateTime = ExpiryDate.Value.Date + ExpiryTime.Value;

                    if (startDateTime >= expiryDateTime)
                    {
                        IsErrorForStartOrExpiryDate = true;
                        IsErrorForExpiryDate = true;
                        ExpiryDateValidation = Strings.MustGreaterThenStartTimeValidatonMessage;
                    }
                }
                else
                {
                    // Partial input errors
                    if (hasStartDate && !hasStartTime)
                        (IsErrorForStartOrExpiryDate, IsErrorForStartTime) = (true, true);

                    if (!hasStartDate && hasStartTime)
                        (IsErrorForStartOrExpiryDate, IsErrorForStartDate) = (true, true);

                    if (hasExpiryDate && !hasExpiryTime)
                        (IsErrorForStartOrExpiryDate, IsErrorForExpiryTime) = (true, true);

                    if (!hasExpiryDate && hasExpiryTime)
                    {
                        IsErrorForStartOrExpiryDate = true;
                        IsErrorForExpiryDate = true;
                        ExpiryDateValidation = Strings.ExpiryDateValidation;
                    }

                    if (!hasStartDate && !hasStartTime && hasExpiryDate && hasExpiryTime)
                        (IsErrorForStartOrExpiryDate, IsStartDateAndTimeValidationVisible) = (true, true);
                }
            }

            bool isValid = !IsErrorForProperName && !IsErrorForFixedDollarAmount && !IsErrorForPercentageAmount && !IsErrorForStartOrExpiryDate;

            if (isValid)
                await InvokeAsync(StateHasChanged); // Optional UI refresh

            return isValid;
        }

        /// <summary>
        /// This method validates the input for the promocode for empty or existing promocode.
        /// </summary>
        private async void ValidatePromocodeInput()
        {
            IsErrorForPromocode = false;

            StoresUI.Shared.Validator.Discount.DiscountCodeRequestValidator validator = new();
            var validationResult = await(validator.ValidateAsync(new DiscountCodeRequest()
            {
                Code = PromoCode
            }));


            if (validationResult.Errors.Any())
            {
                IsErrorForPromocode = true;
                var errormessage = validationResult.GetErrorForProperty(nameof(DiscountCodeRequest.Code));
                PromocodeValidationMessage = errormessage;
            }

            else if (PromocodesList.Any(x => x.Promocode.Code == PromoCode))
            {
                PromocodeValidationMessage = Strings.PromocodeExists;
                IsErrorForPromocode = true;
            }
        }

        private string GetSaveButtonClass()
        {
            if (IsDiscountTabSelected)
            {
                return new CssBuilder().AddClass("positive-green-enabled-button").ToString();
            }
            else
            {
                if(PromocodesList.Count == 0 || PromocodesList.Any(x => x.IsInEditMode))
                {
                    return new CssBuilder().AddClass("positive-green-disabled-button").ToString();
                }
                else
                {
                    return new CssBuilder().AddClass("positive-green-enabled-button").ToString();
                }
            }
 
        }

        private bool GetSaveButtonState()
        {
            if (IsDiscountTabSelected)
            {
                return false;
            }
            else
            {
                if (PromocodesList.Count > 0 || !PromocodesList.Any(x => x.IsInEditMode))
                {
                    return false;
                }
                else
                {
                    return true;
                }
            }
        }
    }

    
}
