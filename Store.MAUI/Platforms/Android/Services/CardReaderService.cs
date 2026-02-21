using StoreApi;
using StoreInterface.Models.Tenant;
using StoresUI.Shared.Models.DeviceConfig;
using StoreUI.Pages.Interfaces;
using Device = StoresUI.Shared.Models.DeviceConfig.Device;

namespace Store.MAUI.Platforms.Android.Services;

/// <summary>
/// Provides card reader device discovery, connection management, and event notifications for Android platform.
/// This service manages Bluetooth and USB card reader devices, handles device pairing, firmware updates,
/// and communicates with the native Android card reader manager through platform bindings.
/// </summary>
public class CardReaderService : ICardReaderService
{
    private readonly List<Device> _cardReaderDevices = [];
    private readonly NewBindingAndroid.CardReaderManager _manager;

    /// <summary>
    /// Gets a value indicating whether service is currently scanning for new device or not.
    /// </summary>
    public bool IsScanning { get; private set; }

    /// <summary>
    /// Initializes a new instance of the <see cref="CardReaderService"/> class.
    /// Obtains the Android application context and initializes the native card reader manager.
    /// </summary>
    public CardReaderService()
    {
        var context = Platform.CurrentActivity ?? Platform.AppContext;
        _manager = new NewBindingAndroid.CardReaderManager(context);
    }

    /// <summary>
    /// Gets a value indicating whether a card reader device is currently connected.
    /// </summary>
    public bool IsCardReaderConnected => ConnectedCardReader != null;

    /// <summary>
    /// Gets or sets the currently connected card reader device, or null if no device is connected.
    /// </summary>
    public Device? ConnectedCardReader { get; set; }

    /// <summary>
    /// Gets an enumerable collection of all discovered card reader devices.
    /// </summary>
    public IEnumerable<Device> DiscoveredCardReaders => _cardReaderDevices;

    /// <summary>
    /// Occurs when the user denies required Bluetooth permissions.
    /// </summary>
    public event EventHandler? OnPermissionDenied;

    /// <summary>
    /// Occurs when a pairing request is initiated for a card reader device.
    /// Provides the device name as event data.
    /// </summary>
    public event EventHandler<string>? OnDevicePairing;

    /// <summary>
    /// Occurs when card reader devices are discovered during a scan.
    /// Provides the list of discovered devices as event data.
    /// </summary>
    public event EventHandler<List<Device>>? OnDeviceDiscovered;

    /// <summary>
    /// Occurs when the Bluetooth scan state changes (started or stopped).
    /// Provides scan state information as event data.
    /// </summary>
    public event EventHandler<BleScanStateEventArgs>? OnScanStateChanged;

    /// <summary>
    /// Occurs when a firmware update operation starts, progresses, or completes.
    /// Provides firmware update state and progress information as event data.
    /// </summary>
    public event EventHandler<FirmwareUpdateEventArgs>? OnFirmwareUpdate;

    /// <summary>
    /// Occurs when a device's connection state changes (connected, disconnected, or failed).
    /// Provides connection state information as event data.
    /// </summary>
    public event EventHandler<DeviceConnectionChangedEventArgs>? OnDeviceConnectionChanged;

    /// <summary>
    /// Updates the <see cref="ConnectedCardReader"/> property to the first device in the list
    /// with a Connected state, or null if no connected device exists.
    /// </summary>
    private void UpdateConnectedCardReader()
    {
        ConnectedCardReader = _cardReaderDevices.FirstOrDefault(d => d.State == ConnectionState.Connected);
    }

    /// <summary>
    /// Called by platform bindings when card reader devices are discovered.
    /// Updates the internal device list and raises the <see cref="OnDeviceDiscovered"/> event.
    /// </summary>
    /// <param name="devices">The list of discovered card reader devices.</param>
    internal void OnCardReaderDiscovered(List<Device> devices)
    {
        _cardReaderDevices.Clear();
        _cardReaderDevices.AddRange(devices);
        OnDeviceDiscovered?.Invoke(this, devices);
    }

    /// <summary>
    /// Called by platform bindings when a pairing request is initiated.
    /// Raises the <see cref="OnDevicePairing"/> event with the device name.
    /// </summary>
    /// <param name="deviceName">The name of the device requesting pairing.</param>
    /// <param name="connectionMethod">The connection method used by the device.</param>
    internal void DevicePairing(string? deviceName, ConnectionMethod connectionMethod) => OnDevicePairing?.Invoke(this, deviceName ?? string.Empty);

