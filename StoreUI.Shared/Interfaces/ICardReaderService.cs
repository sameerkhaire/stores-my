using StoreInterface.Models.Tenant;
using StoresUI.Shared.Models.DeviceConfig;

namespace StoreUI.Pages.Interfaces;

/// <summary>
/// Provides event data when a card reader device's connection state changes.
/// </summary>
public class DeviceConnectionChangedEventArgs: EventArgs
{
    /// <summary>
    /// Gets or sets the name of the card reader device.
    /// </summary>
    public string Name { get; set; } = string.Empty;

    /// <summary>
    /// Gets or sets the current connection state of the device.
    /// </summary>
    public ConnectionState State { get; set; } = ConnectionState.Unknown;

    /// <summary>
    /// Gets or sets the connection method used by the device.
    /// </summary>
    public ConnectionMethod ConnectionMethod { get; set; } = ConnectionMethod.Unknown;
}

/// <summary>
/// Represents the current state of a firmware update operation on a card reader device.
/// </summary>
public enum FirmwareUpdateState
{
    /// <summary>
    /// The firmware update process has started.
    /// </summary>
    Started,

    /// <summary>
    /// The firmware update is currently in progress.
    /// </summary>
    InProgress,

    /// <summary>
    /// The firmware update has finished successfully.
    /// </summary>
    Finished,

    /// <summary>
    /// The firmware update operation failed.
    /// </summary>
    Failed
}

/// <summary>
/// Provides event data during a firmware update operation on a card reader device.
/// </summary>
public class FirmwareUpdateEventArgs: EventArgs
{
    /// <summary>
    /// Gets or sets the progress of the firmware update as a percentage value between 0.0 and 100.0.
    /// </summary>
    public double Progress { get; set; } = 0.0;

    /// <summary>
    /// Gets or sets the name of the device being updated.
    /// </summary>
    public string DeviceName { get; set; } = string.Empty;

    /// <summary>
    /// Gets or sets the current state of the firmware update operation.
    /// </summary>
    public FirmwareUpdateState State { get; set; } = FirmwareUpdateState.Started;
}

/// <summary>
/// Provides methods and events for managing card reader device discovery, connection, pairing, and firmware updates.
/// This service handles Bluetooth Low Energy (BLE) device interactions and device lifecycle management.
/// </summary>
public interface ICardReaderService: IDisposable
{
    /// <summary>
    /// Gets a value indicating whether service is currently scanning for new device or not.
    /// </summary>
    public bool IsScanning { get; }

    /// <summary>
    /// Gets a value indicating whether a card reader device is currently connected and available for communication.
    /// </summary>
    public bool IsCardReaderConnected { get; }

    /// <summary>
    /// Gets or sets the currently connected card reader device.
    /// Setting this property establishes a new connection; getting it returns the active device or null if disconnected.
    /// </summary>
    public Device? ConnectedCardReader { get; set; }

    /// <summary>
    /// Starts scanning for available Bluetooth Low Energy card reader devices.
    /// Discovered devices are reported via the OnDeviceDiscovered event.
    /// </summary>
    /// <param name="askPermission">If true, requests Bluetooth permissions from the user if not already granted.</param>
    void StartScan(bool askPermission = false);

    /// <summary>
    /// Gets a collection of card reader devices that have been discovered during the current scan.
    /// The collection is updated as new devices are found.
    /// </summary>
    IEnumerable<Device> DiscoveredCardReaders { get; }

    /// <summary>
    /// Initiates a connection attempt to the specified card reader device.
    /// Connection status changes are reported via the OnDeviceConnectionChanged event.
    /// </summary>
    /// <param name="device">The card reader device to connect to.</param>
    void Connect(Device device);

    /// <summary>
    /// Confirms and completes the pairing process for a card reader device that is awaiting pairing confirmation.
    /// This method should be called in response to the OnDevicePairing event.
    /// </summary>
    void ConfirmPairing();

    /// <summary>
    /// Cancels an active pairing process for a card reader device.
    /// This method should be called to reject a pairing request triggered by the OnDevicePairing event.
    /// </summary>
    void CancelPairing();

    /// <summary>
    /// Disconnects the currently connected card reader device.
    /// </summary>
    void Disconnect();

    /// <summary>
    /// Configures the card reader service with TriPOS merchant and device settings.
    /// This method applies tenant-specific TriPOS configuration to the connected card reader device,
    /// enabling merchant identification, device pairing, and transaction processing capabilities.
    /// </summary>
    /// <param name="response">The TriPOS configuration response containing merchant details, device settings, and pairing information from the tenant.</param>
    void SetTriPosConfig(TenantMerchantTriPosResponse response);

    /// <summary>
    /// Occurs when the user denies the Bluetooth permission request during device scanning or connection.
    /// </summary>
    event EventHandler? OnPermissionDenied;

    /// <summary>
    /// Occurs when the card reader service requires user confirmation to complete device pairing.
    /// The event argument contains information identifying the device requesting pairing.
    /// </summary>
    event EventHandler<string>? OnDevicePairing;

    /// <summary>
    /// Occurs when the system discovers Bluetooth Low Energy card reader devices during a scan.
    /// The event argument contains a list of newly discovered Device objects.
    /// </summary>
    event EventHandler<List<Device>>? OnDeviceDiscovered;

    /// <summary>
    /// Occurs when the scanning state changes, such as when scanning starts, stops, or encounters an error.
    /// The event argument provides scanning status and optional diagnostic messages.
    /// </summary>
    event EventHandler<BleScanStateEventArgs>? OnScanStateChanged;

    /// <summary>
    /// Occurs when a connected card reader device enters a firmware update operation.
    /// The event argument provides update progress, device information, and operation state.
    /// </summary>
    event EventHandler<FirmwareUpdateEventArgs>? OnFirmwareUpdate;

    /// <summary>
    /// Occurs when the connection state of a card reader device changes.
    /// The event argument includes the device name, new connection state, and connection method.
    /// </summary>
    event EventHandler<DeviceConnectionChangedEventArgs>? OnDeviceConnectionChanged;
}
