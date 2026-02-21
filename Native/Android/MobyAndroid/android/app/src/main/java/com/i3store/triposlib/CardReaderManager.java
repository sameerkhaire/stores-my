package com.i3store.triposlib;

import android.Manifest;
import android.app.Activity;
import android.content.Context;
import android.content.Intent;
import android.content.pm.PackageManager;
import android.os.Build;
import android.util.Log;

import androidx.core.content.ContextCompat;

import com.vantiv.triposmobilesdk.BTPairingLedSequence;
import com.vantiv.triposmobilesdk.BluetoothDeviceScanListener;
import com.vantiv.triposmobilesdk.BluetoothScanRequestListener;
import com.vantiv.triposmobilesdk.Configuration;
import com.vantiv.triposmobilesdk.Device;
import com.vantiv.triposmobilesdk.DeviceConfiguration;
import com.vantiv.triposmobilesdk.DeviceConnectionListener;
import com.vantiv.triposmobilesdk.OTAUpdateListener;
import com.vantiv.triposmobilesdk.OTAUpdateType;
import com.vantiv.triposmobilesdk.VTP;
import com.vantiv.triposmobilesdk.enums.DeviceType;
import com.vantiv.triposmobilesdk.triPOSMobileSDK;

import java.util.ArrayList;
import java.util.Hashtable;
import java.util.List;
import java.util.Objects;

/**
 * Manages the connection and communication with Ingenico card reader devices using the triPOS Mobile SDK.
 * <p>
 * This class handles the complete lifecycle of card reader device management, including:
 * <ul>
 *   <li>Scanning for Bluetooth card reader devices (filters for Moby devices starting with 'M')</li>
 *   <li>Connecting to card readers via Bluetooth or USB</li>
 *   <li>Managing device pairing confirmation and cancellation</li>
 *   <li>Handling Android runtime permissions for Bluetooth and location access</li>
 *   <li>Listening to and broadcasting device connection events</li>
 *   <li>Monitoring firmware over-the-air (OTA) updates</li>
 *   <li>Safely disconnecting and deinitializing the SDK</li>
 * </ul>
 * </p>
 * <p>
 * The manager uses Android's broadcast system to communicate device events to the rest of the application.
 * </p>
 * <p>
 * <strong>Usage Example:</strong>
 * <pre>
 * CardReaderManager manager = new CardReaderManager(context);
 * if (!manager.checkPermissions()) {
 *     manager.askRequiredPermissions();
 * }
 * manager.scanCardReaderDevices();
 * // Listen for broadcasts: ACTION_DEVICE_FOUND, ACTION_DEVICE_CONNECTED, etc.
 * </pre>
 * </p>
 * <p>
 * <strong>Broadcast Actions:</strong><br>
 * The class broadcasts the following intents with package scope:
 * <ul>
 *   <li>{@link #ACTION_DEVICE_FOUND} - A device scan has completed with results</li>
 *   <li>{@link #ACTION_DEVICE_PAIRING} - A device requires pairing confirmation</li>
 *   <li>{@link #ACTION_DEVICE_CONNECTED} - A device has successfully connected</li>
 *   <li>{@link #ACTION_DEVICE_DISCONNECTED} - A device has disconnected</li>
 *   <li>{@link #ACTION_DEVICE_SCAN_TIMEOUT} - A device scan has timed out</li>
 *   <li>{@link #ACTION_DEVICE_FAILED_TO_CONNECT} - Failed to connect to a device</li>
 *   <li>{@link #ACTION_DEVICE_FIRMWARE_UPDATE_STARTED} - Device firmware update has started</li>
 *   <li>{@link #ACTION_DEVICE_FIRMWARE_UPDATE_FINISHED} - Device firmware update has completed</li>
 *   <li>{@link #ACTION_DEVICE_FIRMWARE_UPDATE_IN_PROGRESS} - Device firmware update progress update</li>
 * </ul>
 * </p>
 * <p>
 * <strong>Intent Extras:</strong>
 * <ul>
 *   <li>{@link #EXTRA_DEVICE_NAME} - The name of the connected device</li>
 *   <li>{@link #EXTRA_DEVICE_NAMES} - Array of discovered device names (in ACTION_DEVICE_FOUND)</li>
 *   <li>{@link #EXTRA_DEVICE_CONNECTION_METHOD} - Connection method: 5 for Bluetooth, 0 for USB</li>
 *   <li>{@link #EXTRA_FIRMWARE_UPDATE_PROGRESS} - OTA update progress as a double (0.0-100.0)</li>
 * </ul>
 * </p>
 *
 * @see DeviceConnectionListener
 * @see OTAUpdateListener
 * @see BluetoothScanRequestListener
 */
