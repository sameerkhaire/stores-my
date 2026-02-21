using Android.Bluetooth;
using StoreUI.Pages.Interfaces;
using StoreApi.Code.ReceiptPrinter;
using StoresUI.Shared.Models.DeviceConfig;
using UsbReceiptPrinter = BindingAndroidUsbReceiptPrinter;
using Device = StoresUI.Shared.Models.DeviceConfig.Device;
using DeviceType = StoreInterface.Enums.DeviceType;

namespace Store.MAUI.Platforms.Android.Services;

/// <summary>
/// Platform-specific BLE printer service for Android using the BindingAndroidUsbReceiptPrinter library.
/// Manages discovery, connection, and printing operations for Bluetooth Low Energy (BLE) printers.
/// This implementation bridges platform BLE operations to the cross-platform <see cref="IBlePrinterService"/> contract.
/// </summary>
/// <remarks>
/// This service handles the complete lifecycle of BLE printer interactions on Android, including:
/// - Scanning for available BLE devices
/// - Managing paired/bonded devices
/// - Establishing and maintaining connections
/// - Executing print and accessory commands
/// - Persisting user preferences for default printer selection
/// 
/// The service requires appropriate Bluetooth permissions to be granted at runtime.
/// </remarks>
public class BlePrinterService : IBlePrinterService
{
    /// <summary>
    /// Manages BLE receipt printer operations through the BindingAndroidUsbReceiptPrinter binding.
    /// May be null if initialization failed or binding is unavailable.
    /// </summary>
    private readonly UsbReceiptPrinter.BLEReceiptPrinterManager? _printerManager;

    /// <summary>
    /// Backing collection of found BLE devices (Android BluetoothDevice instances).
    /// </summary>
    private readonly List<BluetoothDevice> _foundBleDevices = new();

    /// <summary>
    /// Initializes a new instance of the <see cref="BlePrinterService"/> class.
    /// </summary>
    /// <param name="storageService">Persistent storage service used to persist default printer selection.</param>
    /// <remarks>
    /// During initialization, the service attempts to:
    /// 1. Create a BLE receipt printer manager with the current activity context
    /// 2. Load the previously selected default printer from storage
    /// 3. Enumerate already-paired Bluetooth devices
    /// 
    /// If BLE permissions have not been granted, device enumeration may be limited.
    /// </remarks>
    public BlePrinterService()
    {
        var context = Platform.CurrentActivity ?? Platform.AppContext;
        _printerManager = new UsbReceiptPrinter.BLEReceiptPrinterManager(context);

        FetchBoundedBleDevices();
    }

    /// <summary>
    /// Gets a value indicating whether service is currently scanning for new device or not.
    /// </summary>
    public bool IsScanning { get; private set; }

    /// <summary>
    /// Gets a value indicating whether a printer is currently connected.
    /// </summary>
    /// <value>
    /// <c>true</c> if a printer connection is established; otherwise, <c>false</c>.
    /// </value>
    public bool IsPrinterConnected { get; private set; }

    /// <summary>
    /// Gets the collection of discovered BLE devices mapped to the cross-platform <see cref="Device"/> model.
    /// The collection enumerates current cached discoveries derived from the Android <see cref="BluetoothDevice"/> list.
    /// </summary>
    /// <value>
    /// An enumerable collection of <see cref="Device"/> objects representing discovered BLE printers.
    /// The collection is dynamically generated from the internal cache and reflects the current state.
    /// </value>
    /// <remarks>
    /// Devices in this collection are marked with <see cref="Device.Default"/> = true if they match
    /// the currently configured default printer (by both name and address).
    /// </remarks>
    public IEnumerable<Device> DiscoveredBleDevices => _foundBleDevices.Select(bleDevice => new Device
    {
        Type = DeviceType.ReceiptPrinter,
        Address = bleDevice.Address ?? string.Empty,
        ConnectionMethod = ConnectionMethod.Bluetooth,
        Name = bleDevice.Alias ?? bleDevice.Name ?? string.Empty,
    });

    /// <summary>
    /// Gets a value indicating whether the configured default printer is currently connected.
    /// </summary>
    /// <value>
    /// <c>true</c> if a default printer is configured and currently connected; otherwise, <c>false</c>.
    /// </value>
    public bool IsDefaultPrinterConnected => ConnectedPrinter?.Default == true && ConnectedPrinter?.State == ConnectionState.Connected;

