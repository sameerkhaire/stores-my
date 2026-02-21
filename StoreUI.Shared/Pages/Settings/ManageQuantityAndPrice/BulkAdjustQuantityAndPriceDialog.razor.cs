using System;
using System.Collections.Generic;
using System.ComponentModel.DataAnnotations;
using System.Linq;
using System.Security.Cryptography;
using System.Text;
using System.Text.RegularExpressions;
using System.Threading.Tasks;
using Common.Utility.Models.Inventory.Item;
using Common.Utility.Models.Settings.ManageQuantityAndPrice;
using Microsoft.AspNetCore.Components;
using Microsoft.AspNetCore.Components.Web;
using MudBlazor;
using Nextended.Core.Extensions;
using StoreData.Data.ItemData;
using StoreInterface.Models.Item;
using StoresUI.Shared.Resources;
using StoresUI.Shared.Utils;
using StoresUI.Shared.Validator.QuantityAndPrice;
using static Google.Rpc.Context.AttributeContext.Types;

namespace StoreUI.Pages.Pages.Settings.ManageQuantityAndPrice
{
    public partial class BulkAdjustQuantityAndPriceDialog
    {
        /// <summary>
        /// Cascading MudBlazor dialog instance for this bulk adjust dialog.
        /// <para>What: Provides access to the parent <see cref="MudDialogInstance"/>.</para>
        /// <para>Use: Invoked to cancel or close the dialog after confirm (see <c>OnClickOfCancel</c> and <c>OnClickOfConfirm</c>).</para>
        /// <para>Where: Used in <c>OnClickOfCancel()</c> to call <c>MudDialog.Cancel()</c> and in <c>OnClickOfConfirm()</c> to call <c>MudDialog.Close(...)</c>.</para>
        /// </summary>
        [CascadingParameter] private MudDialogInstance? MudDialog { get; set; }

        /// <summary>
        /// Injected MudBlazor snackbar service.
        /// <para>What: Handles UI notifications for error feedback.</para>
        /// <para>Use: Displays aggregated error messages after quantity or price adjustment operations.</para>
        /// <para>Where: Referenced in <c>AdjustQuantity()</c> and <c>AdjustPrice()</c> when <c>errorText</c> is not empty.</para>
        /// </summary>
        [Inject] private ISnackbar? Snackbar { get; set; }

        /// <summary>
        /// Local loading state flag.
        /// <para>What: Indicates whether confirm processing (API calls) is in progress.</para>
        /// <para>Use: Set to true at the start of <c>OnClickOfConfirm()</c> and false after operations complete to drive UI (e.g., disabling buttons/spinner).</para>
        /// <para>Where: Modified in <c>OnClickOfConfirm()</c>; can be bound in the Razor markup to reflect busy state.</para>
        /// </summary>
        private bool IsLoading { get; set; } = false;

        /// <summary>
        /// API helper and state container for quantity and price bulk adjustment operations.
        /// <para>What: Encapsulates selected items/variants plus request builders and API call methods.</para>
        /// <para>Use: Supplies selected collections (<c>SelectedItemsFromTable</c>, <c>SelectedVariantsFromTable</c>), item listing (<c>ItemListing</c>), and methods (<c>GetRequestForQuantityUpdate</c>, <c>ApiCallForQuantityUpdate</c>, <c>GetRequestForItemPriceUpdate</c>, <c>ApiCallForItemPriceUpdate</c>) to execute adjustments.</para>
        /// <para>Where: Accessed throughout: quantity adjustments (<c>AdjustQuantityForSingleItems()</c>, <c>AdjustQuantityForVariants()</c>), price adjustments (<c>AdjustPriceAmount()</c>), item/variant lookup (<c>FindItemContainingAttribute()</c>), and to read selected entities in <c>OnClickOfConfirm()</c>.</para>
        /// </summary>
        [Parameter, Required]
        public QuantityAndPriceApi QuantityPriceApi { get; set; } = new QuantityAndPriceApi();

