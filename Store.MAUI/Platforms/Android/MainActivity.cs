using Android.App;
using Android.Content;
using Android.Content.PM;
using Android.Hardware.Usb;
using Android.OS;
using AndroidX.Core.Content;
using Com.RT.Printerlibrary.Connect;
using Com.RT.Printerlibrary.Enumerate;
using Com.RT.Printerlibrary.Observer;
using Couchbase.Lite.Support;
using Store.MAUI.Platforms.Android.BroadcastReceivers;
using Store.MAUI.Platforms.Android.Services;
using StoreUI.Pages.Interfaces;
using UsbReceiptPrinter = BindingAndroidUsbReceiptPrinter;
using NewBinding = NewBindingAndroid.DotNetBinding;
using Android.Bluetooth;
using UsbInterface = Com.RT.Printerlibrary.Connect.UsbInterface;
using NewBindingAndroid;

namespace Store.MAUI;

/// <summary>
/// The main activity for the .NET MAUI Android application.
/// Handles application startup, printer observer registration, and printer state notifications.
/// </summary>
[Activity(
    Theme = "@style/Maui.SplashTheme",
    MainLauncher = true,
    ConfigurationChanges = ConfigChanges.ScreenSize | ConfigChanges.Orientation | ConfigChanges.UiMode | ConfigChanges.ScreenLayout | ConfigChanges.SmallestScreenSize | ConfigChanges.Density)]
public class MainActivity : MauiAppCompatActivity, IPrinterObserver
{
    /// <summary>
    /// Provides USB printer services for the Android platform.
    /// </summary>
    private UsbPrinterService? _usbPrinterService;

    /// <summary>
    /// Provides BLE printer services for the Android platform.
    /// </summary>
    private BlePrinterService? _blePrinterService;

    /// <summary>
    /// Provides card reader services for the Android platform.
    /// </summary>
    private CardReaderService? _cardReaderService;

    /// <summary>
    /// Broadcast receiver instance that listens for system download completion events.
    /// Registered in <see cref="OnCreate(Bundle?)"/> with an <see cref="IntentFilter"/> for <see cref="DownloadManager.ActionDownloadComplete"/>.
    /// Handles opening the downloaded file when the tracked download finishes.
    /// </summary>
    private readonly DownloadReceiver _downloadReceiver = new();

    /// <summary>
    /// Broadcast receiver instance that listens for Bluetooth Low Energy (BLE) device discovery events.
    /// Registered in <see cref="OnStart"/> with an intent filter for BLE device actions.
    /// Handles BLE device found, discovery started, and discovery finished events,
    /// and delegates handling to the <see cref="BlePrinterService"/>.
    /// </summary>
    private readonly BleDeviceReceiver _bleDeviceReceiver = new();

    /// <summary>
    /// Broadcast receiver instance that listens for USB attach / detach events.
    /// 
    /// Purpose:
    /// - Intended to observe physical USB device attach/detach events so the application can
    ///   refresh the list of available USB devices or trigger auto-connect logic.
    /// 
    /// Implementation notes and usage pseudocode:
    /// 1. Instance is created here to maintain a single shared receiver for the activity lifetime.
    /// 2. To enable runtime tracking, register this receiver in OnStart with an intent filter:
    ///      var filter = new IntentFilter(UsbManager.ActionUsbDeviceAttached);
    ///      filter.AddAction(UsbManager.ActionUsbDeviceDetached);
    ///      ContextCompat.RegisterReceiver(this, _usbDeviceReceiver, filter, ContextCompat.ReceiverExported);
    /// 3. In the receiver's OnReceive, extract the UsbDevice from the intent and forward it to
    ///    the platform service (UsbPrinterService) to update the attached device list.
    /// 4. Unregister the receiver in OnStop (UnregisterReceiver(_usbDeviceReceiver)) to avoid leaks.
    /// </summary>
    private readonly UsbDeviceReceiver _usbDeviceReceiver = new();

    /// <summary>
    /// Broadcast receiver instance that listens for USB permission result broadcasts
    /// (action defined by <c>USBReceiptPrinterManager.ActionUsbPermission</c>).
    /// Registered in <see cref="OnCreate(Bundle?)"/> and forwards permission results to the printer service.
    /// </summary>
    private readonly UsbPermissionReceiver _usbPermissionReceiver = new();

