using Common.Utility.Models.Inventory.Item;
using Common.Utility.Models.ScreenLayoutModels;
using EmbeddedApiInterface.Service;
using Microsoft.AspNetCore.Components;
using MudBlazor;
using Nextended.Core.Extensions;
using StoreApi;
using StoreInterface.Models.Item;
using StoresUI.Shared.Resources;
using StoresUI.Shared.Utils;
using StoreUI.Pages.Interfaces;
using StoreUI.Pages.Pages.CommonComponents.Inventory;
using System.ComponentModel.DataAnnotations;
using System.Text.RegularExpressions;
using Common.Utility.Barcode.Policy;
using MudBlazor.Utilities;
using StoreUI.Pages.Pages.CommonComponents;

namespace StoreUI.Pages.Pages.InventoryFeature.Items
{
    public partial class ConfigureVariantDialog: IDisposable
    {
        [CascadingParameter]
        private MudDialogInstance? MudDialog { get; set; }
        [Inject] IDialogService DialogService { get; set; }
        [Inject] IBarcodeHelper BarcodeHelper { get; set; }

        /// <summary>
        /// This param is used to trigger visibility of the loader.
        /// </summary>
        private bool _isLoading;
        public bool IsLoading
        {
            get => _isLoading;
            set
            {
                _isLoading = value;
                InvokeAsync(StateHasChanged);
            }
        }

        /// <summary>
        /// This method is bound with the cancel button click.
        /// 
        /// This method will be called when cancel button is pressed,
        /// and on press, this method will check, whether any changes
        /// in the dialog is made or not.
        /// 
        /// If changes are made, the unsaved changes dialog will 
        /// appear to the user else user can safely close the dialog.
        /// </summary>
        private async void Cancel() 
        {
            if(InitialTrackInventoryStatus == TrackInventory && Utilities.IsBothInstancesSame(Variants, InitialVariants))
            {
                MudDialog?.Cancel();
            }
            else
            {
                bool result = await ShowDialog(Strings.ChangesNotSavedTitle, Strings.ChangesNotSavedMsg, true, Strings.KeepEditing, Strings.DiscardChanges);
                if (!result)
                {
                    MudDialog?.Cancel();
                }
            }
        }

        /// <summary>
        /// This param is bound in the UI with the checkbox of 
        /// track inventory.
        /// 
        /// If this flag is true, then quantity and reorder point
        /// columns will be enabled for user to insert the data.
        /// 
        /// else this flag will make the quantity and reorder point
        /// column disabled.
        /// 
        /// One thing to note is that if no quantity is inserted while
        /// this flag is true (Track Inventory is checked), quantities 
        /// will in initialized with 0 by default.
        /// </summary>
        private bool trackInventory = false;
        public bool TrackInventory 
        { 
            get => trackInventory; 
            set 
            { 
                trackInventory = value;
                if (!value)
                {
                    Variants.ForEach(item => 
                    {
                        item.ErrorForTotalQuantity = false;
                        item.ErrorForReorderPoint = false;
                    });
                }
            }
        }

        [Parameter]
        public bool Disable { get; set; } = false;

        [Parameter]
        public string Class { get; set; } = string.Empty;

        public bool AllowItemField { get; set; } = false;

        public string GetInputCss()
        {
            return new CssBuilder().AddClass("input-text-style",true).AddClass("add-item-text-field",Disable).Build();
        }

        /// <summary>
        /// This param is used outside of razor component to set and 
        /// provide the data to this component.
        /// 
        /// This param must contain data to show in the dialog table,
        /// i.e. Variant name and their combination.
        /// </summary>
        [Parameter, Required]
        public List<VariantsList> Variants { get; set; } = new();

        /// <summary>
        /// This param contains the Ids of Deleted images.
        /// </summary>
        private List<string> DeletedImageIds { get; set; } = new();

        /// <summary>
        /// This param is used to save the current selected variant
        /// in case for the barcode data saving especially.
        /// </summary>
        private VariantsList CurrentSelectedVariant { get; set; } = new VariantsList();

