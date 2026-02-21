using StoreInterface.Models.Tenant;
using StoreUI.Pages.Interfaces;
using Device = StoresUI.Shared.Models.DeviceConfig.Device;

namespace Store.MAUI.Platforms.iOS.Services;

public class CardReaderService : ICardReaderService
{
    public bool IsScanning => false;
    public bool IsCardReaderConnected => false;

    public Device? ConnectedCardReader { get; set; }

    public IEnumerable<Device> DiscoveredCardReaders => [];

    public event EventHandler? OnPermissionDenied;
    public event EventHandler<string>? OnDevicePairing;
    public event EventHandler<List<Device>>? OnDeviceDiscovered;
    public event EventHandler<BleScanStateEventArgs>? OnScanStateChanged;
    public event EventHandler<FirmwareUpdateEventArgs>? OnFirmwareUpdate;
    public event EventHandler<DeviceConnectionChangedEventArgs>? OnDeviceConnectionChanged;

    public void ConfirmPairing()
    {
        
    }

    public void CancelPairing()
    {

    }

    public void Connect(Device device)
    {
        
    }

    public void Disconnect()
    {
        
    }

    public void Dispose()
    {
        
    }

    public void StartScan(bool askPermission = false)
    {
        
    }

    public void SetTriPosConfig(TenantMerchantTriPosResponse response)
    {

    }
}
