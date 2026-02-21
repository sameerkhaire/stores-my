using Common.Utility.Barcode.Policy;
using Common.Utility.Models;
using Microsoft.AspNetCore.Components;
using ZXingBlazor.Components;

namespace StoreUI.Pages.Interfaces
{
    public interface IBarcodeHelper
    {
        event EventHandler<BarcodeResult> BarcodeResultHandler;
        Task<bool> HasPermissions();

        Task<BarcodeResult> GenerateBarcode(string data);

        Task ReadBarcodeFromImageWeb(BarCodes barcode);

        Task<BarcodeResult> ReadBarcodeFromImageMobile(MemoryStream stream);
        
        void OpenBarCodeScanner(bool showFilePicker, EventCallback<string> onScanOfBarcode, BarcodeScanPolicy policy);
    }
}