public class CardReaderManager {
    /** Request code for Bluetooth and location permission requests. */
    public static final int BLE_PERMISSION_REQUEST_CODE = 875;

    /** Intent extra: String name of the device. */
    public static final String EXTRA_DEVICE_NAME = "deviceName";
    /** Intent extra: String[] array of discovered device names. */
    public static final String EXTRA_DEVICE_NAMES = "deviceNames";
    /** Intent extra: int connection method (5 for Bluetooth, 0 for USB). */
    public static final String EXTRA_DEVICE_CONNECTION_METHOD = "deviceConnectionMethod";
    /** Intent extra: double progress value for firmware updates (0.0 to 100.0). */
    public static final String EXTRA_FIRMWARE_UPDATE_PROGRESS = "firmwareUpdateProgress";

    /** Broadcast action: Device scan completed with results. Extra: {@link #EXTRA_DEVICE_NAMES}. */
    public static final String ACTION_DEVICE_FOUND = "com.i3store.triposlib.ACTION_DEVICE_FOUND";
    /** Broadcast action: Device pairing confirmation needed. Extra: {@link #EXTRA_DEVICE_NAME}. */
    public static final String ACTION_DEVICE_PAIRING = "com.i3store.triposlib.ACTION_DEVICE_PAIRING";
    /** Broadcast action: Device connected successfully. Extra: {@link #EXTRA_DEVICE_NAME}. */
    public static final String ACTION_DEVICE_CONNECTED = "com.i3store.triposlib.ACTION_DEVICE_CONNECTED";
    /** Broadcast action: Device disconnected. Extra: {@link #EXTRA_DEVICE_NAME}. */
    public static final String ACTION_DEVICE_DISCONNECTED = "com.i3store.triposlib.ACTION_DEVICE_DISCONNECTED";
    /** Broadcast action: Device scan timed out without results. */
    public static final String ACTION_DEVICE_SCAN_TIMEOUT = "com.i3store.triposlib.ACTION_DEVICE_SCAN_TIMEOUT";
    /** Broadcast action: Failed to connect to device. Extra: {@link #EXTRA_DEVICE_NAME}. */
    public static final String ACTION_DEVICE_FAILED_TO_CONNECT = "com.i3store.triposlib.ACTION_DEVICE_FAILED_TO_CONNECT";
    /** Broadcast action: Device firmware update started. Extra: {@link #EXTRA_DEVICE_NAME}. */
    public static final String ACTION_DEVICE_FIRMWARE_UPDATE_STARTED = "com.i3store.triposlib.ACTION_DEVICE_FIRMWARE_UPDATE_STARTED";
    /** Broadcast action: Device firmware update completed. Extra: {@link #EXTRA_DEVICE_NAME}. */
    public static final String ACTION_DEVICE_FIRMWARE_UPDATE_FINISHED = "com.i3store.triposlib.ACTION_DEVICE_FIRMWARE_UPDATE_FINISHED";
    /** Broadcast action: Device firmware update in progress. Extras: {@link #EXTRA_DEVICE_NAME}, {@link #EXTRA_FIRMWARE_UPDATE_PROGRESS}. */
    public static final String ACTION_DEVICE_FIRMWARE_UPDATE_IN_PROGRESS = "com.i3store.triposlib.ACTION_DEVICE_FIRMWARE_UPDATE_IN_PROGRESS";

    /** Application context for accessing system services and sending broadcasts. */
    private final Context context;
    /** Parent activity used for requesting runtime permissions. */
    private final Activity _activity;
    /** Shared VTP instance from the triPOS Mobile SDK for device operations. */
    private final VTP _sharedVTP;
    /** Shared SDK configuration instance for device type-specific settings. */
    private Configuration _sharedConfig;
    /** Device-specific configuration (identifier, connection type, etc.). */
    private DeviceConfiguration _deviceConfig;