        /// <summary>
        /// Quantity input string for bulk adjustment operations.
        /// <para>What: Holds the raw, user-entered signed integer text representing a quantity adjustment (positive to increase, negative to decrease) for selected items or variants.</para>
        /// <para>Use: Validated against <c>AppStrings.AllowSignedNumbersOnly</c>; on focus loss parsed and transferred to <c>BulkAdjustFieldData.Quantity</c> which is later used to build quantity update requests.</para>
        /// <para>Where: Setter invokes <c>EnableOrDisableConfirmButton()</c>; value is processed in <c>OnFocusLostForQuantity()</c>, influences logic in <c>OnClickOfConfirm()</c> (via <c>BulkAdjustFieldData.Quantity</c>), and feeds <c>GetFinalQuantityAdjustmentValue()</c> during request construction.</para>
        /// </summary>
        private string quantity = string.Empty;
        public string Quantity
        {
            get => quantity;
            set
            {
                if (Regex.IsMatch(value, QuantityRegex) || value.IsNullOrEmpty())
                {
                    quantity = value;
                }
                EnableOrDisableConfirmButton();
            }
        }

        /// <summary>
        /// Price input string for bulk price adjustment operations.
        /// <para>What: Holds the raw, user-entered signed decimal text representing a price change (amount or percentage based on <c>SelectedTypeOfPrice</c>).</para>
        /// <para>Use: Validated against <c>AppStrings.AllowedSignedPricePattern</c>; on focus loss parsed, rounded, and stored in <c>BulkAdjustFieldData.Price</c>. Drives price update calculations and API requests.</para>
        /// <para>Where: Setter calls <c>EnableOrDisableConfirmButton()</c>; consumed in <c>OnFocusLostForPrice()</c>, <c>AdjustPrice()</c>, <c>AdjustPriceAmount()</c>, <c>GetFinalPriceAdjustmentValue()</c>, <c>GetFinalPricePercentAdjustmentValue()</c>, and <c>CheckAndAdjustPriceBasedOnTypeOfAdjustment()</c> via <c>BulkAdjustFieldData.Price</c>.</para>
        /// </summary>
        private string price = string.Empty;
        public string Price
        {
            get => price;
            set
            {
                if (Regex.IsMatch(value, PriceRegex) || value.IsNullOrEmpty())
                {
                    price = value;
                }
                EnableOrDisableConfirmButton();
            }
        }

        /// <summary>
        /// Reason text provided by the user for audit and validation of bulk adjustments.
        /// <para>What: Free-form description explaining why quantity and/or price changes are being applied.</para>
        /// <para>Use: Stored into <c>BulkAdjustFieldData.Reason</c>; required to enable the Confirm button; passed with each quantity or price update request for logging.</para>
        /// <para>Where: Setter updates <c>BulkAdjustFieldData.Reason</c> and invokes <c>EnableOrDisableConfirmButton()</c>; indirectly used in <c>AdjustQuantity()</c>, <c>AdjustPrice()</c>, and when building requests via <c>QuantityPriceApi.GetRequestForQuantityUpdate()</c> and <c>QuantityPriceApi.GetRequestForItemPriceUpdate()</c>.</para>
        /// </summary>
        private string reason = string.Empty;
        public string Reason
        {
            get => reason;
            set
            {
                reason = value;
                BulkAdjustFieldData.Reason = value;
                EnableOrDisableConfirmButton();
            }
        }

        /// <summary>
        /// Bulk adjustment working data container.
        /// <para>What: Holds the normalized, parsed user inputs for bulk operations (Quantity, Price, Reason) after validation.</para>
        /// <para>Use: Serves as the canonical source of adjustment values used to build quantity and price update API requests and to drive UI state (e.g., enabling Confirm).</para>
        /// <para>Where: 
        ///   Set/updated in: <c>OnFocusLostForQuantity()</c>, <c>OnFocusLostForPrice()</c>, <c>Reason</c> property setter, <c>CheckAndAdjustPriceBasedOnTypeOfAdjustment()</c>. 
        ///   Read/consumed in: <c>OnClickOfConfirm()</c> (to decide if adjustments are needed), <c>AdjustQuantityForSingleItems()</c>, <c>AdjustQuantityForVariants()</c>, <c>AdjustPriceAmount()</c>, 
        ///   <c>GetFinalQuantityAdjustmentValue()</c>, <c>GetFinalPriceAdjustmentValue()</c>, <c>GetFinalPricePercentAdjustmentValue()</c>, <c>EnableOrDisableConfirmButton()</c>, <c>CheckAndAdjustPriceBasedOnTypeOfAdjustment()</c>.
        /// </para>
        /// </summary>
        private BulkAdjustData BulkAdjustFieldData = new BulkAdjustData();

