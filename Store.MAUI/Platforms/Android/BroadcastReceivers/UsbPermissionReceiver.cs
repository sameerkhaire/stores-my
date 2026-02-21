using Android.Content;
using Android.Hardware.Usb;
using Android.OS;
using Android.Util;
using BindingAndroidUsbReceiptPrinter;
using Store.MAUI.Platforms.Android.Services;
using StoreUI.Pages.Interfaces;
using AndroidUsbDevice = Android.Hardware.Usb.UsbDevice;
using Device = StoresUI.Shared.Models.DeviceConfig.Device;

namespace Store.MAUI.Platforms.Android.BroadcastReceivers;

/// <summary>
/// BroadcastReceiver that listens for USB permission events and notifies the UsbPrinterService
/// about the result of permission requests for USB devices.
/// </summary>
/// <remarks>
/// This receiver is registered to handle USB permission broadcasts from the system.
/// When a user grants or denies USB permission for a device, the system broadcasts
/// an intent with action matching <see cref="USBReceiptPrinterManager.ActionUsbPermission"/>.
/// 
/// The receiver performs the following operations:
/// 1. Validates that the received intent matches the expected USB permission action
/// 2. Logs all intent extras for debugging purposes
/// 3. Thread-safely extracts the USB device information from the intent
/// 4. Maps the Android USB device to the application's Device model
/// 5. Notifies the UsbPrinterService with the permission result and device details
/// 
/// Thread Safety: Access to USB permission handling is synchronized using a lock
/// to ensure thread-safe operations when processing concurrent permission events.
/// 
/// API Level Handling: The receiver handles Android API differences when extracting
/// parcelable extras, supporting both pre-Tiramisu (API &lt; 33) and Tiramisu+ (API 33+) versions.
/// </remarks>
public class UsbPermissionReceiver : BroadcastReceiver
{
    /// <summary>
    /// Called when a broadcast matching the registered intent filter is received.
    /// Handles USB permission events and passes the result to the UsbPrinterService.
    /// </summary>
    /// <param name="context">The context in which the receiver is running.</param>
    /// <param name="intent">The intent being received, containing USB device and permission information.</param>
    /// <remarks>
    /// This method performs the following steps:
    /// 1. Validates the intent action matches the expected USB permission action
    /// 2. Logs intent extras for debugging
    /// 3. Extracts the USB device from the intent (handles API level differences)
    /// 4. Creates a Device model from the USB device information
    /// 5. Extracts the permission grant result
    /// 6. Notifies the UsbPrinterService of the permission result
    /// 
    /// The method uses a lock statement to ensure thread-safe access to shared resources.
    /// If the intent or USB device is null, the method returns early without processing.
    /// </remarks>
    public override void OnReceive(Context? context, Intent? intent)
    {
        // Check if the intent action matches the expected USB permission action
        if (intent?.Action != USBReceiptPrinterManager.ActionUsbPermission)
            return;

        // Log all extras received with the intent for debugging purposes
        if (intent?.Extras != null)
        {
            foreach (var key in intent.Extras.KeySet()!)
            {
                Log.Info("USB", $"Extra received: {key} = {intent.Extras.Get(key)}");
            }
        }
        else
        {
            Log.Warn("USB", "⚠️ Intent has no extras at all");
        }

        // Synchronize access to the USB permission handling logic
        lock (this)
        {
            // Retrieve the UsbPrinterService from the application's service provider
            var usbPrinterService = IPlatformApplication.Current?.Services?.GetService<IUsbPrinterService>() as UsbPrinterService;

            AndroidUsbDevice? androidUsbDevice = null;
            if (Build.VERSION.SdkInt >= BuildVersionCodes.Tiramisu) // API 33
            {
                androidUsbDevice = intent?.GetParcelableExtra(UsbManager.ExtraDevice, Java.Lang.Class.FromType(typeof(AndroidUsbDevice))) as AndroidUsbDevice;
            }
            else
            {
                androidUsbDevice = intent?.GetParcelableExtra(UsbManager.ExtraDevice) as AndroidUsbDevice;
            }
            if (androidUsbDevice == null)
                return;
            // Map the Android USB device to the application's UsbDevice model
            var device = new Device
            {
                VendorId = androidUsbDevice.VendorId,
                ProductId = androidUsbDevice.ProductId,
                Name = androidUsbDevice.ProductName ?? string.Empty,
            };

            // Get the permission result from the intent
            var isPermissionGranted = intent?.GetBooleanExtra(UsbManager.ExtraPermissionGranted, false) == true;
            // Notify the UsbPrinterService of the permission result and the device
            usbPrinterService?.UsbPermissionResult(device, isPermissionGranted);
        }
    }
}