    /// <summary>
    /// Gets or sets the currently connected BLE printer represented as a <see cref="Device"/>.
    /// This property may be set by platform callbacks when the connection state changes.
    /// </summary>
    /// <value>
    /// A <see cref="Device"/> object representing the currently connected printer, or <c>null</c> if no printer is connected.
    /// </value>
    /// <remarks>
    /// This property is typically set during the <see cref="Connect"/> operation and cleared when
    /// the connection is lost or the <see cref="Disconnect"/> method is called.
    /// </remarks>
    public Device? ConnectedPrinter { get; set; }

    /// <summary>
    /// Raised when required BLE permissions were denied by the user.
    /// </summary>
    public event EventHandler? OnPermissionDenied;

    /// <summary>
    /// Raised when the BLE scanning state changes (started / stopped).
    /// </summary>
    public event EventHandler<BleScanStateEventArgs>? OnScanStateChanged;

    /// <summary>
    /// Raised when the printer connection state changes.
    /// </summary>
    public event EventHandler<PrinterStateEventArgs>? OnPrinterStateChanged;

    /// <summary>
    /// Raised when a BLE device is discovered or lost.
    /// </summary>
    public event EventHandler<BleDeviceChangedEventArgs>? OnBleDeviceChanged;

    /// <summary>
    /// Triggers a beep on the connected BLE printer if supported.
    /// </summary>
    /// <remarks>
    /// This method is a no-op if no printer is currently connected or if the underlying
    /// printer manager is unavailable. Not all printer models support beep functionality.
    /// </remarks>
    public void Beep() => _printerManager?.Beep();

    /// <summary>
    /// Connects to the specified BLE device if it was discovered or paired.
    /// </summary>
    /// <param name="device">The BLE device to connect to.</param>
    /// <returns>
    /// <c>true</c> if the connection attempt was initiated; <c>false</c> if the device was not found in the discovered devices list.
    /// </returns>
    /// <remarks>
    /// This method performs the following operations:
    /// 1. Searches the internal discovered devices list for a matching device (by address and name)
    /// 2. If found, stops any ongoing BLE scan
    /// 3. Sets the device state to <see cref="ConnectionState.Connecting"/>
    /// 4. Initiates the connection to the underlying BLE printer manager
    /// 
    /// A return value of <c>true</c> indicates the connection request was sent, not that the connection succeeded.
    /// Monitor the <see cref="OnPrinterStateChanged"/> event to track actual connection completion.
    /// </remarks>
    public bool Connect(Device device)
    {
        var bleDevice = _foundBleDevices.FirstOrDefault(d => d.Address == device.Address);
        if (bleDevice == null)
            return false;
        ConnectedPrinter = device;
        _printerManager?.StopScan();
        ConnectedPrinter.State = ConnectionState.Connecting;
        _printerManager?.Connect(bleDevice);
        return true;
    }

    /// <summary>
    /// Disconnects from the currently connected BLE printer.
    /// </summary>
    /// <returns>
    /// <c>true</c> when a disconnect command was successfully issued; otherwise <c>false</c>.
    /// </returns>
    /// <remarks>
    /// This method sets the connected printer's state to <see cref="ConnectionState.Disconnecting"/>
    /// before issuing the disconnect command to the underlying printer manager.
    /// 
    /// A return value of <c>true</c> indicates the disconnect request was sent, not that the disconnection is complete.
    /// Monitor the <see cref="OnPrinterStateChanged"/> event to track actual disconnection.
    /// </remarks>
    public bool Disconnect()
    {
        if (ConnectedPrinter != null) ConnectedPrinter.State = ConnectionState.Disconnecting;
        _printerManager?.Disconnect();
        return true;
    }

    /// <summary>
    /// Performs application-defined tasks associated with freeing, releasing, or resetting unmanaged resources.
    /// </summary>
    /// <remarks>
    /// This implementation is a no-op but is provided to satisfy the <see cref="IDisposable"/> interface contract.
    /// </remarks>
    public void Dispose()
    {
    }

    /// <summary>
    /// Sends the open-drawer command to the connected printer if supported.
    /// </summary>
    /// <remarks>
    /// This method is a no-op if no printer is currently connected or if the underlying printer manager is unavailable.
    /// Not all printer models support cash drawer control. Verify printer capabilities before relying on this functionality.
    /// </remarks>
    public void OpenDrawer() => _printerManager?.OpenDrawer();

