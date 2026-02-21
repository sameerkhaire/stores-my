using BarcodeScanning;
using Common.Utility.Barcode.Policy;
using Mopups.Pages;
using StoreUI.Pages.Interfaces;
using StoresUI.Shared.Utils;
using Mopups.Services;

namespace Store.MAUI.Pages;

public partial class MobileBarcodeScannerPage : PopupPage, IDisposable
{
    // Safeguards: prevent it from becoming too big
    private const double MaxWidth = 500;
    private const double MaxHeight = 700;
    private const double MinWidth = 280;
    private const double MinHeight = 400;
    
    public event EventHandler<Common.Utility.Models.BarcodeResult>? OnResult;

    private bool _disposed;
    
    private readonly BarcodeScanPolicy _policy;

    private bool _isScanProcessing;
    
    private int _scanHandled = 0; 

    public MobileBarcodeScannerPage(bool isBroweFile, BarcodeScanPolicy? policy = null, ITimerService? timerService = null)
    {
        InitializeComponent();
        
        _policy = policy ?? BarcodeScanPolicies.DecodeAll();

        BroweFile.IsVisible = isBroweFile;
    }

    protected override void OnAppearing()
    {
        base.OnAppearing();
        Scanner.CameraEnabled = true;
    }

    protected override void OnSizeAllocated(double width, double height)
    {
        base.OnSizeAllocated(width, height);

        if (width <= 0 || height <= 0)
            return;

        // --- Width classification ---
        var popupWidth = width switch
        {
            // Compact width
            // Phones in portrait
            < 600 => width * 0.95,
            
            // Medium width
            // Tablets in portrait
            < 840 => width * 0.6,
            
            // Expanded width
            // Tablets in landscape
            < 1200 => width * 0.4,
            
            // Large width
            // Large tablets
            < 1600 => width * 0.35,
            
            // Desktops
            _ => width * 0.2
        };

        // --- Height classification ---
        var popupHeight = height switch
        {
            // Compact height
            // Phones in landscape
            < 480 => height * 0.8,

            // Medium height
            // Phones in portrait, Tablets in landscape
            < 900 => height * 0.7,
            
            // Tablets in portrait
            _ => height * 0.6
        };
        
        RootGrid.WidthRequest = popupWidth;
        RootGrid.HeightRequest = popupHeight;
    }

    private void UploadImage_clicked(object sender, EventArgs e)
    {
        MainThread.BeginInvokeOnMainThread(async void () =>
        {
            try
            {
                var file = await MediaPicker.PickPhotoAsync();
                if (file == null)
                {
                    OnResult?.Invoke(this, new Common.Utility.Models.BarcodeResult()
                    {
                        IsSuccess = true,
                        Data = string.Empty,
                        Message = AppConstants.ImageUploadFailedMessage
                    });
                    return;
                }

                var stream = File.OpenRead(file.FullPath);
                MemoryStream myStream = new MemoryStream();
                stream.CopyTo(myStream);

                var BarcodeService = Application.Current.Handler.MauiContext.Services.GetService<IBarcodeHelper>();
                var decodedResult = await BarcodeService.ReadBarcodeFromImageMobile(myStream);
                OnResult?.Invoke(sender, decodedResult);
            }
            catch (Exception ex)
            {
                OnResult?.Invoke(this, new Common.Utility.Models.BarcodeResult()
                {
                    IsSuccess = true,
                    Data = string.Empty,
                    Message = ex.Message
                });
            }
            finally
            {
                await ClosePopup();
            }
        });
    }

    private static async Task ClosePopup()
    {
        await MopupService.Instance.PopAsync(false);
    }

    private async void OnClose(object? sender, EventArgs e)
    {
        await ClosePopup();
    }

    private void camera_switch_clicked(object? sender, EventArgs e)
    {
        Scanner.CameraFacing
            = Scanner.CameraFacing == CameraFacing.Back ? CameraFacing.Front : CameraFacing.Back;
    }

    private void OnBarcodeScanned(object? sender, OnDetectionFinishedEventArg e)
    {
        if (e.BarcodeResults.Count <= 0)
            return;

        // Ensure only the first invocation proceeds (atomic)
        if (Interlocked.CompareExchange(ref _scanHandled, 1, 0) != 0)
            return;

        // Stop further frames immediately
        Scanner.PauseScanning = true;
        Scanner.CameraEnabled = false;

        try
        {
            Scanner.PauseScanning = true;

            var result = e.BarcodeResults.FirstOrDefault();
            var value = result?.RawValue ?? string.Empty;

            if (_policy.TryProcess(value, out var normalized, out var err))
            {
                OnResult?.Invoke(this, new Common.Utility.Models.BarcodeResult
                {
                    IsSuccess = true,
                    Data = normalized,
                    Message = string.Empty
                });
            }
            else
            {
                OnResult?.Invoke(this, new Common.Utility.Models.BarcodeResult
                {
                    IsSuccess = false,
                    Data = string.Empty,
                    Message = err
                });
            }

            Scanner.PauseScanning = false;
        }
        catch (Exception exception)
        {
            Console.WriteLine(exception);
        }
        finally
        {
            _isScanProcessing = false;
            _ = ClosePopup();
        }
    }

    protected override void OnDisappearing()
    {
        base.OnDisappearing();
        Scanner.CameraEnabled = false;
        Scanner.OnDetectionFinished -= OnBarcodeScanned;
    }

    public void Dispose()
    {
        if (_disposed)
            return;

        _disposed = true;

        OnResult = null;
    }
}