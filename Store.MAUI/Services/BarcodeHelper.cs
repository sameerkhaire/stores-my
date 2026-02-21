using BarcodeScanning;
using Common.Utility.Barcode.Policy;
using Microsoft.AspNetCore.Components;
using Microsoft.JSInterop;
using Mopups.Services;
using Store.MAUI.Pages;
using StoresUI.Shared.Utils;
using StoreUI.Pages.Interfaces;
using ZXingBlazor.Components;
using BarcodeResult = Common.Utility.Models.BarcodeResult;

namespace Store.MAUI.Services
{
    public class BarcodeHelper(IJSRuntime jSRuntime) : IBarcodeHelper
    {
        public event EventHandler<BarcodeResult>? BarcodeResultHandler;

        private IJSRuntime JSRuntime { get; set; } = jSRuntime;

        private EventCallback<string> _onScanOfBarcodeCallback;
        private bool _hasCallback;

        private int _scannerOpen = 0;

        public async Task<BarcodeResult> GenerateBarcode(string data)
        {
            string base64Data = await JSRuntime.InvokeAsync<string>("getBarcodeBytes", "barcodeCanvas", data);
            if (!string.IsNullOrWhiteSpace(base64Data))
            {
                var barcodeBytes = base64Data.Split(',')[1];
                return new BarcodeResult
                {
                    IsSuccess = true,
                    Data = barcodeBytes,
                    Message = string.Empty
                };
            }

            return new BarcodeResult
            {
                IsSuccess = false,
                Data = string.Empty,
                Message = AppConstants.BarcodeGenerationException
            };
        }

        public async Task<bool> HasPermissions() =>
            await Methods.AskForRequiredPermissionAsync();

        public async void OpenBarCodeScanner(bool showFilePicker, EventCallback<string> onScanOfBarcode, BarcodeScanPolicy policy)
        {
            // Prevent multiple scanner popups (optional but safe)
            if (Interlocked.CompareExchange(ref _scannerOpen, 1, 0) != 0)
                return;

            try
            {
                _onScanOfBarcodeCallback = onScanOfBarcode;
                _hasCallback = onScanOfBarcode.HasDelegate;

                if (!await HasPermissions())
                {
                    await MainThread.InvokeOnMainThreadAsync(() =>
                    {
                        BarcodeResultHandler?.Invoke(this, new BarcodeResult
                        {
                            IsSuccess = false,
                            Data = string.Empty,
                            Message = "Please grant camera permission to scan barcode"
                        });
                    });
                    return;
                }

                var page = new MobileBarcodeScannerPage(showFilePicker, policy);
                page.OnResult += OnBarCodePageResult;

                EventHandler? disappearHandler = null;
                disappearHandler += (_, __) =>
                {
                    page.OnResult -= OnBarCodePageResult;
                    page.Disappearing -= disappearHandler;

                    _onScanOfBarcodeCallback = default;
                    _hasCallback = false;

                    // allow next open
                    Interlocked.Exchange(ref _scannerOpen, 0);
                };
                page.Disappearing += disappearHandler;

                await MainThread.InvokeOnMainThreadAsync(async () =>
                {
                    await MopupService.Instance.PushAsync(page, animate: false);
                });
            }
            catch
            {
                // allow next open in case of exceptions
                Interlocked.Exchange(ref _scannerOpen, 0);
                _onScanOfBarcodeCallback = default;
                _hasCallback = false;
                throw;
            }
        }

        private async void OnBarCodePageResult(object? sender, BarcodeResult e)
        {
            await MainThread.InvokeOnMainThreadAsync(async () =>
            {
                try
                {
                    // If caller provided callback, prefer it for SUCCESS (avoid double-processing)
                    if (e.IsSuccess && !string.IsNullOrWhiteSpace(e.Data) && _hasCallback)
                    {
                        var cb = _onScanOfBarcodeCallback;

                        // Clear session callback immediately (prevents any re-entrancy / second invoke)
                        _onScanOfBarcodeCallback = default;
                        _hasCallback = false;

                        await cb.InvokeAsync(e.Data);
                        return; // do NOT raise BarcodeResultHandler for success when callback exists
                    }

                    // For failures OR when no callback exists, use global event (legacy behavior)
                    BarcodeResultHandler?.Invoke(sender, e);
                }
                catch (Exception ex)
                {
                    Console.WriteLine($"[BarcodeHelper] OnBarCodePageResult error: {ex.Message}");
                }
            });
        }

        private static async Task<BarcodeResult> ReadBarcodeFromImage(MemoryStream stream)
        {
            try
            {
                var results = await Methods.ScanFromImageAsync(stream);

                if (results.Count <= 0)
                {
                    return new BarcodeResult
                    {
                        IsSuccess = false,
                        Data = string.Empty,
                        Message = AppConstants.ImageProcessingFailedMessage
                    };
                }

                return new BarcodeResult
                {
                    IsSuccess = true,
                    Data = results.FirstOrDefault()?.RawValue ?? string.Empty,
                    Message = string.Empty
                };
            }
            catch
            {
                return new BarcodeResult
                {
                    IsSuccess = false,
                    Data = string.Empty,
                    Message = AppConstants.ImageProcessingFailedMessage
                };
            }
        }

        public Task ReadBarcodeFromImageWeb(BarCodes barcode) => Task.CompletedTask;

        public async Task<BarcodeResult> ReadBarcodeFromImageMobile(MemoryStream stream) =>
            await ReadBarcodeFromImage(stream);
    }
}