    /** Listener callback for managing device pairing confirmation flow. */
    private DeviceConnectionListener.ConfirmPairingListener _confirmPairingListener = null;

    /** Runnable that initializes the VTP SDK with the current configuration. */
    private final Runnable _initializeSDKRunnable;

    /**
     * Listener for over-the-air (OTA) firmware updates on the connected device.
     * Broadcasts {@link #ACTION_DEVICE_FIRMWARE_UPDATE_STARTED},
     * {@link #ACTION_DEVICE_FIRMWARE_UPDATE_FINISHED}, and
     * {@link #ACTION_DEVICE_FIRMWARE_UPDATE_IN_PROGRESS} intents with progress updates.
     */
    private final OTAUpdateListener _otaUpdateListener = new OTAUpdateListener() {
        @Override
        public void onOverTheAirUpdateStarted(OTAUpdateType otaUpdateType, Hashtable hashtable) {
            final Intent intent = new Intent(ACTION_DEVICE_FIRMWARE_UPDATE_STARTED);
            sendBroadcast(intent);
        }

        @Override
        public void onOverTheAirUpdateFinished(OTAUpdateType otaUpdateType, Hashtable hashtable) {
            final Intent intent = new Intent(ACTION_DEVICE_FIRMWARE_UPDATE_FINISHED);
            sendBroadcast(intent);
        }

        @Override
        public void onOverTheAirUpdateProgress(OTAUpdateType otaUpdateType, double progress, Hashtable hashtable) {
            final Intent intent = new Intent(ACTION_DEVICE_FIRMWARE_UPDATE_IN_PROGRESS);
            intent.putExtra(EXTRA_FIRMWARE_UPDATE_PROGRESS, progress);
            sendBroadcast(intent);
        }
    };

    /**
     * Listener for device connection lifecycle events from the triPOS Mobile SDK.
     * Handles pairing confirmations, successful connections, disconnections, and errors.
     * All events are broadcast to the application via intents:
     * <ul>
     *   <li>{@link #ACTION_DEVICE_PAIRING} - When pairing confirmation is required</li>
     *   <li>{@link #ACTION_DEVICE_CONNECTED} - When successfully connected</li>
     *   <li>{@link #ACTION_DEVICE_DISCONNECTED} - When device disconnects</li>
     *   <li>{@link #ACTION_DEVICE_FAILED_TO_CONNECT} - On connection failure</li>
     * </ul>
     */
    private final DeviceConnectionListener _deviceConnectionListener = new DeviceConnectionListener() {

        @Override
        public void onConfirmPairing(List<BTPairingLedSequence> ledSequence, String deviceName, ConfirmPairingListener confirmPairingListener) {
            Intent intent = new Intent(ACTION_DEVICE_PAIRING);
            intent.putExtra(EXTRA_DEVICE_NAME, deviceName);
            sendBroadcast(intent);
            _confirmPairingListener = confirmPairingListener;
        }

        @Override
        public void onConnected(Device device, String description, String model, String serialNumber) {
            if (device == null) return;

            Intent intent = new Intent(ACTION_DEVICE_CONNECTED);
            sendBroadcast(intent);
        }

        @Override
        public void onDisconnected(Device device) {
            if (device == null) return;

            Intent intent = new Intent(ACTION_DEVICE_DISCONNECTED);
            sendBroadcast(intent);
        }

        @Override
        public void onError(Exception e) {
            if (Objects.requireNonNull(e.getMessage()).equalsIgnoreCase("No devices found to connect")) {
                Intent intent = new Intent(ACTION_DEVICE_FAILED_TO_CONNECT);
                sendBroadcast(intent);
            }
        }

        @Override
        public void onBatteryLow() {

        }

        @Override
        public void onWarning(Exception e) {

        }
    };