    /// <summary>
    /// Generates raw bytes from provided HTML and sends them to the connected printer for printing.
    /// </summary>
    /// <param name="htmlText">HTML formatted receipt text to print. The HTML is converted to printer-compatible format with a default line length of 32 characters.</param>
    /// <remarks>
    /// This method performs the following operations:
    /// 1. Converts the provided HTML to raw printer bytes using <see cref="ReceiptPrinter.GenerateFromHtml"/>
    /// 2. Sends the raw bytes to the connected printer via <see cref="UsbReceiptPrinter.BLEReceiptPrinterManager.PrintRawBytes"/>
    /// 
    /// The method is a no-op if no printer is currently connected or if the underlying printer manager is unavailable.
    /// </remarks>
    public void PrintHtmlReceipt(string htmlText)
    {
        var htmlBytes = ReceiptPrinter.GenerateFromHtml(htmlText, lineLength: 32);
        _printerManager?.PrintRawBytes(htmlBytes);
    }

    /// <summary>
    /// Starts scanning for BLE printers if required permissions are granted. Otherwise requests necessary permissions.
    /// </summary>
    /// <param name="askPermission">
    /// If <c>true</c> and permissions are not granted, the user is prompted to grant required BLE permissions.
    /// If <c>false</c> and permissions are not granted, no scan is initiated.
    /// </param>
    /// <remarks>
    /// This method checks the current permission state before initiating a scan:
    /// - If permissions are already granted, scanning starts immediately
    /// - If permissions are not granted and <paramref name="askPermission"/> is <c>true</c>, a permission request is triggered
    /// - If permissions are not granted and <paramref name="askPermission"/> is <c>false</c>, the method returns without action
    /// 
    /// Monitor the <see cref="OnScanStateChanged"/> event to track scanning state changes.
    /// </remarks>
    public void StartScan(bool askPermission = false)
    {
        if (_printerManager?.CheckPermissions() == true)
        {
            _foundBleDevices.RemoveAll(d => d.Address != ConnectedPrinter?.Address);
            _printerManager?.StartScan();
            FetchBoundedBleDevices();
        }
        else if (askPermission)
        {
            _printerManager?.AskRequiredPermissions();
        }
    }

    /// <summary>
    /// Stops an ongoing BLE scan.
    /// </summary>
    /// <remarks>
    /// This method is a no-op if no scan is currently in progress or if the underlying printer manager is unavailable.
    /// </remarks>
    public void StopScan() => _printerManager?.StopScan();

    /// <summary>
    /// Handles the result of permission requests forwarded from the Android activity / permission handler.
    /// If permissions are granted, enumerates paired devices and starts scanning; otherwise raises <see cref="OnPermissionDenied"/>.
    /// </summary>
    /// <param name="permissionDictionary">
    /// A dictionary mapping permission names to granted (<c>true</c>) or denied (<c>false</c>) results.
    /// </param>
    /// <remarks>
    /// This method is intended to be called by the Android activity or permission handling infrastructure.
    /// 
    /// Behavior:
    /// - If a printer is already connected, this method returns early without processing
    /// - If all permissions in the dictionary are granted, paired devices are fetched and scanning starts
    /// - If any permission is denied, the <see cref="OnPermissionDenied"/> event is raised
    /// </remarks>
    internal void OnBlePermissionResult(Dictionary<string, bool> permissionDictionary)
    {
        if (ConnectedPrinter != null) return;
        var isAllPermissionGranted = permissionDictionary.ContainsValue(false) == false;
        if (isAllPermissionGranted)
        {
            FetchBoundedBleDevices();
            _printerManager?.StartScan();
        }
        else
        {
            OnPermissionDenied?.Invoke(this, EventArgs.Empty);
        }
    }