        /// <summary>
        /// Regex pattern for validating price input based on adjustment type.
        /// </summary>
        private string PriceRegex { get; set; } = AppStrings.AllowedSignedPricePattern;

        private string QuantityRegex { get; set; } = AppStrings.AllowSignedNumbersOnly;

        /// <summary>
        /// Stores the error message related to price adjustment validation.
        /// <para>What: Used to display validation errors for price input in the bulk adjustment dialog UI.</para>
        /// <para>Use: Set when price validation fails, shown to the user for feedback.</para>
        /// </summary>
        private string ErrorMsgForPrice = string.Empty;

        /// <summary>
        /// Backing field for selected price adjustment type.
        /// <para>What: Stores the current price adjustment mode (Amount or Percentage) selected by the user.</para>
        /// <para>Use: Drives which calculation path is applied when computing price changes (raw amount vs percentage) during bulk updates.</para>
        /// <para>Where:
        ///   Read via: <c>SelectedTypeOfPrice</c> getter.
        ///   Modified via: <c>SelectedTypeOfPrice</c> setter (which invokes <c>CheckAndAdjustPriceBasedOnTypeOfAdjustment()</c>).
        ///   Referenced in: <c>AdjustPriceAmount()</c> to decide between <c>GetFinalPriceAdjustmentValue()</c> and <c>GetFinalPricePercentAdjustmentValue()</c>; indirectly influences formatting in <c>CheckAndAdjustPriceBasedOnTypeOfAdjustment()</c>.
        /// </para>
        /// </summary>
        private PriceAdjustmentEnum selectedTypeOfPrice = PriceAdjustmentEnum.Amount;

        public PriceAdjustmentEnum SelectedTypeOfPrice
        {
            get
            {
                return selectedTypeOfPrice;
            }
            set
            {
                selectedTypeOfPrice = value;
                CheckAndAdjustPriceBasedOnTypeOfAdjustment();
                Price = string.Empty;
            }
        }

        /// <summary>
        /// Backing field for selected price quantity adjustment type.
        /// </summary>
        private PriceQuantityChangeEnum selectedTypeOfPriceAdjustment = PriceQuantityChangeEnum.Adjust;

        public PriceQuantityChangeEnum SelectedTypeOfPriceChange
        {
            get
            {
                return selectedTypeOfPriceAdjustment;
            }
            set
            {
                AdjustPrice(value);
            }
        }

        /// <summary>
        /// Adjusts the price regex pattern based on the selected price quantity adjustment type.
        /// </summary>
        private void AdjustPrice(PriceQuantityChangeEnum value)
        {
            selectedTypeOfPriceAdjustment = value;
            Price = string.Empty;
            BulkAdjustFieldData.Price = null;
            if (value == PriceQuantityChangeEnum.Update)
            {
                selectedTypeOfPrice = PriceAdjustmentEnum.Amount;
                PriceRegex = AppStrings.AllowedSignedPricePatternWithoutHyphen;
            }
            else
            {
                PriceRegex = AppStrings.AllowedSignedPricePattern;
            }
        }

        /// <summary>
        /// Backing field for selected price quantity adjustment type.
        /// </summary>
        private PriceQuantityChangeEnum selectedTypeOfQuantityChange = PriceQuantityChangeEnum.Adjust;

        public PriceQuantityChangeEnum SelectedTypeOfQuantityChange
        {
            get
            {
                return selectedTypeOfQuantityChange;
            }
            set
            {
               AdjustQuantity(value);
            }
        }

