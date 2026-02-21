using Android.Hardware.Usb;
using StoreApi.Code.ReceiptPrinter;
using StoresUI.Shared.Models.DeviceConfig;
using StoreUI.Pages.Interfaces;
using AUsbDevice = Android.Hardware.Usb.UsbDevice;
using BAUsbReceiptPrinter = BindingAndroidUsbReceiptPrinter;
using Device = StoresUI.Shared.Models.DeviceConfig.Device;
using DeviceType = StoreInterface.Enums.DeviceType;

namespace Store.MAUI.Platforms.Android.Services;

/// <summary>
/// Provides USB printer services for the Android platform using the BindingAndroidUsbReceiptPrinter library.
/// Implements <see cref="IUsbPrinterService"/> to support printer operations such as beeping, opening the cash drawer,
/// connecting/disconnecting devices, printing receipts, and retrieving attached USB devices.
/// </summary>
public class UsbPrinterService : IUsbPrinterService
{
    /// <summary>
    /// Occurs when the printer state changes.
    /// </summary>
    public event EventHandler<PrinterStateEventArgs>? OnPrinterStateChanged;

    /// <summary>
    /// Occurs when the result of a USB permission request is available.
    /// This event is triggered after attempting to obtain permission for a USB device,
    /// providing information about the device and whether permission was granted.
    /// </summary>
    public event EventHandler<UsbPermissionEventArgs>? OnUsbPermissionResult;

    /// <summary>
    /// Occurs when a USB device is attached or detached. Use <see cref="UsbDeviceChangedEventArgs.ChangeType"/>
    /// to determine whether the event represents an attach or detach.
    /// </summary>
    public event EventHandler<UsbDeviceChangedEventArgs>? OnUsbDeviceChanged;

    /// <summary>
    /// Stores the list of attached USB devices.
    /// </summary>
    private readonly List<AUsbDevice> _attachedUsbDevices = new();

    /// <summary>
    /// Gets or sets the default USB printer device. Returns <c>null</c> if no default printer is set.
    /// </summary>
    public Device? DefaultPrinter { get; set; }

    /// <summary>
    /// Gets or sets a value indicating whether the default printer is currently connected.
    /// </summary>
    public bool IsDefaultPrinterConnected => ConnectedPrinter?.Default == true && ConnectedPrinter?.State == ConnectionState.Connected;

    /// <summary>
    /// Tracks whether the service instance has been disposed to prevent resource leaks and multiple disposal attempts.
    /// </summary>
    private bool _disposed;

    /// <summary>
    /// Manages USB receipt printer operations using the BindingAndroidUsbReceiptPrinter library.
    /// </summary>
    private readonly BAUsbReceiptPrinter.USBReceiptPrinterManager _printerManager;

    /// <summary>
    /// Initializes a new instance of the <see cref="UsbPrinterService"/> class.
    /// Sets up the USB receipt printer manager with the current Android context and attempts to auto-connect to the default printer.
    /// </summary>
    /// <param name="storageService">The persistent storage service for saving printer preferences.</param>
    public UsbPrinterService()
    {
        var context = Platform.CurrentActivity ?? Platform.AppContext;
        _printerManager = new BAUsbReceiptPrinter.USBReceiptPrinterManager(context);
        FetchInitiallyAttachedUsbDevices();

        OnUsbDeviceChanged -= OnUsbDeviceChanged;
        OnUsbDeviceChanged += OnUsbDeviceChanged;
    }

    /// <summary>
    /// Triggers a beep sound on the connected USB printer.
    /// </summary>
    public void Beep() => _printerManager.Beep();

    /// <summary>
    /// Opens the cash drawer on the connected USB receipt printer.
    /// </summary>
    public void OpenDrawer() => _printerManager.OpenDrawer();

    /// <summary>
    /// Connects to a USB device matching the specified <paramref name="device"/>.
    /// Returns true if the connection was successful; otherwise, false.
    /// </summary>
    /// <param name="device">The USB device to connect to.</param>
    /// <returns>True if the connection was successful; otherwise, false.</returns>
    public bool Connect(Device device)
    {
        var androidDevice = _attachedUsbDevices
            .FirstOrDefault(d => d.ProductId == device.ProductId && d.VendorId == device.VendorId);
        if (androidDevice == null)
            return false;
        ConnectedPrinter = device;
        ConnectedPrinter.State = ConnectionState.Connecting;
        _printerManager.Connect(androidDevice);
        return true;
    }