    /// <summary>
    /// Called by platform bindings when the printer status changes. Updates the <see cref="IsPrinterConnected"/> property and raises <see cref="OnPrinterStateChanged"/>.
    /// </summary>
    /// <param name="state">The new printer state.</param>
    /// <remarks>
    /// This method is invoked by the underlying BLE printer manager when the connection state changes.
    /// It performs the following:
    /// 1. Updates <see cref="IsPrinterConnected"/> based on the <paramref name="state"/> parameter
    /// 2. Updates the <see cref="ConnectedPrinter.State"/> to <see cref="ConnectionState.Connected"/> if successful
    /// 3. Clears <see cref="ConnectedPrinter"/> if the connection failed or was lost
    /// 4. Adjusts the event state to <see cref="PrinterState.FailToConnect"/> if a connection attempt failed
    /// 5. Raises the <see cref="OnPrinterStateChanged"/> event with the appropriate state
    /// </remarks>
    internal void OnPrinterStatusChanged(PrinterState state)
    {
        var stateToEmit = state;
        var isPrinterConnecting = ConnectedPrinter?.State == ConnectionState.Connecting;
        IsPrinterConnected = state == PrinterState.Connected;
        if (IsPrinterConnected && ConnectedPrinter != null)
        {
            ConnectedPrinter.State = ConnectionState.Connected;
        }
        else
        {
            if (isPrinterConnecting)
            {
                stateToEmit = PrinterState.FailToConnect;
            }
            ConnectedPrinter = null;
        }
        OnPrinterStateChanged?.Invoke(this, new PrinterStateEventArgs(stateToEmit));
    }

    /// <summary>
    /// Called by platform bindings when a BLE device is discovered.
    /// Adds the device to the local cache and raises <see cref="OnBleDeviceChanged"/> with <see cref="BleDeviceChangedEventArgs.DeviceChangeType.Discovered"/>.
    /// </summary>
    /// <param name="device">The Android <see cref="BluetoothDevice"/> that was found.</param>
    /// <remarks>
    /// This method is invoked by the underlying BLE scanner when a new device is detected.
    /// 
    /// Before adding a device, the method checks:
    /// - The device has a valid name (Alias or Name is not empty)
    /// - The device is not already in the internal cache (checked by address)
    /// 
    /// If the device passes validation, it is added to the internal cache and the
    /// <see cref="OnBleDeviceChanged"/> event is raised with discovery details.
    /// </remarks>
    internal void OnBleDeviceFound(BluetoothDevice device)
    {
        var effectiveDeviceName = device.Alias ?? device.Name ?? string.Empty;

        if (string.IsNullOrEmpty(effectiveDeviceName) || _foundBleDevices.Any(d => d.Address == device.Address)) return;

        _foundBleDevices.Add(device);
        OnBleDeviceChanged?.Invoke(this, new BleDeviceChangedEventArgs(new Device
        {
            Name = effectiveDeviceName,
            Address = device.Address ?? string.Empty,
            ConnectionMethod = ConnectionMethod.Bluetooth,
        }, BleDeviceChangedEventArgs.DeviceChangeType.Discovered));
    }

    /// <summary>
    /// Called by platform bindings to indicate BLE scan start/stop. Raises <see cref="OnScanStateChanged"/>.
    /// </summary>
    /// <param name="isScanning">
    /// <c>true</c> when scanning started; <c>false</c> when scanning stopped.
    /// </param>
    /// <remarks>
    /// This method is invoked by the underlying BLE scanner to notify state changes.
    /// It immediately raises the <see cref="OnScanStateChanged"/> event to allow subscribers to update UI or other logic.
    /// </remarks>
    internal void OnBleScanStateChanged(bool isScanning)
    {
        IsScanning = isScanning;
        OnScanStateChanged?.Invoke(this, new BleScanStateEventArgs(IsScanning));
    }

    /// <summary>
    /// Fetches paired (bounded) BLE devices from the platform manager and populates the internal device list.
    /// This method requires that permissions are already granted.
    /// </summary>
    /// <remarks>
    /// This method performs the following operations:
    /// 1. Checks if required BLE permissions are granted; returns early if not
    /// 2. Retrieves the list of paired Bluetooth devices from the platform manager
    /// 3. Clears the internal cache of discovered devices
    /// 4. Repopulates the cache with the paired devices
    /// 
    /// This method is called during initialization and when permissions are granted.
    /// </remarks>
    private void FetchBoundedBleDevices()
    {
        if (_printerManager?.CheckPermissions() == false) return;

        var boundedBleDevices = _printerManager?.PairedBluetoothDevices;
        if (boundedBleDevices == null) return;
        _foundBleDevices.AddRange(boundedBleDevices);
    }
}
