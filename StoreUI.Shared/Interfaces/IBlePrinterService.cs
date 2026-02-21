using StoresUI.Shared.Models.DeviceConfig;

namespace StoreUI.Pages.Interfaces;

/// <summary>
/// Provides data for BLE device change events.
/// </summary>
/// <remarks>
/// This class is used by the <see cref="IBlePrinterService.OnBleDeviceChanged"/> event to notify subscribers
/// when a Bluetooth Low Energy device is discovered or lost during a scan operation.
/// 
/// The <see cref="ChangeType"/> property indicates whether the event represents a device discovery or loss,
/// allowing subscribers to update their UI or internal state accordingly.
/// </remarks>
public class BleDeviceChangedEventArgs : EventArgs
{
    /// <summary>
    /// Specifies the type of device change event.
    /// </summary>
    public enum DeviceChangeType
    {
        /// <summary>
        /// The device was discovered.
        /// </summary>
        Discovered,

        /// <summary>
        /// The device was lost.
        /// </summary>
        Lost
    }

    /// <summary>
    /// Initializes a new instance of the <see cref="BleDeviceChangedEventArgs"/> class.
    /// </summary>
    /// <param name="device">The BLE device involved in the event.</param>
    /// <param name="changeType">The type of change that occurred.</param>
    public BleDeviceChangedEventArgs(Device device, DeviceChangeType changeType)
    {
        Device = device;
        ChangeType = changeType;
    }

    /// <summary>
    /// Gets the BLE device involved in the event.
    /// </summary>
    public Device Device { get; }

    /// <summary>
    /// Gets the type of device change event.
    /// </summary>
    public DeviceChangeType ChangeType { get; }
}

/// <summary>
/// Provides data for BLE scan state change events.
/// </summary>
/// <remarks>
/// This class is used by the <see cref="IBlePrinterService.OnScanStateChanged"/> event to notify subscribers
/// when the scanning state changes (started, stopped, or encountered an error).
/// 
/// The <see cref="IsScanning"/> property indicates whether a scan is currently in progress,
/// while the optional <see cref="Message"/> property provides additional context such as error descriptions
/// or status information.
/// </remarks>
public class BleScanStateEventArgs : EventArgs
{
    /// <summary>
    /// Gets a value indicating whether a BLE scan is currently in progress.
    /// </summary>
    public bool IsScanning { get; }

    /// <summary>
    /// Gets an optional message describing the scan state.
    /// </summary>
    public string? Message { get; }

    /// <summary>
    /// Initializes a new instance of the <see cref="BleScanStateEventArgs"/> class.
    /// </summary>
    /// <param name="isScanning">Indicates whether scanning is in progress.</param>
    /// <param name="message">An optional message describing the scan state.</param>
    public BleScanStateEventArgs(bool isScanning, string? message = null)
    {
        IsScanning = isScanning;
        Message = message;
    }
}

/// <summary>
/// Defines the contract for Bluetooth Low Energy (BLE) printer services, including scanning, connection management, and printing.
/// </summary>
/// <remarks>
/// The <see cref="IBlePrinterService"/> interface provides a complete abstraction for interacting with BLE-connected
/// receipt printers. It encapsulates device discovery, connection management, peripheral control (beeping, drawer opening),
/// and receipt printing functionality.
/// 
/// Typical usage flow:
/// 1. Call <see cref="StartScan"/> to begin discovering available BLE printers
/// 2. Listen to <see cref="OnBleDeviceChanged"/> events to populate a list of discovered devices
/// 3. Call <see cref="Connect(Device)"/> to establish a connection to a specific device
/// 4. Monitor <see cref="OnPrinterStateChanged"/> to track connection state changes
/// 5. Use <see cref="PrintHtmlReceipt(string)"/>, <see cref="Beep"/>, and <see cref="OpenDrawer"/> for printer operations
/// 6. Call <see cref="Disconnect"/> when finished
/// 
/// Default printer functionality allows applications to remember and automatically reconnect to a preferred printer
/// using <see cref="SetDefaultPrinter(Device)"/>, <see cref="DefaultPrinter"/>, and <see cref="ClearDefaultPrinter"/>.
/// 
/// This interface implements <see cref="IDisposable"/> to ensure proper cleanup of BLE resources and event subscriptions.
/// </remarks>
public interface IBlePrinterService : IDisposable
{
    /// <summary>
    /// Gets a value indicating whether service is currently scanning for new device or not.
    /// </summary>
    public bool IsScanning { get; }

    /// <summary>
    /// Gets a value indicating whether a BLE printer is currently connected.
    /// </summary>
    public bool IsPrinterConnected { get; }

    /// <summary>
    /// Starts scanning for available BLE printers.
    /// </summary>
    /// <param name="askPermission">
    /// If <see langword="true"/>, the service will request necessary BLE permissions from the user.
    /// If <see langword="false"/>, scanning begins immediately assuming permissions are already granted.
    /// </param>
    /// <remarks>
    /// This method is asynchronous in nature; the actual scan operation begins after the method returns.
    /// Subscribe to <see cref="OnScanStateChanged"/> to be notified when the scan starts,
    /// and to <see cref="OnBleDeviceChanged"/> to receive device discovery notifications.
    /// </remarks>
    void StartScan(bool askPermission = false);