        /// <summary>
        /// This flag is used to save the state of passed value
        /// of TrackInventory.
        /// 
        /// This is useful to check whethere there were any changes made
        /// to the checkbox or not.
        /// 
        /// This is used to check and show the unsaved changes dialog.
        /// </summary>
        private bool InitialTrackInventoryStatus = false;

        /// <summary>
        /// This param is used to store the data of Variants which just
        /// arrived in this dialog.
        /// 
        /// This param is used to show the unsaved changes dialog by 
        /// verifying the changes made if any through this variable's data.
        /// </summary>
        private List<VariantsList> InitialVariants = new();


        private void OnClickOfEdit()
        {
            AllowItemField = true;
        }

        /// <summary>
        /// This method is called from the click of Save and Exit button.
        /// 
        /// Upon click of this button, Ignorable values from the model are
        /// Cleaned and validations are performed to verify the data.
        /// 
        /// while verification if isValidationTriggered flag is triggered, 
        /// dialog will not close and will show the errors for user to fix.
        /// otherwise data will be set to the calling screen in form of 
        /// Tuple with 3 variables.
        /// </summary>
        private void OnClickOfSaveAndExit()
        {
            bool isValidationTriggered = false;
            CleanIgnoredValuesFromModel();
            isValidationTriggered = CheckForFieldValidation();
            InvokeAsync(StateHasChanged);
            Console.WriteLine(isValidationTriggered);
            if(isValidationTriggered) 
            { 
                return; 
            }
            CleanDataOfQuantityOfNotTracking();
            var returnTuple = Tuple.Create(TrackInventory, Variants,DeletedImageIds);
            MudDialog?.Close(DialogResult.Ok(returnTuple));
        }

        /// <summary>
        /// This method will be called when any param is passed to this component.
        /// </summary>
        protected override void OnParametersSet()
        {
            base.OnParametersSet();
            TrackInventory = Variants.FirstOrDefault(item => item.Quantity != null && item.Quantity >= 0) != null;
            InitialTrackInventoryStatus = TrackInventory;
            InitialVariants = Variants.Clone();
        }

        /// <summary>
        /// Handles the logic for deleting a specified variant item 
        /// from the list of variants.
        /// </summary>
        /// 
        /// <param name="variant">The variant item to be removed.</param>
        private void OnClickOfDeleteButton(VariantsList variant)
        {
            Variants.Remove(variant);
        }

        /// <summary>
        /// Checks if there are any items in the list of variants.
        /// </summary>
        /// 
        /// <returns>
        /// Returns true if the list contains at least one item; 
        /// otherwise, false.
        /// </returns>
        private bool IsThereItemsInList()
        {
            return Variants.Count > 0;
        }

        /// <summary>
        /// Placeholder method for displaying an information dialog
        /// about SKU (Stock Keeping Unit).
        /// To be implemented in the future.
        /// </summary>
        private void OnClickOfInfoSkuButton()
        {
            //TODO In future info dialog will come here for SKU.
        }

        /// <summary>
        /// Determines the opacity value for the delete icon based 
        /// on the number of items in the variants list.
        /// 
        /// Returns a lower opacity (disabled look) if there is 
        /// only one item in the list.
        /// </summary>
        /// 
        /// <returns>
        /// A string representing the CSS opacity style for the delete icon.
        /// </returns>
        private string GetDeleteIconOpacity()
        {
            return Variants.Count == 1 ? "opacity: 0.5" : "opacity:1.0";
        }