        /// <summary>
        /// Adjusts the quantity regex pattern based on the selected price quantity adjustment type.
        /// </summary>
        private void AdjustQuantity(PriceQuantityChangeEnum value)
        {
            selectedTypeOfQuantityChange = value;
            Quantity = string.Empty;
            if (value == PriceQuantityChangeEnum.Update)
            {
                QuantityRegex = AppStrings.AllowSignedNumbersOnlyWithoutHyphen;
            }
            else
            {
                QuantityRegex = AppStrings.AllowSignedNumbersOnly;

            }
        }


        /// <summary>
        /// What: UI state flag indicating whether the Confirm button should be disabled.
        /// Use: Ensures user cannot submit until at least one valid adjustment (quantity or price) and a non-empty reason are provided.
        /// Where: Set in `EnableOrDisableConfirmButton`; read by Razor markup to control the disabled state of the Confirm action button.
        /// </summary>
        private bool IsConfirmButtonDisabled = true;

        /// <summary>
        /// What: List of all possible price adjustment types populated from the `PriceAdjustmentEnum`.
        /// Use: Provides a collection for UI rendering (e.g., dropdown or selection list) allowing the user to choose between Amount and Percentage.
        /// Where: Consumed only in Razor markup for iteration/binding; not mutated after initialization.
        /// </summary>
        private List<PriceAdjustmentEnum> TypeOfPriceAdjustment = Enum.GetValues<PriceAdjustmentEnum>().ToList();

        /// <summary>
        /// What: List of all possible price quantity adjustment types populated from the `PriceQuantityChangeEnum`.
        /// </summary>
        private List<PriceQuantityChangeEnum> TypeOfPriceQuantityChange = Enum.GetValues<PriceQuantityChangeEnum>().ToList();

        private void OnFocusLostForQuantity(FocusEventArgs args)
        {
            int parsedQuantityValue = 0;
            bool isParsePossible = int.TryParse(Quantity, out parsedQuantityValue);
            if (!isParsePossible || parsedQuantityValue == 0)
            {
                Quantity = string.Empty;
            }
            else
            {
                BulkAdjustFieldData.Quantity = parsedQuantityValue;
                EnableOrDisableConfirmButton();
            }
        }

        /// <summary>
        /// Handles the focus lost event for the Price input field.
        /// Validates the input, rounds the value, and updates the `BulkAdjustFieldData.Price` property.
        /// Called when the Price input field loses focus.
        /// </summary>
        /// <param name="args">Focus event arguments.</param>
        private void OnFocusLostForPrice(FocusEventArgs args)
        {
            decimal parsedPriceValue = default;
            bool isParsePossible = decimal.TryParse(Price, out parsedPriceValue);

            if (!isParsePossible || parsedPriceValue == default)
            {
                Price = string.Empty;
                BulkAdjustFieldData.Price = null;
            }
            else
            {
                BulkAdjustFieldData.Price = Math.Round(parsedPriceValue, 2);
                CheckAndAdjustPriceBasedOnTypeOfAdjustment();
                EnableOrDisableConfirmButton();
            }
        }

        /// <summary>
        /// Cancels the dialog and closes it without making any changes.
        /// Called when the Cancel button is clicked.
        /// </summary>
        private void OnClickOfCancel()
        {
            MudDialog?.Cancel();
        }

        /// <summary>
        /// Confirms the adjustments for quantity and/or price, performs the necessary updates, and closes the dialog.
        /// Called when the Confirm button is clicked.
        /// </summary>
        private async Task OnClickOfConfirm()
        {
            var isQuantityChangeDetected = BulkAdjustFieldData.Quantity.HasValue && BulkAdjustFieldData.Quantity.Value != 0;
            var isPriceChangeDetected = BulkAdjustFieldData.Price.HasValue && BulkAdjustFieldData.Price.Value != 0;

            if (isPriceChangeDetected)
            {
                var validator = new BulkAdjustValidator();
                var result = await validator.ValidateAsync(BulkAdjustFieldData);
                if (!result.IsNull() && result.Errors.Any())
                {
                    ErrorMsgForPrice = result.Errors.FirstOrDefault()?.ErrorMessage ?? Strings.PriceRangeWithNegativeValidationMessage;
                    await InvokeAsync(StateHasChanged);
                    return;
                }
                else
                {
                    ErrorMsgForPrice = string.Empty;
                    await InvokeAsync(StateHasChanged);
                }
            }

            IsLoading = true;

            await Task.Run(async () =>
            {
                if (isQuantityChangeDetected)
                {
                    await AdjustQuantity();
                }
                if (isPriceChangeDetected)
                {
                    await AdjustPrice();
                }
            });

            IsLoading = false;

            if (isQuantityChangeDetected || isPriceChangeDetected)
            {
                MudDialog?.Close(DialogResult.Ok(true));
            }
            else
            {
                MudDialog?.Cancel();
            }
        }

