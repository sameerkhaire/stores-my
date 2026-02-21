using Android.Bluetooth;
using Android.Content;
using Android.OS;
using Android.Util;
using Store.MAUI.Platforms.Android.Services;
using StoreUI.Pages.Interfaces;

namespace Store.MAUI.Platforms.Android.BroadcastReceivers;

/// <summary>
/// Broadcast receiver that handles Bluetooth device discovery and discovery state broadcasts on Android.
/// </summary>
/// <remarks>
/// This receiver listens for the following actions:
/// - <see cref="BluetoothDevice.ActionFound"/>: a Bluetooth device has been found during discovery.
/// - <see cref="BluetoothAdapter.ActionDiscoveryStarted"/>: discovery has started.
/// - <see cref="BluetoothAdapter.ActionDiscoveryFinished"/>: discovery has finished.
///
/// The receiver attempts to resolve an <see cref="IBlePrinterService"/> implementation from the
/// platform services and forwards relevant events to it. Logging of intent extras is performed
/// to aid debugging. The receiver is designed to be resilient to missing context or intent data.
/// Thread-safety: event handling is guarded by a lock on the receiver instance to avoid concurrent
/// re-entrancy issues from the Android broadcast delivery mechanism.
/// </remarks>
public class BleDeviceReceiver : BroadcastReceiver
{
    /// <summary>
    /// Called when a matching broadcast intent is received.
    /// </summary>
    /// <param name="context">The <see cref="Context"/> in which the receiver is running. May be <c>null</c> when invoked improperly; method will return immediately in that case.</param>
    /// <param name="intent">The received <see cref="Intent"/>. May be <c>null</c>; method will return immediately when <c>null</c>.</param>
    /// <remarks>
    /// Behavior:
    /// - If <paramref name="intent"/> has extras, each extra key/value pair is logged (protected with try/catch to avoid crashing).
    /// - When action is <see cref="BluetoothDevice.ActionFound"/>, the code extracts a <see cref="BluetoothDevice"/> from the intent's extras.
    ///   The API-specific overload of <see cref="Intent.GetParcelableExtra(string, Java.Lang.Class)"/> is used when running on API 33+.
    /// - When action is <see cref="BluetoothAdapter.ActionDiscoveryStarted"/> or <see cref="BluetoothAdapter.ActionDiscoveryFinished"/>,
    ///   the receiver notifies the resolved <see cref="IBlePrinterService"/> via <c>OnBleScanStateChanged</c>.
    /// </remarks>
    /// <exception cref="System.Exception">Exceptions thrown while logging individual extras are caught and logged; they are not propagated.</exception>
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

        lock (this)
        {
            var blePrinterService = IPlatformApplication.Current?.Services?.GetService<IBlePrinterService>() as BlePrinterService;

            if (intent?.Action == BluetoothDevice.ActionFound)
            {
                BluetoothDevice? device;
                if (Build.VERSION.SdkInt >= BuildVersionCodes.Tiramisu) // API 33
                {
                    // Newer API requires specifying the class when retrieving parcelable extras
                    device = intent?.GetParcelableExtra(BluetoothDevice.ExtraDevice, Java.Lang.Class.FromType(typeof(BluetoothDevice))) as BluetoothDevice;
                }
                else
                {
                    // Older APIs use the simpler overload
                    device = intent?.GetParcelableExtra(BluetoothDevice.ExtraDevice) as BluetoothDevice;
                }

                if (device != null)
                {
                    blePrinterService?.OnBleDeviceFound(device);
                }
            }
            else if (intent?.Action == BluetoothAdapter.ActionDiscoveryStarted)
            {
                blePrinterService?.OnBleScanStateChanged(true);
            }
            else if (intent?.Action == BluetoothAdapter.ActionDiscoveryFinished)
            {
                blePrinterService?.OnBleScanStateChanged(false);
            }
        }
    }
}
