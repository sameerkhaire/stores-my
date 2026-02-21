using StoreUI.Pages.Interfaces;
using Device = StoresUI.Shared.Models.DeviceConfig.Device;

namespace Store.MAUI.Platforms.iOS.Services;

public class UsbPrinterService : IUsbPrinterService
{
    public event EventHandler<PrinterStateEventArgs>? OnPrinterStateChanged;
    public event EventHandler<UsbPermissionEventArgs>? OnUsbPermissionResult;
    public event EventHandler<UsbDeviceChangedEventArgs>? OnUsbDeviceChanged;

    public void Beep() { }

    public void OpenDrawer() { }

    public bool Connect(Device device) => true;

    public bool IsPrinterConnected { get; private set; }

    public bool IsDefaultPrinterConnected => false;

    public bool Disconnect() => true;

    public Device? ConnectedPrinter { get; set; }

    public void PrintHTMLReceipt(string htmlText, bool openDrawer = false) { }

    public void Dispose() { }

    public IEnumerable<Device> AttachedUsbDevices { get; } = new List<Device>();
}