        /// <summary>
        /// Adjusts the quantity for selected items and variants.
        /// Displays error messages if any issues occur during the adjustment process.
        /// Called internally by the `OnClickOfConfirm` method.
        /// </summary>
        private async Task AdjustQuantity()
        {
            string errorText = string.Empty;

            errorText = await AdjustQuantityForSingleItems();
            errorText += await AdjustQuantityForVariants();

            if (!errorText.IsNullOrEmpty())
            {
                if (Snackbar != null)
                {
                    Snackbar.Configuration.PositionClass = Defaults.Classes.Position.BottomCenter;
                    Snackbar?.Add(message: errorText, Severity.Error);
                }
            }
        }

        /// <summary>
        /// Adjusts the quantity for single items that are selected and tracked in inventory.
        /// Called internally by the `AdjustQuantity` method.
        /// </summary>
        /// <returns>
        /// A string containing error messages, if any, encountered during the adjustment process.
        /// </returns>
        private async Task<string> AdjustQuantityForSingleItems()
        {
            string errorText = string.Empty;
            var tasks = QuantityPriceApi.SelectedItemsFromTable
                .Where(item => item.TrackInventory && item.ItemAttributes.IsNullOrEmpty())
                .Select(item => Task.Run(async () =>
                {
                    var finalAdjustmentValue = GetFinalQuantityAdjustmentValue(item, null);
                    if (finalAdjustmentValue != 0) 
                    {
                        var request = SelectedTypeOfQuantityChange == PriceQuantityChangeEnum.Adjust 
                            ? QuantityPriceApi.GetRequestForQuantityUpdate(null, null, BulkAdjustFieldData.Reason, item.ItemId, finalAdjustmentValue)
                            : QuantityPriceApi.GetRequestForQuantityUpdate(item.Quantity, BulkAdjustFieldData.Quantity, BulkAdjustFieldData.Reason, item.ItemId);
                        var errorResponse = await QuantityPriceApi.ApiCallForQuantityUpdate(request);
                        if (errorResponse != null)
                        {
                            errorText += errorResponse;
                        }
                    }
                }))
                .ToList();
            await Task.WhenAll(tasks);
            return errorText;
        }

        /// <summary>
        /// Adjusts the quantity for selected variants that are tracked in inventory.
        /// Called internally by the `AdjustQuantity` method.
        /// </summary>
        /// <returns>
        /// A string containing error messages, if any, encountered during the adjustment process.
        /// </returns>
        private async Task<string> AdjustQuantityForVariants()
        {
            string errorText = string.Empty;
            List<Task>? tasks = [];
            tasks.AddRange(
                QuantityPriceApi.SelectedVariantsFromTable
                    .Select(attribute => new { attribute, item = FindItemContainingAttribute(attribute) })
                    .Where(x => x.item != null && x.item.TrackInventory)
                    .Select(x => Task.Run(async () =>
                    {
                        var finalAdjustmentValue = GetFinalQuantityAdjustmentValue(null, x.attribute);
                        if (finalAdjustmentValue != 0)
                        {
                            var request = SelectedTypeOfQuantityChange == PriceQuantityChangeEnum.Adjust
                                ? QuantityPriceApi.GetRequestForQuantityUpdate(null, null, BulkAdjustFieldData.Reason, x.attribute.ItemId, finalAdjustmentValue)
                                : QuantityPriceApi.GetRequestForQuantityUpdate(x.attribute.Quantity, BulkAdjustFieldData.Quantity, BulkAdjustFieldData.Reason, x.attribute.ItemId);
                            var errorResponse = await QuantityPriceApi.ApiCallForQuantityUpdate(request);
                            if (errorResponse != null)
                            {
                                errorText += errorResponse;
                            }
                        }
                    })
                ).ToList()
            );
            await Task.WhenAll(tasks);
            return errorText;
        }

