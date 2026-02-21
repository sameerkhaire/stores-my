using Common.Utility.Barcode.Policy;
using Common.Utility.Models;
using Microsoft.AspNetCore.Components;
using Microsoft.JSInterop;
using MudBlazor;
using StoresUI.Shared.Utils;
using StoreUI.Pages.Interfaces;
using StoreUI.Pages.Pages.ScreenLayoutFeature;
using ZXingBlazor.Components;

namespace Store.WebAssembly.Services
{
    public class BarcodeHelper : IBarcodeHelper
    {
        IJSRuntime JSRuntime { get; set; }
        IDialogService DialogService { get; set; }
        public event EventHandler<BarcodeResult> BarcodeResultHandler;
        public BarcodeHelper(IJSRuntime jSRuntime,IDialogService dialogService)
        {
            JSRuntime = jSRuntime;
            DialogService = dialogService;
        }


        public async Task<BarcodeResult> GenerateBarcode(string data)
        {
            try
            {
                string base64Data = await JSRuntime.InvokeAsync<string>("getBarcodeBytes", "barcodeCanvas", data);
                if (!string.IsNullOrEmpty(base64Data))
                {
                    var base64Image = base64Data; // Display in <img> tag
                    var barcodeBytes = base64Data.Split(',')[1]; // Convert Base64 to byte array
                    return new BarcodeResult()
                    {
                        IsSuccess = true,
                        Data = barcodeBytes,
                        Message = string.Empty
                    };
                }
                else
                {
                    return new BarcodeResult()
                    {
                        IsSuccess = false,
                        Data = string.Empty,
                        Message = AppConstants.BarcodeGenerationException
                    };
                }
                
            }
            catch (Exception ex)
            {
                return new BarcodeResult()
                {
                    IsSuccess = false,
                    Data = string.Empty,
                    Message = AppConstants.BarcodeGenerationException
                };
            }
        }

        public Task<bool> HasPermissions()
        {
            return Task.FromResult(true);
        }
        
        public async void OpenBarCodeScanner(bool showFilePicker, EventCallback<string> onScanOfBarcode, BarcodeScanPolicy policy)
        {
            var parameters = new DialogParameters<ScannerPopup>
            {
                { dialog => dialog.IsBrowseFile, showFilePicker },
                { dialog => dialog.OnScanOfBarcode, onScanOfBarcode },
                { dialog => dialog.DecodeAllFormats, policy.DecodeAllFormats },
                { dialog => dialog.Policy, policy }
            };

            var dialog = await DialogService.ShowAsync<ScannerPopup>(string.Empty, parameters, new DialogOptions());
            _ = await dialog.Result;
        }

        public async Task ReadBarcodeFromImageWeb(BarCodes barcode)
        {
            if (barcode != null)
            {
                await barcode.DecodeFromImage();
            }
        }

        public Task<BarcodeResult> ReadBarcodeFromImageMobile(MemoryStream stream)
        {
            //Not implemented as its Mobile Version Method
            return Task.FromResult(new BarcodeResult());
        }
    }
}
