using Common.Utility.Barcode;
using Common.Utility.Barcode.Policy;
using Common.Utility.Models;
using Microsoft.AspNetCore.Components;
using Microsoft.JSInterop;
using MudBlazor;
using StoresUI.Shared.Resources;
using StoresUI.Shared.Utils;
using StoreUI.Pages.Interfaces;
using StoreUI.Pages.Pages.CommonComponents;
using ZXingBlazor.Components;

namespace StoreUI.Pages.Pages.ScreenLayoutFeature
{
    public partial class ScannerPopup
    {
        BarCodes barCodes;
        private bool ShowScanner { get; set; }

        private ZXingOptions _options = new()
        {
            TRY_HARDER = true,
            DecodeAllFormats = true
        };

        [Inject] IJSRuntime JSRuntime { get; set; }

        [Inject] IDialogService DialogService { get; set; }

        [Inject] IBarcodeHelper BarcodeHelper { get; set; }

        [CascadingParameter]
        private MudDialogInstance MudDialog { get; set; }

        public string CloseIcon { get; set; } = AppStrings.CloseIconPath;
        public string BrowseIcon { get; set; } = AppStrings.BrowseIconPath;
        
        [Parameter]
        public BarcodeScanPolicy Policy { get; set; } = BarcodeScanPolicies.DecodeAll();

        [Parameter]
        public EventCallback<string> OnScanOfBarcode { get; set; }

        [Parameter]
        public bool IsBrowseFile { get; set; }

        [Parameter]
        public bool DecodeAllFormats { get; set; }

        protected override void OnInitialized()
        {
            base.OnInitialized();
            bool b = IsBrowseFile;
            ShowScanner = true;
        }

        /// <summary>
        /// This method used for close popup window.
        /// </summary>
        private void OnClickOfCancelButton()
        {
            ShowScanner = false;
            _ = InvokeAsync(StateHasChanged);
            MudDialog.Close();
        }

        private async void OnClickOfBrowseButton()
        {
            await BarcodeHelper.ReadBarcodeFromImageWeb(barCodes);
        }
        private async Task OnError(string message)
        {
            await ShowDialog(Strings.InvalidBarcode, Strings.UnableToReadBarcode, false, Strings.Ok, null);
        }

        private async Task OnScannerResult(BarcodeResult result)
        {
            if (result.IsSuccess)
            {
                if (!Policy.TryProcess(result.Data ?? string.Empty, out var normalized, out var error))
                {
                    var msg = string.IsNullOrWhiteSpace(error) ? Strings.InvalidBarcode : error;
                    await ShowDialog(Strings.InvalidBarcode, msg, false, Strings.Ok, null);
                }
                else if (OnScanOfBarcode.HasDelegate)
                {
                    await OnScanOfBarcode.InvokeAsync(normalized);
                }
            }
            else
            {
                await ShowDialog(Strings.InvalidBarcode, result.Message, false, Strings.Ok, null);
            }

            MudDialog.Close();
        }
        private async Task OnResult(string message)
        {
            if (string.IsNullOrWhiteSpace(message) || !message.All(char.IsDigit))
            {
                await ShowDialog(Strings.InvalidBarcode, message, false, Strings.Ok, null);
            }
            //Library adding 0 for upc a, removing first 0 as EAN doesnot starts with 0
            else if (message.Length == 13 && message[0] == '0')
            {
                message = message.Substring(1);
            }
            if (Utilities.IsValidUPCA(message))
            {
                OnScanOfBarcode.InvokeAsync(message);
                MudDialog.Cancel();
            }
            else
            {
                await ShowDialog(Strings.InvalidBarcode, Strings.BarcodeFormatUnsupported, false, Strings.Ok, null);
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
    }
}