        /// <summary>
        /// Adjusts the price for selected items and variants.
        /// Displays error messages if any issues occur during the adjustment process.
        /// Called internally by the `OnClickOfConfirm` method.
        /// </summary>
        private async Task AdjustPrice()
        {
            string errorText = string.Empty;
            errorText = await AdjustPriceAmount(); 
            if (!errorText.IsNullOrEmpty())
            {
                if (Snackbar != null)
                {
                    Snackbar.Configuration.PositionClass = Defaults.Classes.Position.BottomCenter;
                    Snackbar?.Add(message: errorText, Severity.Error);
                }
            }
        }

        /// <summary>
        /// Adjusts the price for selected items and variants based on the adjustment type (amount or percentage).
        /// Called internally by the `AdjustPrice` method.
        /// </summary>
        /// <returns>
        /// A string containing error messages, if any, encountered during the adjustment process.
        /// </returns>
        private async Task<string> AdjustPriceAmount()
        {
            string errorText = string.Empty;
            List<ItemInfo> finalListOfItemToUpdate = [];
            List<Task> tasks = [];
            QuantityPriceApi.SelectedItemsFromTable.ForEach(item => 
            {
                if (!item.ItemAttributes.IsNullOrEmpty())
                {
                    var defaultPriceAttributes = item.ItemAttributes?
                        .Where(attr => attr.Price == item.Price)
                        .ToList();

                    if (!defaultPriceAttributes.IsNullOrEmpty())
                    {
                        foreach (var attr in defaultPriceAttributes)
                        {
                            bool existsInSelectedVariants = QuantityPriceApi.SelectedVariantsFromTable
                                .Any(selectedAttr => selectedAttr.ItemId == attr.ItemId);

                            if (!existsInSelectedVariants)
                            {
                                QuantityPriceApi.SelectedVariantsFromTable.Add(attr);
                            }
                        }
                    }
                }
                decimal price;
                if (SelectedTypeOfPriceChange == PriceQuantityChangeEnum.Adjust)
                {
                    var finalAdjustmentValue = SelectedTypeOfPrice == PriceAdjustmentEnum.Amount ? GetFinalPriceAdjustmentValue(item, null) : GetFinalPricePercentAdjustmentValue(item, null);
                    price = item.Price + finalAdjustmentValue;
                }
                else
                {
                    price = (BulkAdjustFieldData.Price ?? 0);
                }
                // Kept below condition for now, in future sprint, there will be the task to list and show the items exceeding
                // price limit of $99999.99 which will have no impact. Currently these items are skipped as discussed with BA.
                if (price < 99999.99m)
                {
                    item.Price = price;
                    item.Reason = BulkAdjustFieldData.Reason;
                    finalListOfItemToUpdate.Add(item);
                }
            });
            QuantityPriceApi.SelectedVariantsFromTable.ForEach(attribute => 
            {
                if (SelectedTypeOfPriceChange == PriceQuantityChangeEnum.Adjust)
                {
                    var finalAdjustmentValue = SelectedTypeOfPrice == PriceAdjustmentEnum.Amount ? GetFinalPriceAdjustmentValue(null, attribute) : GetFinalPricePercentAdjustmentValue(null, attribute);
                    if (!(attribute.Price == null && finalAdjustmentValue <= 0))
                    {
                        var price = (attribute.Price ?? 0) + finalAdjustmentValue;
                        if (price < 99999.99m)
                        {
                            attribute.Price = price;
                        }
                    }
                }
                else
                {
                    attribute.Price = (BulkAdjustFieldData.Price ?? 0);
                }
                var attributeContainingItem = FindItemContainingAttribute(attribute);
                if (attributeContainingItem != null)
                {
                    var existingItem = finalListOfItemToUpdate.FirstOrDefault(i => i.ItemId == attributeContainingItem.ItemId);
                    if (existingItem != null)
                    {
                        var updatedItem = existingItem.ItemAttributes?.FirstOrDefault(attributeValue => attributeValue.ItemId == attribute.ItemId);
                        if (updatedItem != null)
                        {
                            updatedItem.Price = attribute.Price;
                        }
                    }
                    else
                    {
                        var updatedItem = attributeContainingItem.ItemAttributes?.FirstOrDefault(attributeValue => attributeValue.ItemId == attribute.ItemId);
                        if (updatedItem != null)
                        {
                            updatedItem.Price = attribute.Price;
                        }
                        finalListOfItemToUpdate.Add(attributeContainingItem);
                    }
                }
            });
            finalListOfItemToUpdate.ForEach(item =>
            {
                var task = Task.Run(async () =>
                {
                    var itemTuple = await QuantityPriceApi.ApiCallForItemGet(item.ItemId);
                    if (itemTuple.Item2.IsNullOrEmpty())
                    {
                        var request = QuantityPriceApi.GetRequestForItemPriceUpdate(itemTuple.Item1, item);
                        errorText += await QuantityPriceApi.ApiCallForItemPriceUpdate(request) ?? string.Empty;
                    }
                    else
                    {
                        errorText += itemTuple.Item2;
                    }
                });
                tasks.Add(task);
            });
            await Task.WhenAll(tasks);
            return errorText;
        }