    /**
     * Listener for Bluetooth device scan results from the triPOS Mobile SDK.
     * Filters discovered BLE devices to find Moby devices (names starting with 'M').
     * Broadcasts scan results via {@link #ACTION_DEVICE_FOUND} or {@link #ACTION_DEVICE_SCAN_TIMEOUT} intents.
     */
    private final BluetoothScanRequestListener _bluetoothScanRequestListener = new BluetoothScanRequestListener() {
        @Override
        public void onScanRequestCompleted(ArrayList<String> foundBleDeviceNames) {
            ArrayList<String> mobyDevices = new ArrayList<>();
            if (foundBleDeviceNames != null) {
                for (String deviceName : foundBleDeviceNames) {
                    if (deviceName != null && !deviceName.isEmpty() && deviceName.toLowerCase().startsWith("m")) {
                        mobyDevices.add(deviceName);
                    }
                }
            }
            Intent intent = new Intent(ACTION_DEVICE_FOUND);
            intent.putExtra(EXTRA_DEVICE_NAMES, mobyDevices.toArray(new String[0]));
            sendBroadcast(intent);
        }

        @Override
        public void onScanRequestError(Exception e) {
            if (e instanceof BluetoothDeviceScanListener) {
                sendBroadcast(new Intent(ACTION_DEVICE_SCAN_TIMEOUT));
            }
        }
    };

    /**
     * Initializes a new CardReaderManager instance with the provided context.
     * <p>
     * Sets up pre-configured triPOS SDK credentials and initializes the following:
     * <ul>
     *   <li>Stores the application context and parent activity</li>
     *   <li>Retrieves the shared VTP SDK instance</li>
     *   <li>Creates the SDK initialization runnable for later use</li>
     * </ul>
     * </p>
     * <p>
     * <strong>Note:</strong> The VTP SDK is not initialized immediately. It is initialized when
     * a device connection is requested via {@link #connectBluetoothCardReader(String)} or
     * {@link #connectUsbCardReader(String)}.
     * </p>
     *
     * @param context the application context used for permissions, broadcasts, and SDK initialization.
     *                Must implement {@code Activity} interface for permission requests.
     *
     * @see #connectBluetoothCardReader(String)
     * @see #connectUsbCardReader(String)
     */
    public CardReaderManager(Context context) {
        this.context = context;
        this._activity = (Activity) context;
        this._sharedVTP = triPOSMobileSDK.getSharedVtp();

        _initializeSDKRunnable = () -> {
            try {
                _sharedVTP.initialize(context, _sharedConfig, _deviceConnectionListener, _otaUpdateListener);
            } catch (Exception ex) {
                log(ex.getMessage());
            }
        };
    }

    /**
     * Checks whether all required Bluetooth and location permissions have been granted.
     * <p>
     * Permission requirements vary based on Android API level:
     * <ul>
     *   <li><strong>Android 12 (API 31) and below:</strong> Requires {@link android.Manifest.permission#ACCESS_FINE_LOCATION}</li>
     *   <li><strong>Android 12 (API 32) and above:</strong> Requires both {@link android.Manifest.permission#BLUETOOTH_SCAN}
     *       and {@link android.Manifest.permission#BLUETOOTH_CONNECT}</li>
     * </ul>
     * </p>
     *
     * @return {@code true} if all required permissions are granted; {@code false} otherwise.
     * @see #askRequiredPermissions()
     * @see #BLE_PERMISSION_REQUEST_CODE
     */
    public boolean checkPermissions() {
        boolean isAllPermissionGranted;
        if (Build.VERSION.SDK_INT < Build.VERSION_CODES.S) {
            isAllPermissionGranted = ContextCompat.checkSelfPermission(context, Manifest.permission.ACCESS_FINE_LOCATION) == PackageManager.PERMISSION_GRANTED;
        } else {
            isAllPermissionGranted = ContextCompat.checkSelfPermission(context, Manifest.permission.BLUETOOTH_SCAN) == PackageManager.PERMISSION_GRANTED &&
                    ContextCompat.checkSelfPermission(context, Manifest.permission.BLUETOOTH_CONNECT) == PackageManager.PERMISSION_GRANTED;
        }
        return isAllPermissionGranted;
    }