        /// <summary>
        /// Validates a list of variant items by checking specific 
        /// field validations such as price, SKU, total quantity,
        /// reorder point, and barcode data.
        /// </summary>
        /// 
        /// <returns>
        /// Returns a boolean value indicating whether any of the 
        /// validations were triggered. If any validation fails 
        /// for any of the items in the list, it returns true; otherwise, false.
        /// </returns>
        private bool CheckForFieldValidation()
        {
            bool isValidationTriggered = false;
            Variants.ForEach(item => 
            {
                var isPriceValidationTriggered = CheckForPriceValidation(item);
                var isSkuValidationTriggered = CheckForSkuValidation(item);
                var isTotalQuantityValidationTriggered = CheckForTotalQuantityValidation(item);
                var isReorderPointValidationTriggered = CheckForReorderPointValidation(item);
                var isBarcodeValidationTriggered = CheckForBarcodeDataValidation(item);
                if (isPriceValidationTriggered || 
                    isSkuValidationTriggered|| 
                    isTotalQuantityValidationTriggered||
                    isBarcodeValidationTriggered ||
                    isReorderPointValidationTriggered) 
                { 
                    isValidationTriggered = true;
                }
            });
            return isValidationTriggered;
        }

        /// <summary>
        /// Validates the barcode data of a given variant item based on 
        /// specific criteria such as length and format. 
        /// 
        /// Updates the validation error flags and messages if the barcode
        /// fails validation.
        /// </summary>
        /// 
        /// <param name="item">The variant item to validate.</param>
        /// 
        /// <returns>
        /// Returns a boolean value indicating whether the validation was triggered.
        /// 
        /// If the barcode is invalid (either due to incorrect length or non-numeric characters), 
        /// it returns true; otherwise, false.
        /// </returns>
        private bool CheckForBarcodeDataValidation(VariantsList item)
        {
            bool isValidationTriggered = false;
            if (!item.Barcode.IsNullOrEmpty())
            {
                if (item.Barcode.Length != 12)
                {
                    item.IsErrorForProperBarcode = true;
                    item.IsErrorForProperBarcodeMsg = Strings.PleaseEnterProperBarcode; 
                    isValidationTriggered = true;
                }
                else if (!Regex.IsMatch(item.Barcode.ToString() ?? string.Empty, AppStrings.AllowedNumericPattern))
                {
                    item.IsErrorForProperBarcode = true;
                    item.IsErrorForProperBarcodeMsg = Strings.OnlyNumberAllowed;
                    isValidationTriggered = true;
                }
                foreach (var data in Variants)
                {
                    if (!data.Barcode.IsNullOrEmpty() && data.Barcode.Equals(item.Barcode?.Trim()))
                    {
                        if (Variants.Count(v => v.Barcode?.Trim().Equals(item.Barcode?.Trim()) ?? false) > 1)
                        {
                            item.IsErrorForProperBarcode = true;
                            item.IsErrorForProperBarcodeMsg = string.Format(Strings.DataAlreadyExist, Strings.Barcode);
                            isValidationTriggered = true;
                        }
                    }
                }
            }
            return isValidationTriggered;
        }

        /// <summary>
        /// Validates the price field of a given variant 
        /// item based on predefined constraints such as 
        /// maximum allowable price, minimum allowable 
        /// price, and non-empty values.
        /// 
        /// Updates the validation error flags and messages 
        /// if the price fails validation.
        /// </summary>
        /// 
        /// <param name="item">The variant item to validate.</param>
        /// 
        /// <returns>
        /// Returns a boolean value indicating whether the 
        /// validation was triggered.
        /// 
        /// If the price is invalid (out of range or empty), 
        /// it returns true; otherwise, false.
        /// </returns>
        private bool CheckForPriceValidation(VariantsList item) 
        {
            bool isValidationTriggered = false;
            if (item.Price != null && !((item.Price.ToString() ?? string.Empty).Equals(string.Empty)))
            {
                if (item.Price > 99999.99m || item.Price < 0)
                {
                    item.ErrorForPrice = true;
                    item.ErrorForPriceMsg = Strings.PriceRangeValidationMessage;
                    isValidationTriggered = true;
                }
                else
                {
                    item.ErrorForPrice = false;
                    item.ErrorForPriceMsg = string.Empty;
                }
            }
            return isValidationTriggered;
        }