    /// <summary>
    /// Disconnects from the currently connected USB printer.
    /// Always returns true.
    /// </summary>
    /// <returns>True.</returns>
    public bool Disconnect()
    {
        if (ConnectedPrinter == null)
            return true;
        ConnectedPrinter.State = ConnectionState.Disconnecting;
        _printerManager.Disconnect();
        return true;
    }

    /// <summary>
    /// Prints an HTML-formatted receipt using the connected USB printer.
    /// Converts the HTML text to printer-compatible bytes and sends them to the printer.
    /// </summary>
    /// <param name="htmlText">The HTML text of the receipt.</param>
    /// <param name="openDrawer">Whether to open the cash drawer after printing.</param>
    public void PrintHTMLReceipt(string htmlText, bool openDrawer = false)
    {
        var htmlBytes = ReceiptPrinter.GenerateFromHtml(htmlText, lineLength: 48);
        _printerManager.PrintRawBytes(htmlBytes, openDrawer);
    }

    /// <summary>
    /// Gets or sets the currently connected USB printer device.
    /// Returns <c>null</c> if no printer is connected.
    /// </summary>
    public Device? ConnectedPrinter { get; set; }

    /// <summary>
    /// Gets the list of attached USB devices.
    /// If the internal list is empty, it populates it from the printer manager.
    /// The returned collection contains <see cref="UsbDevice"/> objects with vendor ID, product ID, and product name.
    /// </summary>
    public IEnumerable<Device> AttachedUsbDevices => _attachedUsbDevices
        .Where(aud => IsSupportedUsbDevice(aud.VendorId, aud.ProductId))
        .Select(aud => new Device
        {
            VendorId = aud.VendorId,
            ProductId = aud.ProductId,
            Name = aud.ProductName ?? string.Empty,
            ConnectionMethod = ConnectionMethod.Usb,
            Type = aud.VendorId == 9969 ? DeviceType.CardReader : DeviceType.ReceiptPrinter,
            Default = aud.VendorId == DefaultPrinter?.VendorId && aud.ProductId == DefaultPrinter?.ProductId,
        });

    /// <summary>
    /// Gets a value indicating whether a printer is currently connected.
    /// </summary>
    public bool IsPrinterConnected { get; private set; }

    /// <summary>
    /// Asynchronously retrieves initially attached USB devices from the printer manager and populates the internal device list.
    /// Filters devices to include only those with vendor IDs 4070 (receipt printer) or 9969 (card reader).
    /// </summary>
    private void FetchInitiallyAttachedUsbDevices()
    {
        var androidUsbDevices = _printerManager.AttachedUsbDevices.Values;
        var filteredAndroidUsbDevices = androidUsbDevices
            .Where(aud => IsSupportedUsbDevice(aud.VendorId, aud.ProductId));
        _attachedUsbDevices.AddRange(filteredAndroidUsbDevices);
    }

    /// <summary>
    /// Raises the <see cref="OnPrinterStateChanged"/> event to notify listeners of a printer state change.
    /// </summary>
    /// <param name="state">The new state of the printer.</param>
    internal void OnPrinterStatusChanged(PrinterState state)
    {
        IsPrinterConnected = state == PrinterState.Connected;
        if (IsPrinterConnected)
        {
            Beep();
            if (ConnectedPrinter != null)
                ConnectedPrinter.State = ConnectionState.Connected;
        }
        else
        {
            var isPrinterConnecting = ConnectedPrinter?.State == ConnectionState.Connecting;
            if (!isPrinterConnecting && ConnectedPrinter != null)
            {
                ConnectedPrinter.State = ConnectionState.Disconnected;
                ConnectedPrinter = null;
            }
        }
        OnPrinterStateChanged?.Invoke(this, new PrinterStateEventArgs(state));
    }

    /// <summary>
    /// Attempts to auto-connect to the default printer stored in persistent storage.
    /// </summary>
    internal void TryToAutoConnectPrinter()
    {
        if (DefaultPrinter == null)
        {
            return;
        }

        _ = AttachedUsbDevices;
        //var connected = Connect(DefaultPrinter);
    }

    /// <summary>
    /// Releases resources used by the <see cref="UsbPrinterService"/> instance.
    /// Ensures that the service is disposed only once and disconnects from the printer if connected.
    /// </summary>
    public void Dispose()
    {
        if (_disposed) return;

        _disposed = true;

        Disconnect();
        OnUsbDeviceChanged -= OnUsbDeviceChanged;
    }