    /// <summary>
    /// Broadcast receiver that listens for card reader-related system broadcasts and forwards them to the
    /// platform <see cref="CardReaderService"/> for handling (discovery, pairing, connection, disconnection, and scan timeout).
    /// </summary>
    /// <remarks>
    /// - A single instance is created for the activity lifetime to avoid duplicate registrations.
    /// - Registered in <see cref="OnStart"/> with an <see cref="IntentFilter"/> containing:
    ///   <see cref="CardReaderManager.ActionDeviceFound"/>, <see cref="CardReaderManager.ActionDevicePairing"/>, 
    ///   <see cref="CardReaderManager.ActionDeviceConnected"/>, <see cref="CardReaderManager.ActionDeviceDisconnected"/>, 
    ///   and <see cref="CardReaderManager.ActionDeviceScanTimeout"/>.
    /// - The receiver should be unregistered in <see cref="OnStop"/> to prevent memory leaks.
    /// - The receiver delegates events to the injected <see cref="CardReaderService"/> so that the service
    ///   can update its discovered devices list, manage pairing/confirmation, and maintain connection state.
    /// </remarks>
    private readonly CardReaderDeviceReceiver _cardReaderDeviceReceiver = new();

    /// <summary>
    /// Called when the activity is created.
    /// Initializes platform services, enables WebView debugging in debug mode, and registers the printer observer.
    /// </summary>
    /// <param name="savedInstanceState">The previously saved instance state, if any.</param>
    protected override void OnCreate(Bundle? savedInstanceState)
    {
        base.OnCreate(savedInstanceState);
        Droid.Activate(this);

        NewBinding.Instance?.RegisterPermissionLauncher(this);

#if DEBUG
        Android.Webkit.WebView.SetWebContentsDebuggingEnabled(true);
#endif
        _usbPrinterService = IPlatformApplication.Current?.Services?.GetService<IUsbPrinterService>() as UsbPrinterService;
        _blePrinterService = IPlatformApplication.Current?.Services?.GetService<IBlePrinterService>() as BlePrinterService;
        _cardReaderService = IPlatformApplication.Current?.Services?.GetService<ICardReaderService>() as CardReaderService;
        PrinterObserverManager.Instance?.Add(this);
    }

    /// <summary>
    /// Called when the activity is started.
    /// Registers broadcast receivers for download completion, BLE device discovery, USB permission, and USB device attach/detach events.
    /// </summary>
    protected override void OnStart()
    {
        base.OnStart();

        // Register the download receiver
        var downloadIntentFilter = new IntentFilter(DownloadManager.ActionDownloadComplete);
        ContextCompat.RegisterReceiver(this, _downloadReceiver, downloadIntentFilter, ContextCompat.ReceiverExported);

        // Register the BLE device receiver
        var bleDeviceIntentFilter = new IntentFilter(BluetoothDevice.ActionFound);
        bleDeviceIntentFilter.AddAction(BluetoothAdapter.ActionDiscoveryStarted);
        bleDeviceIntentFilter.AddAction(BluetoothAdapter.ActionDiscoveryFinished);
        ContextCompat.RegisterReceiver(this, _bleDeviceReceiver, bleDeviceIntentFilter, ContextCompat.ReceiverExported);

        // Register the USB permission receiver
        var usbPermissionIntentFilter = new IntentFilter(UsbReceiptPrinter.USBReceiptPrinterManager.ActionUsbPermission);
        ContextCompat.RegisterReceiver(this, _usbPermissionReceiver, usbPermissionIntentFilter, ContextCompat.ReceiverNotExported);

        // Register the USB device attached/detached receiver
        var usbDeviceIntentFilter = new IntentFilter(UsbManager.ActionUsbDeviceAttached);
        usbDeviceIntentFilter.AddAction(UsbManager.ActionUsbDeviceDetached);
        ContextCompat.RegisterReceiver(this, _usbDeviceReceiver, usbDeviceIntentFilter, ContextCompat.ReceiverExported);

        // Register the card reader device receiver
        var cardReaderIntentFilter = new IntentFilter(CardReaderManager.ActionDeviceFound);
        cardReaderIntentFilter.AddAction(CardReaderManager.ActionDevicePairing);
        cardReaderIntentFilter.AddAction(CardReaderManager.ActionDeviceConnected);
        cardReaderIntentFilter.AddAction(CardReaderManager.ActionDeviceScanTimeout);
        cardReaderIntentFilter.AddAction(CardReaderManager.ActionDeviceDisconnected);
        cardReaderIntentFilter.AddAction(CardReaderManager.ActionDeviceFailedToConnect);
        cardReaderIntentFilter.AddAction(CardReaderManager.ActionDeviceFirmwareUpdateStarted);
        cardReaderIntentFilter.AddAction(CardReaderManager.ActionDeviceFirmwareUpdateFinished);
        cardReaderIntentFilter.AddAction(CardReaderManager.ActionDeviceFirmwareUpdateInProgress);

        cardReaderIntentFilter.AddAction(BluetoothAdapter.ActionDiscoveryStarted);
        cardReaderIntentFilter.AddAction(BluetoothAdapter.ActionDiscoveryFinished);
        ContextCompat.RegisterReceiver(this, _cardReaderDeviceReceiver, cardReaderIntentFilter, ContextCompat.ReceiverExported);
    }