        /// <summary>
        /// Validates the SKU (Stock Keeping Unit) field of a 
        /// given variant item by ensuring it matches the 
        /// allowed alphanumeric and dash pattern.
        /// 
        /// Updates validation error flags and messages if the 
        /// SKU fails validation.
        /// </summary>
        /// 
        /// <param name="item">The variant item whose SKU needs validation.</param>
        /// 
        /// <returns>
        /// Returns a boolean value indicating whether the 
        /// validation was triggered.
        /// 
        /// If the SKU is invalid (does not match the pattern), 
        /// it returns true; otherwise, false.
        /// </returns>
        private bool CheckForSkuValidation(VariantsList item)
        {
            bool isValidationTriggered = false;
            if (!item.Sku.IsNullOrEmpty())
            {
                item.ErrorForSKU = false;
                foreach (var data in Variants)
                {
                    if (!data.Sku.IsNullOrEmpty() && data.Sku.Trim().Equals(item.Sku?.Trim()))
                    {
                        if (Variants.Count(v => v.Sku.Trim().Equals(item.Sku?.Trim())) > 1)
                        {
                            item.ErrorForSKU = true;
                            item.ErrorForSKUMsg = string.Format(Strings.DataAlreadyExist, item.Sku);
                            isValidationTriggered = true;
                        }
                    }
                }
            }
            else
            {
                item.ErrorForSKU = true;
                item.ErrorForSKUMsg = Strings.PleaseEnterSKU;
                isValidationTriggered = true;
            }
            return isValidationTriggered;
        }

        /// <summary>
        /// Validates the total quantity field of a given variant item 
        /// based on inventory tracking constraints.
        /// 
        /// Ensures the quantity is within the allowed range and updates 
        /// validation error flags and messages if the field fails validation.
        /// </summary>
        /// 
        /// <param name="item">
        /// The variant item whose total quantity needs 
        /// validation.
        /// </param>
        /// 
        /// <returns>
        /// Returns a boolean value indicating whether the validation was 
        /// triggered.
        /// 
        /// If the total quantity is invalid (out of range), 
        /// it returns true; otherwise, false.
        /// </returns>
        private bool CheckForTotalQuantityValidation(VariantsList item) 
        {
            bool isValidationTriggered = false;
            if(TrackInventory)
            {
                if(item.Quantity == null && item.ReorderPoint != null)
                {
                    item.ErrorForTotalQuantity = true;
                    item.ErrorForTotalQuantityMsg = Strings.TotalQuantityEmptyValidationMsg ;
                    isValidationTriggered = true;
                }
                else if (item.Quantity < 0 || item.Quantity > 99999)
                {
                    item.ErrorForTotalQuantity = true;
                    item.ErrorForTotalQuantityMsg = Strings.TotalQuantityRangeValidationMsg;
                    isValidationTriggered = true;
                }
                else
                {
                    item.ErrorForTotalQuantity = false;
                }
            }
            return isValidationTriggered;
        }

        /// <summary>
        /// Validates the reorder point field of a given variant 
        /// item based on inventory tracking constraints.
        /// 
        /// Ensures the reorder point is a valid numeric value 
        /// within the allowed range and that it does not 
        /// exceed the total quantity.
        /// 
        /// Updates validation error flags and messages if the 
        /// field fails validation.
        /// </summary>
        /// 
        /// <param name="item">
        /// The variant item whose reorder point needs validation.
        /// </param>
        /// 
        /// <returns>
        /// Returns a boolean value indicating whether the 
        /// validation was triggered.
        /// 
        /// If the reorder point is invalid (out of range or 
        /// larger than the total quantity), it returns true; 
        /// otherwise, false.
        /// </returns>
        private bool CheckForReorderPointValidation(VariantsList item) 
        {
            bool isValidationTriggered = false;
            if (TrackInventory)
            {
                if (item.ReorderPoint < 0 || item.ReorderPoint > 99999)
                {
                    item.ErrorForReorderPoint = true;
                    item.ErrorForReorderPointMsg = Strings.ReorderPointRangeValidationMsg;
                    isValidationTriggered = true;
                }
                else
                {
                    item.ErrorForReorderPoint = false;
                }
            }
            return isValidationTriggered;
        }

