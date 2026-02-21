using StoresUI.Shared.Models.DeviceConfig;

namespace StoreUI.Pages.Interfaces;

/// <summary>
/// Specifies the connection state of a USB printer.
/// </summary>
public enum PrinterState
{
    /// <summary>
    /// Indicates the printer is connected.
    /// </summary>
    Connected,
    
    /// <summary>
    /// Indicates the printer is trying to connect but connection is interrupted.
    /// </summary>
    FailToConnect,

    /// <summary>
    /// Indicates the printer is disconnected.
    /// </summary>
    Disconnected,
}

/// <summary>
/// Provides data for the PrinterStateChanged event, indicating the current printer state.
/// </summary>
public class PrinterStateEventArgs : EventArgs
{
    /// <summary>
    /// Gets the current state of the printer.
    /// </summary>
    public PrinterState State { get; }

    /// <summary>
    /// Initializes a new instance of the PrinterStateEventArgs class with the specified state.
    /// </summary>
    /// <param name="state">The state of the printer.</param>
    public PrinterStateEventArgs(PrinterState state) => State = state;
}

/// <summary>
/// Provides data for USB permission request results, containing the target device and authorization status.
/// 
/// This event argument is raised when the system responds to a USB device permission request,
/// indicating whether the user or system granted permission to communicate with the specified device.
/// </summary>
public class UsbPermissionEventArgs(Device device, bool isPermissionGranted) : EventArgs
{
    /// <summary>
    /// Gets the USB device for which permission was requested.
    /// </summary>
    public Device Device { get; } = device;

    /// <summary>
    /// Gets a value indicating whether permission was granted for the USB device.
    /// A value of true means the device can be accessed; false means access was denied.
    /// </summary>
    public bool IsPermissionGranted { get; } = isPermissionGranted;
}

/// <summary>
/// Describes the type of change that occurred to a USB device in the system.
/// </summary>
public enum UsbDeviceChangeType
{
    /// <summary>
    /// Device was attached to the system.
    /// </summary>
    Attached,

    /// <summary>
    /// Device was detached from the system.
    /// </summary>
    Detached
}

/// <summary>
/// Provides data for events that signal USB device attachment or detachment.
/// 
/// This event argument is raised when USB devices are connected to or disconnected from the system.
/// Use the ChangeType property to determine whether the event represents a device attachment or detachment.
/// The Timestamp property indicates when the change was detected.
/// </summary>
public class UsbDeviceChangedEventArgs(UsbDeviceChangeType changeType) : EventArgs
{
    /// <summary>
    /// Gets or sets the USB device that was attached or detached.
    /// May be null if the device information could not be determined.
    /// </summary>
    public object? Device { get; set; }

    /// <summary>
    /// Gets the kind of change that occurred: Attached or Detached.
    /// </summary>
    public UsbDeviceChangeType ChangeType { get; } = changeType;

    /// <summary>
    /// Gets the UTC timestamp when the device change was observed.
    /// </summary>
    public DateTime Timestamp { get; } = DateTime.UtcNow;
}

/// <summary>
/// Defines the contract for USB printer services, providing comprehensive management of USB printer devices.
/// 
/// This service enables applications to:
/// - Connect to and disconnect from USB printers
/// - Enumerate available USB devices
/// - Print HTML-formatted receipts
/// - Control printer peripherals (beep, cash drawer)
/// - Manage default printer preferences
/// - Monitor printer connection state changes and USB device attachment/detachment events
/// 
/// Implementers must handle device enumeration, connection management, and event notifications
/// across different platforms and USB driver implementations.
/// </summary>
public interface IUsbPrinterService : IDisposable
{
    /// <summary>
    /// Gets a value indicating whether a printer is currently connected.
    /// </summary>
    public bool IsPrinterConnected { get; }

    /// <summary>
    /// Triggers a beep sound on the connected printer.
    /// Has no effect if no printer is currently connected.
    /// </summary>
    void Beep();

    /// <summary>
    /// Opens the cash drawer attached to the connected printer.
    /// Has no effect if no printer is currently connected or if the printer lacks a cash drawer.
    /// </summary>
    void OpenDrawer();

    /// <summary>
    /// Disconnects the currently connected printer.
    /// </summary>
    /// <returns>
    /// true if the printer was disconnected successfully; false if no printer was connected or disconnection failed.
    /// </returns>
    bool Disconnect();

    /// <summary>
    /// Establishes a connection to the specified USB device as a printer.
    /// </summary>
    /// <param name="device">The USB device to connect to.</param>
    /// <returns>
    /// true if the connection was established successfully; false if the connection attempt failed.
    /// </returns>
    bool Connect(Device device);

    /// <summary>
    /// Prints a receipt using HTML-formatted text content.
    /// The printer must be connected before calling this method.
    /// </summary>
    /// <param name="htmlText">The HTML text representing the receipt.</param>
    /// <param name="openDrawer">Indicates whether to open the cash drawer after printing.</param>
    void PrintHTMLReceipt(string htmlText, bool openDrawer = false);

    /// <summary>
    /// Gets a value indicating whether the configured default printer is currently connected.
    /// Returns false if no default printer is set.
    /// </summary>
    public bool IsDefaultPrinterConnected { get; }

    /// <summary>
    /// Gets or sets the currently connected USB printer device.
    /// Returns null if no printer is actively connected.
    /// </summary>
    public Device? ConnectedPrinter { get; set; }

    /// <summary>
    /// Gets an enumerable collection of USB devices currently attached to the system.
    /// The collection is empty if no USB devices are found.
    /// </summary>
    IEnumerable<Device> AttachedUsbDevices { get; }

    /// <summary>
    /// Occurs when the printer connection state changes between Connected, FailToConnect, and Disconnected.
    /// Subscribe to this event to monitor printer availability and connection failures.
    /// </summary>
    event EventHandler<PrinterStateEventArgs>? OnPrinterStateChanged;

    /// <summary>
    /// Occurs when the system responds to a USB device permission request.
    /// Subscribe to this event to be notified of authorization results for USB device access.
    /// </summary>
    event EventHandler<UsbPermissionEventArgs>? OnUsbPermissionResult;

    /// <summary>
    /// Occurs when a USB device is attached to or detached from the system.
    /// Check the ChangeType property to determine whether the event represents attachment or detachment.
    /// Subscribe to this event to dynamically update available device lists.
    /// </summary>
    event EventHandler<UsbDeviceChangedEventArgs>? OnUsbDeviceChanged;
}
