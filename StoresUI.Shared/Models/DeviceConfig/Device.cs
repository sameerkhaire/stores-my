using Newtonsoft.Json;
using StoreInterface.Code;
using StoreInterface.Enums;
using StoresUI.Shared.Attributes;
using StoresUI.Shared.Resources;

namespace StoresUI.Shared.Models.DeviceConfig;

/// <summary>
/// Provides device configuration models and enumerations for managing device connections.
/// 
/// This namespace contains:
/// - ConnectionMethod: Enumeration of supported connection protocols (USB, Wi-Fi, Serial, Ethernet, Bluetooth)
/// - ConnectionState: Enumeration of device connection states (Connecting, Connected, Disconnecting, Disconnected, FailedToConnect)
/// - Device: Represents a configurable device with identification, type, and connection metadata
/// - DeviceConfiguration: Container for managing a collection of configured devices
/// 
/// All enumerations use ResourceDisplayAttribute for localized display names via the Labels resource.
/// The Device class implements type-safe equality comparison and excludes runtime state from persistence.
/// </summary>
public enum ConnectionMethod
{
    /// <summary>
    /// Connection over USB.
    /// </summary>
    [ResourceDisplay("USB", typeof(Labels))]
    Usb,

    /// <summary>
    /// Connection over Wi‑Fi (wireless).
    /// </summary>
    [ResourceDisplay("Wifi", typeof(Labels))]
    Wifi,

    /// <summary>
    /// Connection over a serial interface (e.g., RS‑232).
    /// </summary>
    [ResourceDisplay("Serial", typeof(Labels))]
    Serial,

    /// <summary>
    /// Unknown or unspecified connection method.
    /// </summary>
    [ResourceDisplay("Unknown", typeof(Labels))]
    Unknown,

    /// <summary>
    /// Connection over Ethernet (wired network).
    /// </summary>
    [ResourceDisplay("Ethernet", typeof(Labels))]
    Ethernet,

    /// <summary>
    /// Connection over Bluetooth.
    /// </summary>
    [ResourceDisplay("Bluetooth", typeof(Labels))]
    Bluetooth,
}

/// <summary>
/// Represents the current connection state of a device.
/// The <see cref="ResourceDisplayAttribute"/> values are used for localizable display names.
/// 
/// Members:
///   Connecting - Device is actively attempting to establish connection
///   Connected - Device is connected and available for communication
///   Disconnecting - Device is actively terminating the connection
///   Disconnected - Device is disconnected or unavailable
///   FailedToConnect - Connection attempt failed; device not responding
///   Unknown - Connection state is unknown or has not been determined
/// </summary>
public enum ConnectionState
{
    /// <summary>
    /// The device is currently try to make connection.
    /// </summary>
    [ResourceDisplay("Connecting", typeof(Labels))]
    Connecting,

    /// <summary>
    /// The device is currently connected and available.
    /// </summary>
    [ResourceDisplay("Connected", typeof(Labels))]
    Connected,

    /// <summary>
    /// The device is currently try to make connection.
    /// </summary>
    [ResourceDisplay("Disconnecting", typeof(Labels))]
    Disconnecting,

    /// <summary>
    /// The device is currently disconnected or unavailable.
    /// </summary>
    [ResourceDisplay("Disconnected", typeof(Labels))]
    Disconnected,

    /// <summary>
    /// The system is trying to connect with device but device is not available at the moment.
    /// </summary>
    [ResourceDisplay("FailedToConnect", typeof(Labels))]
    FailedToConnect,

    /// <summary>
    /// The device connection state is unknown or has not been determined.
    /// </summary>
    [ResourceDisplay("Unknown", typeof(Labels))]
    Unknown,
}

/// <summary>
/// Represents a configurable device in the system with identifying information, type metadata, and connection details.
/// 
/// Properties:
///   Default - Indicates if this is the default device for its purpose (default: false)
///   Name - Human-readable name of the device (default: empty string)
///   ProductId - USB product ID for USB devices
///   VendorId - USB vendor ID for USB devices
///   Address - Bluetooth address in formats like "00:11:22:33:44:55", "00-11-22-33-44-55", or "001122334455"
///   Description - Optional notes or description about the device (default: empty string)
///   Type - Logical device type from DeviceType enumeration (default: Unknown)
///   ConnectionMethod - The protocol used to connect to this device (default: Unknown)
///   State - Current connection state; excluded from serialization (default: Disconnected)
///   Connecting - Convenience property; true when State is Connecting
///   Disconnecting - Convenience property; true when State is Disconnecting
///   Connected - Convenience property; true when State is Connected
///   Disconnected - Convenience property; true when State is Disconnected
///   IsReceiptPrinter - Convenience property; true when Type is ReceiptPrinter
/// 
/// Equality Comparison:
///   Implements type-safe equality based on persistent configuration properties only (Name, Address, Description, ProductId, VendorId, Type, ConnectionMethod).
///   Runtime state properties are excluded from equality and hash code calculations to ensure consistent comparisons.
/// </summary>
public class Device
{
    /// <summary>
    /// Indicates whether this device is the default device for its purpose.
    /// Default is <see langword="false"/>.
    /// </summary>
    public bool Default { get; set; }