        /// <summary>
        /// Copies the price of the first variant in the list 
        /// to all other variant items.
        /// 
        /// Updates the UI state to reflect the changes.
        /// </summary>
        private void OnClickOfCopyAllPrice()
        {
            var price = Variants[0].Price;
            if (price != null)
            {
                Variants.ForEach(item => item.Price = price);
            }
            InvokeAsync(StateHasChanged);
        }

        /// <summary>
        /// Copies the total quantity of the first variant in the 
        /// list to all other variant items.
        /// 
        /// Updates the UI state to reflect the changes.
        /// </summary>
        private void OnClickOfCopyAllTotalQuantity()
        {
            var totalQuantity = Variants[0].Quantity;
            if (totalQuantity != null)
            {
                Variants.ForEach(item => item.Quantity = totalQuantity);
            }
            InvokeAsync(StateHasChanged);
        }

        /// <summary>
        /// Copies the reorder point of the first variant in 
        /// the list to all other variant items.
        /// 
        /// Updates the UI state to reflect the changes.
        /// </summary>
        private void OnClickOfCopyAllReorderPoint()
        {
            var reorderPoint = Variants[0].ReorderPoint;
            if (reorderPoint != null)
            {
                Variants.ForEach(item => item.ReorderPoint = reorderPoint);
            }
            InvokeAsync(StateHasChanged);
        }

        /// <summary>
        /// Clears the total quantity and reorder point values 
        /// of all variant items when inventory tracking is 
        /// disabled.
        /// </summary>
        private void CleanDataOfQuantityOfNotTracking()
        {
            if (!TrackInventory)
            {
                Variants.ForEach(item => 
                {
                    item.Quantity = null;
                    item.ReorderPoint = null;
                });
            }
            else
            {
                Variants.ForEach(item =>
                {
                    if (item.Quantity == null)
                    {
                        item.Quantity = 0;
                    }
                });
            }
        }

        /// <summary>
        /// This method contains the general implementation of the dialog 
        /// which is used in multiple places.
        /// 
        /// This dialog shows the informative dialog to the user. As StoreGeneralDialog
        /// this method is userful for showing any warning, updates or any information to
        /// the user.
        /// </summary>
        /// 
        /// <param name="title">
        /// This param contains the title of the dialog to be visible when dialog is open.
        /// </param>
        /// 
        /// <param name="contentText">
        /// This param contains the dialog text to be shown in the dialog.
        /// </param>
        /// 
        /// <param name="showNegativeButton">
        /// This param asks whether there shall be the negative button or not.
        /// </param>
        /// 
        /// <param name="positiveBtnText">
        /// This param asks for the text to be shown on the positive button.
        /// </param>
        /// 
        /// <param name="negativeBtnText">
        /// This param asks for the text to be shown on the negative button.
        /// </param>
        /// 
        /// <returns>
        /// True : If user has given positive response.
        /// False : If user has given negative response.
        /// </returns>
        private async Task<bool> ShowDialog(string title, string contentText, bool showNegativeButton, string positiveBtnText, string? negativeBtnText)
        {
            var parameters = new DialogParameters<StoreGeneralDialog>
            {
                { dialog => dialog.ContentText, contentText },
                { dialog => dialog.PositiveBtnTxt, positiveBtnText },
                { dialog => dialog.NegativeBtnTxt, negativeBtnText ?? Strings.Cancel},
                { dialog => dialog.IsShowNegativeButton, showNegativeButton},
                { dialog => dialog.DialogTitle, title},
                { dialog => dialog.VariantData, MudBlazor.Variant.Text}
            };

            var confirmationDialog = await DialogService.ShowAsync<StoreGeneralDialog>(null, parameters, StoreGeneralDialog.GetDialogOptions());

            var result = await confirmationDialog.Result;

            return result != null && !result.Canceled;
        }

        /// <summary>
        /// This method is bound with the UI component of info icon on Price.
        /// 
        /// Upon click it will show the informative dialog to the user that
        /// if price field is left blank in the variats dialog, the default
        /// price entered in the form will be considered for the particular 
        /// variant.
        /// </summary>
        private async void OnClickOfInfoPriceButton()
        {
            await ShowDialog(Strings.PriceInfoDialogTitle, Strings.PriceInfoDialogContent, false, Strings.Ok, null);
        }

