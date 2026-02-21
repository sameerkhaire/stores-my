using Android.Content;
using Android.Hardware.Usb;
using Android.OS;
using Android.Util;
using StoreUI.Pages.Interfaces;
using Store.MAUI.Platforms.Android.Services;
using AndroidUsbDevice = Android.Hardware.Usb.UsbDevice;

namespace Store.MAUI.Platforms.Android.BroadcastReceivers;

/// <summary>
/// BroadcastReceiver that listens for USB device attach/detach events and forwards them
/// to the application's USB printer service.
/// </summary>
/// <remarks>
/// This receiver is responsible for:
/// - Capturing USB device broadcast intents from the Android OS
/// - Extracting the USB device information from the intent extras
/// - Handling API version differences (pre-Tiramisu vs Tiramisu+)
/// - Determining whether the device was attached or detached
/// - Notifying the UsbPrinterService of the device change
/// - Logging diagnostic information for troubleshooting
///
/// Thread Safety:
/// Device change notifications are synchronized using a lock to prevent race conditions
/// when multiple USB events occur in rapid succession.
///
/// Error Handling:
/// The receiver is designed to be resilient. Logging failures and service notification
/// errors are caught and logged without propagating exceptions, ensuring the receiver
/// remains functional even if unexpected errors occur.
///
/// Intent Extras Expected:
/// - UsbManager.ExtraDevice: Android.Hardware.Usb.UsbDevice parcelable containing device info
///
/// Intent Actions Handled:
/// - UsbManager.ActionUsbDeviceAttached: Indicates a USB device was connected
/// - UsbManager.ActionUsbDeviceDetached: Indicates a USB device was disconnected
///
/// API Level Compatibility:
/// - Tiramisu (API 33+): Uses GetParcelableExtra with explicit type parameter
/// - Pre-Tiramisu: Uses GetParcelableExtra without type parameter
/// </remarks>
public class UsbDeviceReceiver : BroadcastReceiver
{
    /// <summary>
    /// Called when the BroadcastReceiver receives an Intent broadcast.
    /// </summary>
    /// <remarks>
    /// This method performs the following steps in sequence:
    /// 1. Validates that the context and intent are not null
    /// 2. Logs all intent extras for debugging and diagnostic purposes
    /// 3. Retrieves the UsbPrinterService instance from the application's dependency injection container
    /// 4. Extracts the USB device from the intent extras, handling API level differences
    /// 5. Determines the change type (attached vs. detached) based on the intent action
    /// 6. Notifies the USB printer service of the device state change
    /// </remarks>
    /// <param name="context">
    /// The Context in which the receiver is running. May be null; method returns early if null.
    /// Used to access the application's service provider for retrieving the UsbPrinterService.
    /// </param>
    /// <param name="intent">
    /// The Intent being received, containing USB device information and action details.
    /// May be null; method returns early if null.
    /// Expected extras: UsbManager.ExtraDevice (The Android USB device parcelable)
    /// Expected actions: UsbManager.ActionUsbDeviceAttached or UsbManager.ActionUsbDeviceDetached
    /// </param>
    /// <exception cref="Exception">
    /// Exceptions thrown during logging or service notification are caught and logged
    /// without being re-thrown, ensuring the receiver remains robust.
    /// </exception>
    public override void OnReceive(Context? context, Intent? intent)
    {
        if (context == null || intent == null)
            return;

        // Log all extras received with the intent for debugging purposes
        if (intent?.Extras != null)
        {
            foreach (var key in intent.Extras.KeySet()!)
            {
                try
                {
                    Log.Info("USB", $"Extra received: {key} = {intent.Extras.Get(key)}");
                }
                catch (Exception ex)
                {
                    // Protect logging from unexpected exceptions to avoid crashing receiver.
                    Log.Warn("USB", $"Failed to log extra '{key}': {ex.Message}");
                }
            }
        }
        else
        {
            Log.Warn("USB", "⚠️ Intent has no extras at all");
        }

        // Synchronize access to the USB device attached/detached handling logic
        lock (this)
        {
            // Retrieve the UsbPrinterService from the application's service provider
            var usbPrinterService = IPlatformApplication.Current?.Services?.GetService<IUsbPrinterService>() as UsbPrinterService;

            AndroidUsbDevice? device = null;
            if (Build.VERSION.SdkInt >= BuildVersionCodes.Tiramisu) // API 33
            {
                // Newer API requires specifying the class when retrieving parcelable extras
                device = intent?.GetParcelableExtra(UsbManager.ExtraDevice, Java.Lang.Class.FromType(typeof(AndroidUsbDevice))) as AndroidUsbDevice;
            }
            else
            {
                // Older APIs use the simpler overload
                device = intent?.GetParcelableExtra(UsbManager.ExtraDevice) as AndroidUsbDevice;
            }

            // Filter out null devices
            if (device == null)
                return;

            var usbDeviceChangeType = UsbDeviceChangeType.Detached;
            if (intent?.Action == UsbManager.ActionUsbDeviceAttached)
            {
                usbDeviceChangeType = UsbDeviceChangeType.Attached;
            }

            // Notify the UsbPrinterService of the device change (if the service is available)
            try
            {
                usbPrinterService?.UsbDeviceChanged(usbDeviceChangeType, device);
            }
            catch (Exception ex)
            {
                // Guard against exceptions from service handling to keep receiver robust.
                Log.Error("USB", $"Error notifying UsbPrinterService: {ex.Message}");
            }
        }
    }
}
