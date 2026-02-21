using StoreUI.Pages.Interfaces;
using Device = StoresUI.Shared.Models.DeviceConfig.Device;

namespace Store.MAUI.Platforms.iOS.Services;

public class BlePrinterService : IBlePrinterService
{
    public bool IsScanning => false;

    public bool IsPrinterConnected { get; set; }

    public IEnumerable<Device> DiscoveredBleDevices => new List<Device>();

    public bool IsDefaultPrinterConnected { get; set; }

    public Device? ConnectedPrinter { get; set; }

    public event EventHandler? OnPermissionDenied;
    public event EventHandler<PrinterStateEventArgs>? OnPrinterStateChanged;
    public event EventHandler<BleDeviceChangedEventArgs>? OnBleDeviceChanged;
    public event EventHandler<BleScanStateEventArgs>? OnScanStateChanged;

    public void Beep()
    {
        
    }

    public bool Connect(Device device) => true;

    public bool Disconnect() => true;

    public void Dispose()
    {
        
    }

    public void OpenDrawer()
    {
        
    }

    public void PrintHtmlReceipt(string htmlText)
    {
        
    }

    public void StartScan(bool askPermission = false)
    {
        
    }

    public void StopScan()
    {
        
    }
}