        /// <summary>
        /// this method resets the variables which are not in use for the UI.
        /// 
        /// This is essential as other params of model used for validation 
        /// might persist and show the validation upon loading the edit flow.
        /// </summary>
        private void CleanIgnoredValuesFromModel()
        {
            if (!Variants.IsNullOrEmpty())
            {
                Variants.ForEach(item => item.ResetIgnoredValues());
                InvokeAsync(StateHasChanged);
            }
        }

        /// <summary>
        /// This method is for handling the logic to scan a barcode.
        /// </summary>
        private void OnClickOfScanBarcode(VariantsList variant)
        {
            CurrentSelectedVariant = variant;

            var policy = BarcodeScanPolicies.UpcAWithEan13Normalization()
                .WithMessage(Strings.BarcodeFormatUnsupported);

            BarcodeHelper.OpenBarCodeScanner(
                showFilePicker: false,
                onScanOfBarcode: EventCallback.Factory.Create<string>(this, OnScanOfBarcode),
                policy: policy);
        }

        private void OnScanOfBarcode(string barcode)
        {
            CurrentSelectedVariant.Barcode = barcode;
            CurrentSelectedVariant.BarcodeImageBase64 = null;
            CurrentSelectedVariant.IsBarcodeFieldReadyOnly = true;
        }

        private async void OnClearOfBarcode(VariantsList variant)
        {
            var isConfirmedByUser = await ShowDialog(Strings.DeleteBarcode, Strings.DeleteBarcodeMsg, true, Strings.Delete, Strings.Cancel);
            if (isConfirmedByUser)
            {
                variant.Barcode = null;
                variant.BarcodeImageBase64 = null;
                variant.IsBarcodeFieldReadyOnly = false;
                variant.IsErrorForProperBarcode = false;
                variant.IsErrorForProperBarcodeMsg = string.Empty;
                await InvokeAsync(StateHasChanged);
            }
        }

        /// <summary>
        /// This method is for handling the logic to generate a barcode.
        /// </summary>
        private async void OnClickOfGenerateBarcode(VariantsList variant)
        {
            IsLoading = true;
            CurrentSelectedVariant = variant;
            variant.IsErrorForProperBarcode = false;
            var getGeneratedBarcodeData = string.Empty;

            ResponseWrapper<UpcResponse> response = await TerminalData.DataApi.ItemGetUpc();
            if (response != null && response.IsSuccess && response.Data != null)
            {
                getGeneratedBarcodeData = response.Data.Code;
                var result = await BarcodeHelper.GenerateBarcode(getGeneratedBarcodeData);
                if (result.IsSuccess)
                {
                    variant.BarcodeImageBase64 = result.Data;
                    variant.Barcode = getGeneratedBarcodeData;
                    variant.IsBarcodeFieldReadyOnly = true;
                    await InvokeAsync(StateHasChanged);
                }
                else
                {
                    await ShowDialog("Error", result.Message ?? string.Empty, false, Strings.Ok, null);
                }
            }
            else
            {
                await ShowDialog("Error", response?.Error?.Errors.FirstOrDefault()?.Message ?? string.Empty, false, Strings.Ok, null);
            }
            IsLoading = false;
            await InvokeAsync(StateHasChanged);
        }

        private string GetValidBarcodeData(VariantsList variant)
        {
            var data = Utilities.GenerateRandom11Digits();
            var checksum = Utilities.CalculateUPCAChecksum(data);
            return data + checksum;
        }

        protected override void OnInitialized()
        {
            base.OnInitialized();
            BarcodeHelper.BarcodeResultHandler += BarcodeHelper_VariantBarcodeResultHandler;
            SetReadOnlyForVariantsBarcodeField();
        }