        /// <summary>
        /// Computes the final quantity adjustment value ensuring the resulting quantity does not go below zero.
        /// Called from AdjustQuantityForSingleItems and AdjustQuantityForVariants when preparing quantity update requests.
        /// </summary>
        /// <param name="itemInfo">The base item (non-variant) whose quantity is being adjusted (can be null when adjusting a variant).</param>
        /// <param name="itemAttribute">The item variant whose quantity is being adjusted (can be null when adjusting a base item).</param>
        /// <returns>
        /// The integer adjustment value to apply:
        /// - If the raw (existing + requested) result would be negative, returns a negative value equal to the existing quantity (zeroing it out).
        /// - Otherwise returns the requested adjustment value (BulkAdjustFieldData.Quantity or 0).
        /// </returns>
        private int GetFinalQuantityAdjustmentValue(ItemInfo? itemInfo, ItemAttributeModel? itemAttribute)
        {
            var quantity = itemInfo != null ? itemInfo.Quantity : itemAttribute?.Quantity;
            if (SelectedTypeOfQuantityChange == PriceQuantityChangeEnum.Adjust)
            {
                var adjustmentValue = (quantity ?? 0) + (BulkAdjustFieldData.Quantity ?? 0);
                if (adjustmentValue < 0)
                {
                    return (0 - (quantity ?? 0));
                }
                else
                {
                    return (BulkAdjustFieldData.Quantity ?? 0);
                }
            }
            else
            {
                if (BulkAdjustFieldData.Quantity == null || BulkAdjustFieldData.Quantity <= 0 || quantity - BulkAdjustFieldData.Quantity == 0)
                {
                    return 0;
                }
                return (BulkAdjustFieldData.Quantity ?? 0);
            }
        }

        /// <summary>
        /// Computes the final price adjustment (amount-based) ensuring the resulting price does not go below zero.
        /// Called from AdjustPriceAmount for both items and variants when applying amount-based price changes.
        /// </summary>
        /// <param name="itemInfo">The base item whose price is being adjusted (null when adjusting a variant).</param>
        /// <param name="itemAttribute">The item variant whose price is being adjusted (null when adjusting a base item).</param>
        /// <returns>
        /// The decimal adjustment amount to apply:
        /// - If (existing + requested) would be negative, returns a negative value equal to the existing price (zeroing it out).
        /// - Otherwise returns the requested adjustment amount (BulkAdjustFieldData.Price or 0m).
        /// </returns>
        private decimal GetFinalPriceAdjustmentValue(ItemInfo? itemInfo, ItemAttributeModel? itemAttribute)
        {
            var price = itemInfo != null ? itemInfo.Price : itemAttribute?.Price;
            var adjustmentValue = (price ?? 0m) + (BulkAdjustFieldData.Price ?? 0m);
            if (adjustmentValue < 0m)
            {
                return (0m - (price ?? 0m));
            }
            else
            {
                return (BulkAdjustFieldData.Price ?? 0m);
            }
        }