    /// <summary>
    /// Called by platform bindings when a device fails to connect.
    /// Updates the device state and raises the <see cref="OnDeviceConnectionChanged"/> event.
    /// </summary>
    /// <param name="deviceName">The name of the device that failed to connect.</param>
    /// <param name="connectionMethod">The connection method used by the device.</param>
    internal void OnDeviceFailToConnect(string? deviceName, ConnectionMethod connectionMethod)
    {
        if (string.IsNullOrEmpty(deviceName)) return;
        OnDeviceConnectionChanged?.Invoke(this, new()
        {
            Name = deviceName,
            ConnectionMethod = connectionMethod,
            State = ConnectionState.FailedToConnect,
        });
    }

    /// <summary>
    /// Called by platform bindings when a device successfully connects.
    /// Updates the device state, refreshes the connected card reader reference, and raises the <see cref="OnDeviceConnectionChanged"/> event.
    /// </summary>
    /// <param name="deviceName">The name of the connected device.</param>
    /// <param name="connectionMethod">The connection method used by the device.</param>
    internal void OnDeviceConnected(string? deviceName, ConnectionMethod connectionMethod)
    {
        var connectedDevice = _cardReaderDevices.FirstOrDefault(d => d.Name == deviceName && d.ConnectionMethod == connectionMethod);
        if (connectedDevice != null)
        {
            connectedDevice.State = ConnectionState.Connected;
        }
        UpdateConnectedCardReader();
        OnDeviceConnectionChanged?.Invoke(this, new()
        {
            Name = deviceName ?? string.Empty,
            State = ConnectionState.Connected,
            ConnectionMethod = connectionMethod,
        });
    }

    /// <summary>
    /// Called by platform bindings when a device disconnects.
    /// Updates the device state, refreshes the connected card reader reference, and raises the <see cref="OnDeviceConnectionChanged"/> event.
    /// </summary>
    /// <param name="deviceName">The name of the disconnected device.</param>
    /// <param name="connectionMethod">The connection method used by the device.</param>
    internal void OnDeviceDisconnected(string? deviceName, ConnectionMethod connectionMethod)
    {
        var disconnectedDevice = _cardReaderDevices.FirstOrDefault(d => d.Name == deviceName);
        if (disconnectedDevice != null)
        {
            disconnectedDevice.State = ConnectionState.Disconnected;
        }
        UpdateConnectedCardReader();
        OnDeviceConnectionChanged?.Invoke(this, new()
        {
            Name = deviceName ?? string.Empty,
            ConnectionMethod = connectionMethod,
            State = ConnectionState.Disconnected,
        });
    }

    /// <summary>
    /// Called by platform bindings when a Bluetooth scan operation times out.
    /// Raises the <see cref="OnScanStateChanged"/> event with timeout information.
    /// </summary>
    internal void OnScanTimeout() => OnScanStateChanged?.Invoke(this, new BleScanStateEventArgs(false, "Scan timed out"));

    /// <summary>
    /// Handles the result of permission requests forwarded from the Android activity.
    /// If all required permissions are granted, initiates a device scan; otherwise raises <see cref="OnPermissionDenied"/>.
    /// </summary>
    /// <param name="permissionDictionary">A dictionary mapping permission names to granted (true) or denied (false) results.</param>
    internal void OnBlePermissionResult(Dictionary<string, bool> permissionDictionary)
    {
        if (ConnectedCardReader != null) return;
        var isAllPermissionGranted = permissionDictionary.ContainsValue(false) == false;
        if (isAllPermissionGranted)
        {
            _manager?.ScanCardReaderDevices();
        }
        else
        {
            OnPermissionDenied?.Invoke(this, EventArgs.Empty);
        }
    }

    /// <summary>
    /// Called by platform bindings to indicate a change in Bluetooth scan state.
    /// Raises the <see cref="OnScanStateChanged"/> event.
    /// </summary>
    /// <param name="isScanning">True when scanning has started; false when scanning has stopped.</param>
    internal void OnCardReaderScanStateChanged(bool isScanning)
    {
        IsScanning = isScanning;
        OnScanStateChanged?.Invoke(this, new BleScanStateEventArgs(IsScanning));
    }