    /**
     * Requests required Bluetooth and location permissions from the user at runtime.
     * <p>
     * Launches a permission request dialog with the appropriate permissions for the current
     * Android API level. The response should be handled in {@code Activity.onRequestPermissionsResult()}
     * using {@link #BLE_PERMISSION_REQUEST_CODE} to identify this request.
     * </p>
     * <p>
     * Permission requests vary based on Android API level:
     * <ul>
     *   <li><strong>Android 12 (API 31) and below:</strong> Requests {@link android.Manifest.permission#ACCESS_FINE_LOCATION}</li>
     *   <li><strong>Android 12 (API 32) and above:</strong> Requests {@link android.Manifest.permission#BLUETOOTH_SCAN}
     *       and {@link android.Manifest.permission#BLUETOOTH_CONNECT}</li>
     * </ul>
     * </p>
     *
     * @see #BLE_PERMISSION_REQUEST_CODE
     * @see #checkPermissions()
     */
    public void askRequiredPermissions() {
        String[] permissionsToAsk;
        if (Build.VERSION.SDK_INT < Build.VERSION_CODES.S) {
            permissionsToAsk = new String[]{Manifest.permission.ACCESS_FINE_LOCATION};
        } else {
            permissionsToAsk = new String[]{Manifest.permission.BLUETOOTH_SCAN, Manifest.permission.BLUETOOTH_CONNECT};
        }

        _activity.requestPermissions(permissionsToAsk, BLE_PERMISSION_REQUEST_CODE);
    }

    /**
     * Configures the triPOS Mobile SDK with merchant and terminal information.
     * <p>
     * This method must be called before initiating device connections. The configuration is stored
     * in the shared {@code triPOSConfig} singleton and used during SDK initialization.
     * </p>
     *
     * @param token             The security token for triPOS API authentication.
     * @param version           The triPOS SDK version string.
     * @param accountId         The merchant account ID.
     * @param identifier        Optional identifier for the terminal.
     * @param terminalId        The unique identifier for the card reader terminal.
     * @param acceptorId        The acceptor ID (merchant identifier).
     * @param applicationId     The application ID for the POS software.
     * @param applicationName   The human-readable name of the POS application.
     *
     * @see #CardReaderManager(Context)
     */
    public void setConfiguration(
            String token,
            String version,
            String accountId,
            String identifier,
            String terminalId,
            String acceptorId,
            String applicationId,
            String applicationName
    ) {
        triPOSConfig.Token = token;
        triPOSConfig.Version = version;
        triPOSConfig.AccountId = accountId;
        triPOSConfig.AcceptorId = acceptorId;
        triPOSConfig.TerminalId = terminalId;
        triPOSConfig.Identifier = identifier;
        triPOSConfig.ApplicationId = applicationId;
        triPOSConfig.ApplicationName = applicationName;
    }

    /**
     * Initiates a Bluetooth device scan to discover available Ingenico Moby card readers.
     * <p>
     * This method performs an asynchronous scan that filters for Moby devices (device names
     * starting with 'M'). Results are broadcast via {@link #ACTION_DEVICE_FOUND} intent with
     * the device names in the {@link #EXTRA_DEVICE_NAMES} extra. If the scan times out,
     * {@link #ACTION_DEVICE_SCAN_TIMEOUT} is broadcast instead.
     * </p>
     * <p>
     * <strong>Prerequisites:</strong>
     * <ul>
     *   <li>Required Bluetooth and location permissions must be granted (check with {@link #checkPermissions()})</li>
     *   <li>The context passed to the constructor must be in an active state</li>
     * </ul>
     * </p>
     *
     * @see #ACTION_DEVICE_FOUND
     * @see #ACTION_DEVICE_SCAN_TIMEOUT
     * @see #EXTRA_DEVICE_NAMES
     * @see #checkPermissions()
     */
    public void scanCardReaderDevices() {
        triPOSConfig.clearConfig();
        _sharedConfig = triPOSConfig.getSharedConfig(DeviceType.IngenicoRuaBluetooth);
        try {
            _sharedVTP.scanBluetoothDevicesWithConfiguration(
                    context,
                    _sharedConfig,
                    _bluetoothScanRequestListener
            );
        } catch (Exception ignored) { }
    }