        /// <summary>
        /// Computes the final price adjustment (percentage-based) ensuring the resulting price does not go below zero.
        /// Called from AdjustPriceAmount for both items and variants when applying percentage-based price changes.
        /// </summary>
        /// <param name="itemInfo">The base item whose price is being adjusted (null when adjusting a variant).</param>
        /// <param name="itemAttribute">The item variant whose price is being adjusted (null when adjusting a base item).</param>
        /// <returns>
        /// The decimal adjustment amount derived from (existing price * percentage / 100):
        /// - If (existing + percentage-based adjustment) would be negative, returns a negative value equal to the existing price (zeroing it out).
        /// - Otherwise returns the percentage-based adjustment portion.
        /// </returns>
        private decimal GetFinalPricePercentAdjustmentValue(ItemInfo? itemInfo, ItemAttributeModel? itemAttribute)
        {
            var price = itemInfo != null ? itemInfo.Price : itemAttribute?.Price;
            var adjustmentValue = (price ?? 0m) + ((price ?? 0m) * (BulkAdjustFieldData.Price ?? 0m) / 100m);
            if (adjustmentValue < 0m)
            {
                return (0m - (price ?? 0m));
            }
            else
            {
                return ((price ?? 0m) * (BulkAdjustFieldData.Price ?? 0m) / 100m);
            }
        }

        /// <summary>
        /// Locates and returns the parent item that contains the specified variant attribute.
        /// Called from AdjustQuantityForVariants and AdjustPriceAmount to associate variant updates with their parent item.
        /// </summary>
        /// <param name="attribute">The variant attribute whose parent item is being searched.</param>
        /// <returns>The parent ItemInfo if found; otherwise null.</returns>
        private ItemInfo? FindItemContainingAttribute(ItemAttributeModel attribute)
        {
            return QuantityPriceApi.ItemListing
                .FirstOrDefault(item =>
                    item.ItemAttributes != null &&
                    item.ItemAttributes.Any(attr => attr.ItemId == attribute.ItemId));
        }

        /// <summary>
        /// Enables or disables the Confirm button based on presence of at least one adjustment value (quantity or price) and a reason.
        /// Called from the setters of Quantity, Price, Reason and from OnFocusLostForQuantity / OnFocusLostForPrice to refresh UI state.
        /// </summary>
        private void EnableOrDisableConfirmButton()
        {
            IsConfirmButtonDisabled = !((!Quantity.IsNullOrEmpty() || !Price.IsNullOrEmpty()) && !Reason.IsNullOrEmpty());
            InvokeAsync(StateHasChanged);
        }

        /// <summary>
        /// Applies validation and formatting rules when the price adjustment type changes (amount vs percentage).
        /// Ensures percentage adjustments stay within -100 to 100 and updates the bound Price string.
        /// Called from the SelectedTypeOfPrice property setter and OnFocusLostForPrice.
        /// </summary>
        private void CheckAndAdjustPriceBasedOnTypeOfAdjustment()
        {
            if (SelectedTypeOfPrice == PriceAdjustmentEnum.Percentage)
            {
                if (BulkAdjustFieldData.Price > 100)
                {
                    BulkAdjustFieldData.Price = 100;
                }
                else if (BulkAdjustFieldData.Price < -100)
                {
                    BulkAdjustFieldData.Price = 100;
                }
            }
            if (BulkAdjustFieldData.Price != null)
            {
                Price = BulkAdjustFieldData.Price.Value.ToString("F2") ?? string.Empty;
            }
        }
    }
}