        private void SetReadOnlyForVariantsBarcodeField()
        {
            //setting the readonly flag to the listing to restrict user from making change in the barcode field.
            foreach (var variant in Variants)
            {
                variant.IsBarcodeFieldReadyOnly = !variant.Barcode.IsNullOrEmpty();
            }
        }

        private string GetImageFromBase64(string barcodeBase64)
        {
            if (barcodeBase64.Equals(string.Empty))
            {
                return AppStrings.MediaUploadIconPath;
            }
            else
            {
                return $"data:image/png;base64,{barcodeBase64}";
            }
        }

        private async Task OnClickOfBarcodeImage(string barcodeBase64)
        {
            var parameters = new DialogParameters<BarcodeImageViewDialog>
            {
                { dialog => dialog.ImageBase64, barcodeBase64 }
            };
            var options = new DialogOptions() { BackdropClick = false, CloseButton = false, MaxWidth = MaxWidth.Small, CloseOnEscapeKey = false, FullWidth = true, BackgroundClass = "background-blur-class" };
            var confirmationDialog = await DialogService.ShowAsync<BarcodeImageViewDialog>(null, parameters, options);
        }

        public void Dispose()
        {
            BarcodeHelper.BarcodeResultHandler -= BarcodeHelper_VariantBarcodeResultHandler;
        }

        private async void BarcodeHelper_VariantBarcodeResultHandler(object? sender, Common.Utility.Models.BarcodeResult e)
        {
            if (e.IsSuccess)
            {
                if (Utilities.IsValidUPCA(e.Data))
                {
                    CurrentSelectedVariant.Barcode = e.Data;
                    CurrentSelectedVariant.BarcodeImageBase64 = null;
                    CurrentSelectedVariant.IsBarcodeFieldReadyOnly = true;
                    await InvokeAsync(StateHasChanged);
                }
                else
                {
                    if (!e.Data.IsNullOrEmpty())
                    {
                        await ShowDialog(Strings.InvalidBarcode, Strings.BarcodeFormatUnsupported, false, Strings.Ok, null);
                    }
                }
            }
            else
            {
                await ShowDialog(Strings.InvalidBarcode, Strings.UnableToReadBarcode, false, Strings.Ok, null);
            }
        }

         public bool IsUploadedImageExists(VariantsList variant) {
            return !(variant.UploadedVariantImages.IsNullOrEmpty());
        }

        /// <summary>
        /// Handles the logic for deleting a specified variant item 
        /// from the list of variants.
        /// </summary>
        /// 
        /// <param name="variant">The variant item'images to be added.</param>
        private async void OnClickOfUploadButton(VariantsList variant)
        {
            var parameters = new DialogParameters<ItemVariantImageUploadDialog>
            {
                { dialog => dialog.VariantName, variant.VariantName },
                { dialog => dialog.UploadedImages,variant.UploadedVariantImages},
                { dialog => dialog.Disable,Disable},
            };
            var options = new DialogOptions
            {
                NoHeader = false,
                FullWidth = true,
                CloseButton = false,
                BackdropClick = false,
                CloseOnEscapeKey = false,
                MaxWidth = MaxWidth.Small,
                BackgroundClass = "background-blur-class"
            };
            var dialog = await DialogService.ShowAsync<ItemVariantImageUploadDialog>(null, parameters, options);
            var result = await dialog.Result;
            if (result != null && !result.Canceled)
            {
                var returnData = result.Data as Tuple<List<FileUpload>, List<string>>;
                variant.UploadedVariantImages = returnData.Item1;
                DeletedImageIds.AddRange(returnData.Item2);
                await InvokeAsync(StateHasChanged);
            }
            else
            {
               
            }
        }
        private async Task UploadImage(FileUpload? fileUpload)
        {
            byte[] bytes = System.Convert.FromBase64String(fileUpload.FileBase64);
            var response = await TerminalData.DataApi.ImageUpload(bytes, fileUpload.FileMIMEType, new StoreInterface.Models.Image.ImageUploadRequest()
            {
                Body = bytes,
               
            });
            if (response.IsSuccess)
            {

            }
        }
    }
}
