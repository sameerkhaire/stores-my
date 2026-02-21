using Common.Utility.Models;
using Microsoft.AspNetCore.Components;
using Microsoft.JSInterop;
using MudBlazor;
using ZXingBlazor.Components;

namespace StoreUI.Pages.Components.Barcode
{
    public partial class ScannerView
    {
        BarcodeReader barcodeReaderCustom;
        [Parameter] public bool ShowScanner { get; set; }

        [Inject] IDialogService DialogService { get; set; }

        [Inject] IJSRuntime? Js { get; set; }

        [Parameter] public EventCallback<BarcodeResult> CustomResult { get; set; }


        protected override void OnInitialized()
        {
            ShowScanner = true;
        }

        private void OnResult(string message)
        {
            CustomResult.InvokeAsync(new BarcodeResult()
            {
                Data = message,
                IsSuccess = true,
                Message = message
            });
            barcodeReaderCustom.Stop();
        }

        private Task OnError(string message)
        {
            Console.WriteLine(message);
            CustomResult.InvokeAsync(new BarcodeResult
            {
                IsSuccess = false,
                Message = "Error",
                Data = string.Empty
            });
            barcodeReaderCustom.Stop();

            return Task.CompletedTask;
        }

        private Task CloseScanner()
        {
            ShowScanner = false;
            return Task.CompletedTask;
        } 

        private async Task OnCameraSwitch()
        {
            if (Js == null)
                return;

            await Js.InvokeVoidAsync("zxingHelper.switchToNextCamera");
        }
    }
}