    /// <summary>
    /// Stops scanning for BLE printers.
    /// </summary>
    /// <remarks>
    /// This method halts the active BLE scan operation. The <see cref="OnScanStateChanged"/> event
    /// will be raised with <see cref="BleScanStateEventArgs.IsScanning"/> set to <see langword="false"/>.
    /// </remarks>
    void StopScan();

    /// <summary>
    /// Gets a collection of discovered BLE printer devices.
    /// </summary>
    /// <remarks>
    /// This collection contains all devices discovered during the current or previous scan operations.
    /// The collection may be empty if no scan has been performed or if no devices were found.
    /// </remarks>
    IEnumerable<Device> DiscoveredBleDevices { get; }

    /// <summary>
    /// Connects to the specified BLE printer device.
    /// </summary>
    /// <param name="device">The BLE device to connect to.</param>
    /// <returns>
    /// <see langword="true"/> if the connection was successful; otherwise, <see langword="false"/>.
    /// </returns>
    /// <remarks>
    /// This method initiates a connection attempt to the specified device. The connection process is asynchronous;
    /// subscribe to <see cref="OnPrinterStateChanged"/> to monitor the connection progress.
    /// </remarks>
    bool Connect(Device device);

    /// <summary>
    /// Disconnects the currently connected BLE printer.
    /// </summary>
    /// <returns>
    /// <see langword="true"/> if the printer was disconnected successfully; otherwise, <see langword="false"/>.
    /// </returns>
    /// <remarks>
    /// This method closes the connection to the active printer. The <see cref="OnPrinterStateChanged"/> event
    /// will be raised to notify subscribers of the disconnection.
    /// </remarks>
    bool Disconnect();

    /// <summary>
    /// Prints a receipt using the provided HTML-formatted text.
    /// </summary>
    /// <param name="htmlText">The HTML text representing the receipt to be printed.</param>
    /// <remarks>
    /// The service converts the provided HTML text into the appropriate thermal printer commands
    /// and sends them to the connected BLE printer. A printer must be connected before calling this method.
    /// </remarks>
    void PrintHtmlReceipt(string htmlText);

    /// <summary>
    /// Triggers a beep sound on the connected BLE printer, if supported.
    /// </summary>
    /// <remarks>
    /// This method sends a beep command to the printer. Not all BLE printers support this feature;
    /// if unsupported, the command is silently ignored by the printer.
    /// </remarks>
    void Beep();

    /// <summary>
    /// Opens the cash drawer attached to the BLE printer, if supported.
    /// </summary>
    /// <remarks>
    /// This method sends a drawer open signal to the printer. Not all printers have an attached cash drawer;
    /// if unsupported, the command is silently ignored by the printer.
    /// </remarks>
    void OpenDrawer();

    /// <summary>
    /// Gets a value indicating whether the default printer is currently connected.
    /// </summary>
    /// <remarks>
    /// This property returns <see langword="true"/> only if a default printer is set and the printer is in a connected state.
    /// </remarks>
    public bool IsDefaultPrinterConnected { get; }

    /// <summary>
    /// Gets or sets the currently connected BLE printer device.
    /// </summary>
    /// <remarks>
    /// This property reflects the active printer connection. When set, this typically triggers a connection attempt.
    /// The property may be <see langword="null"/> if no printer is currently connected.
    /// </remarks>
    public Device? ConnectedPrinter { get; set; }

    /// <summary>
    /// Occurs when the user denies permission for BLE communication.
    /// </summary>
    /// <remarks>
    /// This event is raised when <see cref="StartScan(bool)"/> is called with <see cref="askPermission"/> set to <see langword="true"/>
    /// and the user declines the permission request. When this event fires, BLE operations cannot proceed until permission is granted.
    /// </remarks>
    event EventHandler? OnPermissionDenied;

    /// <summary>
    /// Occurs when the printer connection state changes.
    /// </summary>
    /// <remarks>
    /// This event is raised whenever the connection status of the active printer changes (connecting, connected, disconnecting, disconnected).
    /// Subscribe to this event to update UI elements or perform actions based on printer availability.
    /// </remarks>
    event EventHandler<PrinterStateEventArgs>? OnPrinterStateChanged;

    /// <summary>
    /// Occurs when a BLE device is discovered or lost during scanning.
    /// </summary>
    /// <remarks>
    /// This event is raised for each device discovery or loss event during an active scan.
    /// Use the <see cref="BleDeviceChangedEventArgs.ChangeType"/> property to determine whether the device was discovered or lost.
    /// </remarks>
    event EventHandler<BleDeviceChangedEventArgs>? OnBleDeviceChanged;

    /// <summary>
    /// Occurs when the scanning state changes (started, stopped, or error encountered).
    /// </summary>
    /// <remarks>
    /// This event provides notifications about the overall scan operation state and any associated messages
    /// (such as error descriptions). Use the <see cref="BleScanStateEventArgs.IsScanning"/> property to determine
    /// the current scan status, and check <see cref="BleScanStateEventArgs.Message"/> for contextual information.
    /// </remarks>
    event EventHandler<BleScanStateEventArgs>? OnScanStateChanged;
}
