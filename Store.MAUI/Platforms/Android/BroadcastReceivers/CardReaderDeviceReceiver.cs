using Android.Bluetooth;
using Android.Content;
using Android.Util;
using NewBindingAndroid;
using Store.MAUI.Platforms.Android.Services;
using StoresUI.Shared.Models.DeviceConfig;
using StoreUI.Pages.Interfaces;
using DeviceType = StoreInterface.Enums.DeviceType;
using Device = StoresUI.Shared.Models.DeviceConfig.Device;

namespace Store.MAUI.Platforms.Android.BroadcastReceivers;

/// <summary>
/// Handles broadcast intents related to card reader device events on Android.
/// </summary>
/// <remarks>
/// This broadcast receiver listens for various device lifecycle and state change events
/// from the native card reader manager, including device discovery, pairing, connection,
/// disconnection, and firmware updates. It routes these events to the <see cref="ICardReaderService"/>
/// for application-level handling.
/// 
/// The receiver also monitors Bluetooth discovery state changes to update the UI scan status.
/// All event processing is protected by a lock to ensure thread-safe service access.
/// </remarks>
public class CardReaderDeviceReceiver : BroadcastReceiver
{
    /// <summary>
    /// Called when a broadcast intent is received by this receiver.
    /// </summary>
    /// <param name="context">The context in which the receiver is running. May be null.</param>
    /// <param name="intent">The intent being received. May be null.</param>
    /// <remarks>
    /// This method processes the following intent actions:
    /// - <see cref="CardReaderManager.ActionDeviceFound"/>: Handles discovery of available devices
    /// - <see cref="CardReaderManager.ActionDevicePairing"/>: Handles device pairing requests
    /// - <see cref="CardReaderManager.ActionDeviceConnected"/>: Handles successful device connections
    /// - <see cref="CardReaderManager.ActionDeviceFailedToConnect"/>: Handles connection failures
    /// - <see cref="CardReaderManager.ActionDeviceDisconnected"/>: Handles device disconnections
    /// - <see cref="CardReaderManager.ActionDeviceScanTimeout"/>: Handles scan timeout events
    /// - <see cref="CardReaderManager.ActionDeviceFirmwareUpdateStarted"/>: Handles firmware update start
    /// - <see cref="CardReaderManager.ActionDeviceFirmwareUpdateInProgress"/>: Handles firmware update progress
    /// - <see cref="CardReaderManager.ActionDeviceFirmwareUpdateFinished"/>: Handles firmware update completion
    /// - <see cref="BluetoothAdapter.ActionDiscoveryStarted"/>: Handles Bluetooth discovery start
    /// - <see cref="BluetoothAdapter.ActionDiscoveryFinished"/>: Handles Bluetooth discovery end
    /// 
    /// All extras are logged for debugging purposes, with exception handling to prevent logging errors
    /// from crashing the receiver.
    /// </remarks>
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
                    Log.Info("CardReaderDeviceReceiver", $"Extra received: {key} = {intent.Extras.Get(key)}");
                }
                catch (Exception ex)
                {
                    // Protect logging from unexpected exceptions to avoid crashing receiver.
                    Log.Warn("CardReaderDeviceReceiver", $"Failed to log extra '{key}': {ex.Message}");
                }
            }
        }
        else
        {
            Log.Warn("CardReaderDeviceReceiver", "⚠️ Intent has no extras at all");
        }

        lock (this)
        {
            var cardReaderService = IPlatformApplication.Current?.Services?.GetService<ICardReaderService>() as CardReaderService;
            var action = intent?.Action;
            var deviceConnectionMethod = intent?.GetIntExtra(CardReaderManager.ExtraDeviceConnectionMethod, 5) ?? 5;
            var connectionMethod = (ConnectionMethod)deviceConnectionMethod;
            if (action == CardReaderManager.ActionDeviceFound)
            {
                var deviceNames = intent?.GetStringArrayExtra(CardReaderManager.ExtraDeviceNames);
                var devices = deviceNames?
                    .Select(name => new Device
                    {
                        Name = name,
                        Type = DeviceType.CardReader,
                        State = ConnectionState.Disconnected,
                        ConnectionMethod = ConnectionMethod.Bluetooth,
                    })
                    .ToList() ?? [];
                cardReaderService?.OnCardReaderDiscovered(devices);
            }
            else if (action == CardReaderManager.ActionDevicePairing)
            {
                var deviceName = intent?.GetStringExtra(CardReaderManager.ExtraDeviceName);
                cardReaderService?.DevicePairing(deviceName, connectionMethod);
            }
            else if (action == CardReaderManager.ActionDeviceConnected)
            {
                var deviceName = intent?.GetStringExtra(CardReaderManager.ExtraDeviceName);
                cardReaderService?.OnDeviceConnected(deviceName, connectionMethod);
            }
            else if (action == CardReaderManager.ActionDeviceFailedToConnect)
            {
                var deviceName = intent?.GetStringExtra(CardReaderManager.ExtraDeviceName);
                cardReaderService?.OnDeviceFailToConnect(deviceName, connectionMethod);
            }
            else if (action == CardReaderManager.ActionDeviceDisconnected)
            {
                var deviceName = intent?.GetStringExtra(CardReaderManager.ExtraDeviceName);
                cardReaderService?.OnDeviceDisconnected(deviceName, connectionMethod);
            }
            else if (action == CardReaderManager.ActionDeviceScanTimeout)
            {
                cardReaderService?.OnScanTimeout();
            }
            else if (action == CardReaderManager.ActionDeviceFirmwareUpdateStarted)
            {
                var deviceName = intent?.GetStringExtra(CardReaderManager.ExtraDeviceName);
                cardReaderService?.OnFirmwareUpdatedStarted(deviceName, connectionMethod);
            }
            else if (action == CardReaderManager.ActionDeviceFirmwareUpdateInProgress)
            {
                var deviceName = intent?.GetStringExtra(CardReaderManager.ExtraDeviceName);
                var progress = intent?.GetDoubleExtra(CardReaderManager.ExtraFirmwareUpdateProgress, 0) ?? 0;
                cardReaderService?.OnFirmwareUpdateProgress(deviceName, progress, connectionMethod);
            }
            else if (action == CardReaderManager.ActionDeviceFirmwareUpdateFinished)
            {
                var deviceName = intent?.GetStringExtra(CardReaderManager.ExtraDeviceName);
                cardReaderService?.OnFirmwareUpdateFinished(deviceName, connectionMethod);
            }
            else if (intent?.Action == BluetoothAdapter.ActionDiscoveryStarted)
            {
                cardReaderService?.OnCardReaderScanStateChanged(true);
            }
            else if (intent?.Action == BluetoothAdapter.ActionDiscoveryFinished)
            {
                cardReaderService?.OnCardReaderScanStateChanged(false);
            }
        }
    }
}