    /// <summary>
    /// Called when the activity is stopped.
    /// Unregisters all broadcast receivers to avoid memory leaks.
    /// </summary>
    protected override void OnStop()
    {
        UnregisterReceiver(_downloadReceiver);
        UnregisterReceiver(_bleDeviceReceiver);
        UnregisterReceiver(_usbDeviceReceiver);
        UnregisterReceiver(_usbPermissionReceiver);
        UnregisterReceiver(_cardReaderDeviceReceiver);
        base.OnStop();
    }

    /// <summary>
    /// Handles the result of permission requests.
    /// For BLE permission requests, forwards the result to the BLE printer service.
    /// Otherwise, calls the base implementation.
    /// </summary>
    /// <param name="requestCode">The request code passed in the permission request.</param>
    /// <param name="permissions">The requested permissions.</param>
    /// <param name="grantResults">The grant results for the corresponding permissions.</param>
    public override void OnRequestPermissionsResult(int requestCode, string[] permissions, Permission[] grantResults)
    {
        if (requestCode == UsbReceiptPrinter.BLEReceiptPrinterManager.BlePermissionRequestCode)
        {
            var permissionDictionary = new Dictionary<string, bool>();
            for (int i = 0; i < permissions.Length; i++)
            {
                permissionDictionary.Add(permissions[i], grantResults[i] == Permission.Granted);
            }
            _blePrinterService?.OnBlePermissionResult(permissionDictionary);
        }
        else if (requestCode == CardReaderManager.BlePermissionRequestCode)
        {
            var permissionDictionary = new Dictionary<string, bool>();
            for (int i = 0; i < permissions.Length; i++)
            {
                permissionDictionary.Add(permissions[i], grantResults[i] == Permission.Granted);
            }
            _cardReaderService?.OnBlePermissionResult(permissionDictionary);
        }
        else
        {
            base.OnRequestPermissionsResult(requestCode, permissions, grantResults);
        }
    }

    /// <summary>
    /// Callback invoked when the printer connection state changes.
    /// Notifies the printer service of the new printer state.
    /// </summary>
    /// <param name="printerInterface">The printer interface instance.</param>
    /// <param name="status">The connection state value.</param>
    public void PrinterObserverCallback(PrinterInterface? printerInterface, int status)
    {
        var printerState = PrinterState.Disconnected;
        if (status == CommonEnum.ConnectStateSuccess)
        {
            printerState = PrinterState.Connected;
        }
        switch (printerInterface)
        {
            case UsbInterface:
                _usbPrinterService?.OnPrinterStatusChanged(printerState);
                break;
            case BluetoothInterface:
                _blePrinterService?.OnPrinterStatusChanged(printerState);
                break;
        }
    }

    /// <summary>
    /// Callback invoked when a message is read from the printer.
    /// Currently no-op; extend to handle incoming printer data if needed.
    /// </summary>
    /// <param name="printerInterface">The printer interface instance.</param>
    /// <param name="messageRawBytes">The message bytes read from the printer.</param>
    public void PrinterReadMsgCallback(PrinterInterface? printerInterface, byte[]? messageRawBytes)
    {

    }
}