    /// <summary>
    /// Called by platform bindings when a firmware update operation starts.
    /// Raises the <see cref="OnFirmwareUpdate"/> event with started state.
    /// </summary>
    /// <param name="deviceName">The name of the device being updated.</param>
    /// <param name="connectionMethod">The connection method used by the device.</param>
    internal void OnFirmwareUpdatedStarted(string? deviceName, ConnectionMethod connectionMethod)
    {
        if (string.IsNullOrEmpty(deviceName)) return;
        OnFirmwareUpdate?.Invoke(this, new() { DeviceName = deviceName, State = FirmwareUpdateState.Started });
    }

    /// <summary>
    /// Called by platform bindings during a firmware update operation to report progress.
    /// Raises the <see cref="OnFirmwareUpdate"/> event with progress information.
    /// </summary>
    /// <param name="deviceName">The name of the device being updated.</param>
    /// <param name="progress">The update progress as a value between 0 and 1.</param>
    /// <param name="connectionMethod">The connection method used by the device.</param>
    internal void OnFirmwareUpdateProgress(string? deviceName, double progress, ConnectionMethod connectionMethod)
    {
        if (string.IsNullOrEmpty(deviceName)) return;
        OnFirmwareUpdate?.Invoke(this, new() { DeviceName = deviceName, State = FirmwareUpdateState.InProgress, Progress = progress });
    }

    /// <summary>
    /// Called by platform bindings when a firmware update operation completes.
    /// Raises the <see cref="OnFirmwareUpdate"/> event with finished state.
    /// </summary>
    /// <param name="deviceName">The name of the device that was updated.</param>
    /// <param name="connectionMethod">The connection method used by the device.</param>
    internal void OnFirmwareUpdateFinished(string? deviceName, ConnectionMethod connectionMethod)
    {
        if (string.IsNullOrEmpty(deviceName)) return;
        OnFirmwareUpdate?.Invoke(this, new() { DeviceName = deviceName, State = FirmwareUpdateState.Finished });
    }

    /// <summary>
    /// Initiates connection to the specified card reader device.
    /// Sets the device state to Connecting and delegates to the native manager based on connection method.
    /// </summary>
    /// <param name="device">The card reader device to connect to.</param>
    public void Connect(Device device)
    {
        ConnectedCardReader = device;
        ConnectedCardReader.State = ConnectionState.Connecting;
        if (device.ConnectionMethod == ConnectionMethod.Usb)
        {
            _manager.ConnectUsbCardReader(device.Name);
        }
        else
        {
            _manager?.ConnectBluetoothCardReader(device.Name);
        }
    }

    /// <summary>
    /// Cancels an ongoing device pairing operation.
    /// </summary>
    public void CancelPairing() => _manager?.CancelPairing();

    /// <summary>
    /// Confirms and completes the device pairing process.
    /// </summary>
    public void ConfirmPairing() => _manager?.ConfirmPairing();

    /// <summary>
    /// Disconnects the currently connected card reader device.
    /// Sets the device state to Disconnecting and delegates to the native manager.
    /// </summary>
    public void Disconnect()
    {
        var connectedDevice = ConnectedCardReader;
        if (connectedDevice != null)
        {
            connectedDevice.State = ConnectionState.Disconnecting;
        }
        _manager?.Disconnect();
    }

    /// <summary>
    /// Releases resources used by the card reader service.
    /// </summary>
    public void Dispose() { }

    /// <summary>
    /// Initiates a scan for available card reader devices.
    /// If permissions are not granted and <paramref name="askPermission"/> is true, requests required permissions.
    /// </summary>
    /// <param name="askPermission">If true, requests permissions when not already granted; if false, skips permission request.</param>
    public void StartScan(bool askPermission = false)
    {
        if (_manager.CheckPermissions())
        {
            _manager?.ScanCardReaderDevices();
        }
        else if (askPermission)
        {
            _manager.AskRequiredPermissions();
        }
    }

    /// <summary>
    /// Configures the card reader service with TriPOS merchant and device settings.
    /// This method applies tenant-specific TriPOS configuration to the connected card reader device,
    /// enabling merchant identification, device pairing, and transaction processing capabilities.
    /// </summary>
    /// <param name="response">The TriPOS configuration response containing merchant details, device settings, and pairing information from the tenant.</param>
    public void SetTriPosConfig(TenantMerchantTriPosResponse response) => _manager.SetConfiguration(
        response.AccountToken,
        "1.0.0.0", // This need to fetched by Platform service
        response.AccountId,
        string.Empty, // This is set before device connection
        TerminalData.DataApi.StoreUser.TerminalId,
        response.AcceptorId,
        response.ApplicationId,
        "i3Store" // This need to fetched by Platform service
    );
}