    /// <summary>
    /// Human-readable name of the device.
    /// Defaults to an empty string.
    /// </summary>
    public string Name { get; set; } = string.Empty;

    /// <summary>
    /// Gets or sets the product ID of the USB device.
    /// </summary>
    public int ProductId { get; set; }

    /// <summary>
    /// Gets or sets the vendor ID of the USB device.
    /// </summary>
    public int VendorId { get; set; }

    /// <summary>
    /// Bluetooth address used to reach the device.
    /// Typical formats:
    /// - "00:11:22:33:44:55"
    /// - "00-11-22-33-44-55"
    /// - "001122334455"
    /// </summary>
    public string Address { get; set; } = string.Empty;

    /// <summary>
    /// Optional description or notes about the device.
    /// Defaults to an empty string.
    /// </summary>
    public string Description { get; set; } = string.Empty;

    /// <summary>
    /// The logical type of the device (see <see cref="DeviceType"/>).
    /// Defaults to <see cref="DeviceType.Unknown"/>.
    /// </summary>
    public DeviceType Type { get; set; } = DeviceType.Unknown;

    /// <summary>
    /// The connection method used by the device.
    /// Defaults to <see cref="ConnectionMethod.Unknown"/>.
    /// </summary>
    public ConnectionMethod ConnectionMethod { get; set; } = ConnectionMethod.Unknown;

    /// <summary>
    /// The current connection state of the device.
    /// Defaults to <see cref="ConnectionState.Disconnected"/>.
    /// </summary>
    [JsonIgnore]
    public ConnectionState State { get; set; } = ConnectionState.Disconnected;

    /// <summary>
    /// True when the device's <see cref="State"/> equals <see cref="ConnectionState.Connecting"/>.
    /// This is a convenience read-only property.
    /// </summary>
    [JsonIgnore]
    public bool Connecting => State == ConnectionState.Connecting;

    /// <summary>
    /// True when the device's <see cref="State"/> equals <see cref="ConnectionState.Disconnecting"/>.
    /// This is a convenience read-only property.
    /// </summary>
    [JsonIgnore]
    public bool Disconnecting => State == ConnectionState.Disconnecting;

    /// <summary>
    /// True when the device's <see cref="State"/> equals <see cref="ConnectionState.Connected"/>.
    /// This is a convenience read-only property.
    /// </summary>
    [JsonIgnore]
    public bool Connected => State == ConnectionState.Connected;

    /// <summary>
    /// True when the device's <see cref="State"/> equals <see cref="ConnectionState.Disconnected"/>.
    /// This is a convenience read-only property.
    /// </summary>
    [JsonIgnore]
    public bool Disconnected => State == ConnectionState.Disconnected;

    /// <summary>
    /// True when the device <see cref="Type"/> is a receipt printer.
    /// This is a convenience read-only property used for UI logic or feature gating.
    /// </summary>
    [JsonIgnore]
    public bool IsReceiptPrinter => Type == DeviceType.ReceiptPrinter;
    
    // Type-safe equality
    public bool Equals(Device? other)
    {
        if (ReferenceEquals(this, other))
            return true;
        if (other is null)
            return false;
 
        // Compare persistent properties only (ignore runtime State/Connected/Disconnected)
        var sc = StringComparer.Ordinal;
        return ProductId == other.ProductId
               && VendorId == other.VendorId
               && sc.Equals(Name, other.Name)
               && sc.Equals(Address, other.Address)
               && sc.Equals(Description, other.Description)
               && Type == other.Type
               && ConnectionMethod == other.ConnectionMethod;
    }
 
    public override bool Equals(object? obj) =>
        obj is Device d && Equals(d);
 
    public override int GetHashCode()
    {
        var sc = StringComparer.Ordinal;
        int nameHash = Name is null ? 0 : sc.GetHashCode(Name);
        int addressHash = Address is null ? 0 : sc.GetHashCode(Address);
        int descHash = Description is null ? 0 : sc.GetHashCode(Description);
 
        // Combine the same fields used in Equals; up to 8 parameters supported.
        return HashCode.Combine(Default, ProductId, VendorId, nameHash, addressHash, descHash, (int)Type, (int)ConnectionMethod);
    }
 
    public static bool operator ==(Device? left, Device? right) =>
        left is null ? right is null : left.Equals(right);
 
    public static bool operator !=(Device? left, Device? right) =>
        !(left == right);
}

/// <summary>
/// Manages a collection of Device configurations for the application.
/// Inherits from LocalConfigBase to provide local configuration persistence.
/// 
/// Properties:
///   Devices - Collection of configured Device objects (default: empty list)
/// </summary>
public class DeviceConfiguration: LocalConfigBase
{
    public List<Device> Devices { get; set; } = [];
}