    /**
     * Initiates a connection to a USB-connected Ingenico card reader device.
     * <p>
     * This method configures the SDK for USB connection, sets the device identifier, and
     * initializes the VTP SDK on a separate thread. If a previous connection exists, it is
     * disconnected before establishing the new connection.
     * </p>
     * <p>
     * Connection events are broadcast as follows:
     * <ul>
     *   <li>{@link #ACTION_DEVICE_CONNECTED} - Connection successful</li>
     *   <li>{@link #ACTION_DEVICE_FAILED_TO_CONNECT} - Connection failed</li>
     *   <li>{@link #ACTION_DEVICE_PAIRING} - Pairing confirmation required (less common for USB)</li>
     * </ul>
     * </p>
     * <p>
     * <strong>Note:</strong> The actual connection is performed asynchronously. Callers should
     * register a broadcast receiver to listen for connection status updates.
     * </p>
     *
     * @param deviceIdentifier The unique identifier of the USB device to connect to.
     *                         This is typically obtained from USB discovery or configuration.
     *
     * @see #ACTION_DEVICE_CONNECTED
     * @see #ACTION_DEVICE_FAILED_TO_CONNECT
     * @see #EXTRA_DEVICE_NAME
     * @see #EXTRA_DEVICE_CONNECTION_METHOD
     * @see #disconnect()
     */
    public void connectUsbCardReader(String deviceIdentifier) {
        triPOSConfig.clearConfig();
        _sharedConfig = triPOSConfig.getSharedConfig(DeviceType.IngenicoRuaUsb);
        _deviceConfig = _sharedConfig.getDeviceConfiguration();
        _deviceConfig.setIdentifier(deviceIdentifier);
        if (_sharedVTP.getIsInitialized()) {
            disconnect();
        }

        if (_initializeSDKRunnable != null) {
            new Thread(_initializeSDKRunnable).start();
        }
    }

    /**
     * Initiates a connection to a Bluetooth-connected Ingenico Moby card reader device.
     * <p>
     * This method configures the SDK for Bluetooth connection, sets the device identifier, and
     * initializes the VTP SDK on a separate thread. If a previous connection exists, it is
     * disconnected before establishing the new connection.
     * </p>
     * <p>
     * The connection process may include a pairing confirmation step. Connection events are
     * broadcast as follows:
     * <ul>
     *   <li>{@link #ACTION_DEVICE_PAIRING} - Pairing confirmation required</li>
     *   <li>{@link #ACTION_DEVICE_CONNECTED} - Connection successful</li>
     *   <li>{@link #ACTION_DEVICE_FAILED_TO_CONNECT} - Connection failed</li>
     * </ul>
     * </p>
     * <p>
     * <strong>Prerequisites:</strong>
     * <ul>
     *   <li>Required Bluetooth and location permissions must be granted</li>
     *   <li>The device should have been discovered via {@link #scanCardReaderDevices()}</li>
     * </ul>
     * </p>
     * <p>
     * <strong>Note:</strong> The actual connection is performed asynchronously. Callers should
     * register a broadcast receiver to listen for connection status updates.
     * </p>
     *
     * @param deviceIdentifier The unique identifier (typically device name) of the Bluetooth device.
     *                         This should be obtained from a prior device scan.
     *
     * @see #ACTION_DEVICE_PAIRING
     * @see #ACTION_DEVICE_CONNECTED
     * @see #ACTION_DEVICE_FAILED_TO_CONNECT
     * @see #EXTRA_DEVICE_NAME
     * @see #EXTRA_DEVICE_CONNECTION_METHOD
     * @see #scanCardReaderDevices()
     * @see #confirmPairing()
     * @see #disconnect()
     */
    public void connectBluetoothCardReader(String deviceIdentifier) {
        triPOSConfig.clearConfig();
        _sharedConfig = triPOSConfig.getSharedConfig(DeviceType.IngenicoRuaBluetooth);
        _deviceConfig = _sharedConfig.getDeviceConfiguration();
        _deviceConfig.setIdentifier(deviceIdentifier);
        if (_sharedVTP.getIsInitialized()) {
            disconnect();
        }

        if (_initializeSDKRunnable != null) {
            new Thread(_initializeSDKRunnable).start();
        }
    }