    /// <summary>
    /// Raises the <see cref="OnUsbPermissionResult"/> event to notify listeners about the result of a USB permission request.
    /// </summary>
    /// <param name="device">The USB device for which permission was requested.</param>
    /// <param name="isPermissionGranted">True if permission was granted; otherwise, false.</param>
    internal void UsbPermissionResult(Device device, bool isPermissionGranted)
    {
        if (ConnectedPrinter?.State != ConnectionState.Connecting) return;

        if (isPermissionGranted)
        {
            // Try to connect the printer again after a short delay to ensure the system is ready
            Task.Delay(600).ContinueWith(task =>
            {
                // Need to check again if still connecting, as user might have connected or disconnected in the meantimes
                if (ConnectedPrinter?.State != ConnectionState.Connected)
                {
                    Connect(ConnectedPrinter!);
                }
            });
        }
        OnUsbPermissionResult?.Invoke(this, new UsbPermissionEventArgs(device, isPermissionGranted));
    }

    /// <summary>
    /// Raises the <see cref="OnUsbDeviceChanged"/> event to notify subscribers that a USB device was attached or detached.
    /// This method is intended to be called by platform-specific code or other internal components that detect USB device changes.
    /// </summary>
    /// <param name="changeType">The type of change that occurred (<see cref="UsbDeviceChangeType.Attached"/> or <see cref="UsbDeviceChangeType.Detached"/>).</param>
    /// <param name="device">The <see cref="UsbDevice"/> that was attached or detached.</param>
    internal void UsbDeviceChanged(UsbDeviceChangeType changeType, AUsbDevice device)
    {
        if (changeType == UsbDeviceChangeType.Attached)
        {
            _attachedUsbDevices.Add(device);
        }
        else
        {
            _attachedUsbDevices.RemoveAll(d => d.ProductName == device.ProductName && d.ProductId == device.ProductId && d.VendorId == device.VendorId);
        }
        var args = new UsbDeviceChangedEventArgs(changeType)
        {
            Device = device
        };
        OnUsbDeviceChanged?.Invoke(this, args);
    }

    /// <summary>
    /// Handles <see cref="OnUsbDeviceChanged"/> events raised by this service or external producers.
    /// - When a device is attached, adds it to the internal <see cref="_attachedUsbDevices"/> list if not already present.
    /// - When a device is detached, removes it from the internal list and disconnects if it was the currently connected printer.
    /// </summary>
    /// <param name="sender">The event source (may be null).</param>
    /// <param name="e">Event arguments containing the device and the change type.</param>
    private void UsbDeviceChanged(object? sender, UsbDeviceChangedEventArgs e)
    {
        if (e.Device is not AUsbDevice device) return;

        if (e.ChangeType == UsbDeviceChangeType.Attached)
        {
            if (!_attachedUsbDevices.Any(d => d.ProductId == device.ProductId && d.VendorId == device.VendorId))
            {
                _attachedUsbDevices.Add(device);
            }
        }
        else if (e.ChangeType == UsbDeviceChangeType.Detached)
        {
            var existingDevice = _attachedUsbDevices.FirstOrDefault(d => d.ProductId == device.ProductId && d.VendorId == device.VendorId);
            if (existingDevice != null)
            {
                _attachedUsbDevices.Remove(existingDevice);
            }
            // If the detached device is the currently connected printer, disconnect it
            if (ConnectedPrinter != null &&
                ConnectedPrinter.ProductId == device.ProductId &&
                ConnectedPrinter.VendorId == device.VendorId)
            {
                ConnectedPrinter = null;
                IsPrinterConnected = false;
                OnPrinterStatusChanged(PrinterState.Disconnected);
            }
        }
    }

    /// <summary>
    /// Validates vendor and product IDs of a USB device to determine if it matches a supported printer or card reader.
    /// Currently filters for vendor IDs 4070 and 9969.
    /// </summary>
    /// <param name="vendorId">The vendor ID of the USB device.</param>
    /// <param name="productId">The product ID of the USB device.</param>
    /// <returns>True if the device matches a supported vendor and product ID; otherwise, false.</returns>
    private bool IsSupportedUsbDevice(int vendorId, int productId)
    {
        return vendorId == 4070 || vendorId == 9969;
    }
}