    /**
     * Confirms the device pairing request after receiving an {@link #ACTION_DEVICE_PAIRING} broadcast.
     * <p>
     * This method should be called when the user confirms the pairing code shown on the device's
     * LED sequence. After confirmation, the pairing listener is cleared.
     * </p>
     * <p>
     * <strong>Note:</strong> This method does nothing if no pairing confirmation is pending.
     * </p>
     *
     * @see #ACTION_DEVICE_PAIRING
     * @see #cancelPairing()
     */
    public void confirmPairing() {
        if (_confirmPairingListener == null) return;
        _confirmPairingListener.confirmPairing();
        _confirmPairingListener = null;
    }

    /**
     * Cancels the device pairing request after receiving an {@link #ACTION_DEVICE_PAIRING} broadcast.
     * <p>
     * This method should be called when the user decides to cancel or reject the pairing with
     * the device. After cancellation, the pairing listener is cleared.
     * </p>
     * <p>
     * <strong>Note:</strong> This method does nothing if no pairing confirmation is pending.
     * </p>
     *
     * @see #ACTION_DEVICE_PAIRING
     * @see #confirmPairing()
     */
    public void cancelPairing() {
        if (_confirmPairingListener == null) return;
        _confirmPairingListener.cancelPairing();
        _confirmPairingListener = null;
    }

    /**
     * Disconnects the currently connected card reader device and deinitializes the VTP SDK.
     * <p>
     * This method safely shuts down the SDK connection. After disconnection, the
     * {@link #ACTION_DEVICE_DISCONNECTED} broadcast is triggered.
     * </p>
     * <p>
     * <strong>Note:</strong> This method gracefully handles any exceptions during deinitialization
     * and can be called safely even if no device is currently connected.
     * </p>
     *
     * @see #ACTION_DEVICE_DISCONNECTED
     * @see #connectBluetoothCardReader(String)
     * @see #connectUsbCardReader(String)
     */
    public void disconnect() {
        try {
            _sharedVTP.deinitialize();
        } catch (Exception ignored) { }
    }

    /**
     * Determines the connection method code based on the current device configuration.
     * <p>
     * Returns a numeric code representing the device connection type for use in broadcast intents.
     * </p>
     *
     * @return {@code 5} if device is Bluetooth; {@code 0} if device is USB
     *
     * @see #EXTRA_DEVICE_CONNECTION_METHOD
     */
    private int getDeviceConnectionMethod() {
        return _deviceConfig.getDeviceType() == DeviceType.IngenicoRuaBluetooth ? 5 : 0;
    }

    /**
     * Sends a broadcast intent with package scope and adds device metadata to the intent.
     * <p>
     * This method automatically adds device connection method and device name extras to the
     * broadcast intent (except for scan-related broadcasts which only include discovered device names).
     * The broadcast is scoped to the application's package for security.
     * </p>
     *
     * @param intent The intent to broadcast. Its action must be one of the ACTION_* constants.
     *
     * @see #ACTION_DEVICE_FOUND
     * @see #ACTION_DEVICE_SCAN_TIMEOUT
     * @see #EXTRA_DEVICE_NAME
     * @see #EXTRA_DEVICE_CONNECTION_METHOD
     */
    private void sendBroadcast(Intent intent) {
        intent.setPackage(context.getPackageName());
        if (!Objects.equals(intent.getAction(), ACTION_DEVICE_FOUND) && !Objects.equals(intent.getAction(), ACTION_DEVICE_SCAN_TIMEOUT)) {
            if (!intent.hasExtra(EXTRA_DEVICE_NAME)) {
                intent.putExtra(EXTRA_DEVICE_NAME, _deviceConfig.getIdentifier());
            }
            intent.putExtra(EXTRA_DEVICE_CONNECTION_METHOD, getDeviceConnectionMethod());
        }
        context.sendBroadcast(intent);
    }

    /**
     * Logs a debug message to the Android log with the tag "CardReaderManager".
     *
     * @param msg The message to log
     */
    private void log(String msg) {
        Log.d("CardReaderManager", msg);
    }
}
