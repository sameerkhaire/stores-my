package com.i3store.triposlib;

import android.Manifest;
import android.app.Activity;
import android.app.AlertDialog;
import android.content.Context;
import android.content.pm.PackageManager;
import android.os.Build;
import android.os.Handler;
import android.os.Looper;
import android.util.Log;

import androidx.activity.result.ActivityResultLauncher;
import androidx.activity.result.contract.ActivityResultContracts;
import androidx.annotation.Nullable;
import androidx.appcompat.app.AppCompatActivity;
import androidx.core.content.ContextCompat;

import com.google.gson.Gson;
import com.google.gson.reflect.TypeToken;
import com.i3store.triposlib.model.CheckOutResponse;
import com.vantiv.triposmobilesdk.BTPairingLedSequence;
import com.vantiv.triposmobilesdk.BluetoothScanRequestListener;
import com.vantiv.triposmobilesdk.Device;
import com.vantiv.triposmobilesdk.DeviceConnectionListener;
import com.vantiv.triposmobilesdk.DeviceInteractionListener;
import com.vantiv.triposmobilesdk.EmvData;
import com.vantiv.triposmobilesdk.FinancialCardData;
import com.vantiv.triposmobilesdk.OTAUpdateListener;
import com.vantiv.triposmobilesdk.OTAUpdateType;
import com.vantiv.triposmobilesdk.SaleRequestListener;
import com.vantiv.triposmobilesdk.VTP;
import com.vantiv.triposmobilesdk.VtpStatus;
import com.vantiv.triposmobilesdk.enums.AmountConfirmationType;
import com.vantiv.triposmobilesdk.enums.CardDataEntryMode;
import com.vantiv.triposmobilesdk.enums.CardHolderPresentCode;
import com.vantiv.triposmobilesdk.enums.DisplayTextIdentifiers;
import com.vantiv.triposmobilesdk.enums.DeviceType;
import com.vantiv.triposmobilesdk.enums.NumericInputType;
import com.vantiv.triposmobilesdk.enums.SelectionType;
import com.vantiv.triposmobilesdk.enums.TransactionStatus;
import com.vantiv.triposmobilesdk.exceptions.BluetoothDeviceScanException;
import com.vantiv.triposmobilesdk.logger.Log4jHelper;
import com.vantiv.triposmobilesdk.requests.SaleRequest;
import com.vantiv.triposmobilesdk.responses.HostResponseData;
import com.vantiv.triposmobilesdk.responses.SaleResponse;
import com.vantiv.triposmobilesdk.triPOSMobileSDK;

import org.apache.logging.log4j.LogManager;
import org.apache.logging.log4j.Logger;
import org.apache.logging.log4j.core.Appender;
import org.apache.logging.log4j.core.LoggerContext;
import org.apache.logging.log4j.core.appender.FileAppender;
import org.apache.logging.log4j.core.appender.RollingFileAppender;
import org.apache.logging.log4j.core.config.Configuration;

import java.io.File;
import java.lang.ref.WeakReference;
import java.math.BigDecimal;
import java.text.DateFormat;
import java.text.SimpleDateFormat;
import java.util.ArrayList;
import java.util.Date;
import java.util.HashMap;
import java.util.Locale;
import java.util.Map;
import java.util.Random;

public class DotNetBinding {

    public interface Callback {
        void OnSendStatus(String status, @Nullable HashMap<String, String> data);

        void log(String tag, String message);
    }

    public static final String STATUS_CONNECTED = "CONNECTED";
    public static final String STATUS_DISCONNECTED = "DISCONNECTED";
    public static final String STATUS_IN_PROGRESS = "TRANSACTION_INPROGRESS";
    public static final String STATUS_COMPLETED = "TRANSACTION_COMPLETED";
    public static final String STATUS_TIMEOUT = "TIMEOUT";
    private static final int MIN_POST_CONNECT_DELAY_MS = 6000;

    private enum State {
        Idle, RequestingPermissions, SelectingConnection, Scanning, Initializing, Ready, InTransaction, Disposed
    }

    private State state = State.Idle;

    private WeakReference<Activity> activityRef;
    private final Handler mainHandler = new Handler(Looper.getMainLooper());
    private Callback callback;
    private VTP sharedVtp;
    private static DotNetBinding dotNetBinding;

    private String amount = "";
    private String ticketNumber = "";
    private String referenceNumber = "";
    private DeviceType deviceType;
    private AlertDialog statusDialog;
    private ActivityResultLauncher<String[]> permissionLauncher;
    private final ArrayList<String> pendingPermissions = new ArrayList<>();
    private boolean isTransactionActive = false;

    private static final Random random = new Random();

    public DotNetBinding(Activity activity, Callback callback) {
        this.activityRef = new WeakReference<>(activity);
        this.callback = callback;
        this.sharedVtp = triPOSMobileSDK.getSharedVtp();
        sharedVtp.setStatusListener(vtpStatus ->
                mainHandler.post(() -> {
                    log("VTP Status====>", vtpStatus.name());
                    /*if (vtpStatus == VtpStatus.CardDataRetrievalTimeOut) {
                        showMessage("Transaction Status", "Transaction timed out.", true);
                        return;
                    }*/
                  /*  if (vtpStatus == VtpStatus.TransactionCancelled) {
                          showStatusMessage("Transaction canceled");
                        showMessage("Transaction Status", "Transaction canceled.", true);
                        return;
                    }*/
                }));

        registerPermissionLauncher(activity);
        log("Init", "Binding created");
    }


    public static DotNetBinding getInstance() {
        if (dotNetBinding == null) {
            dotNetBinding = new DotNetBinding();
        }

        return dotNetBinding;
    }

    private DotNetBinding() {

    }

    public void setConfiguration(String accountId,
                                 String applicationId,
                                 String acceptorId,
                                 String token,
                                 String applicationName,
                                 String version,
                                 String terminalId,
                                 String identifier,
                                 String ipAddress,
                                 int port) {
        triPOSConfig.AccountId = accountId;
        triPOSConfig.ApplicationId = applicationId;
        triPOSConfig.AcceptorId = acceptorId;
        triPOSConfig.Token = token;
        triPOSConfig.ApplicationName = applicationName;
        triPOSConfig.Version = version;
        triPOSConfig.TerminalId = terminalId;
        triPOSConfig.Identifier = identifier;

        log("setConfiguration",
                "Account=" + accountId +
                        " AppId=" + applicationId +
                        " Acceptor=" + acceptorId +
                        " Terminal=" + terminalId +
                        " Identifier=" + identifier);
    }


    // Explicit start with known device type (Bluetooth or USB)
    public void StartTransaction(String amount, String ticket, String reference, DeviceType type) {
        setTransactionDetail(amount, ticket, reference);
        if (!startSale()) {
            internalStartTransaction(type, false);
        }
    }

    // Ask user to choose Bluetooth or USB
    // String amount, ticket and reference will check if device connected then perform sale else go
    // to init device connection.
    public void StartTransactionAuto(String amount, String ticket, String reference) {
        setTransactionDetail(amount, ticket, reference);
        if (!startSale()) {
            internalStartTransaction(null, true);
        }
    }

    public boolean IsDeviceConnected() {
        return sharedVtp.getIsInitialized() &&
                sharedVtp.getDevice() != null &&
                sharedVtp.getDevice().getIsConnected() &&
                sharedVtp.getDevice().getIsInitialized();
    }

    private void setTransactionDetail(String amount, String ticket, String reference) {
        this.amount = amount;
        this.ticketNumber = ticket;
        this.referenceNumber = reference;
        log("SetTransactionDetail",
                "amount=" + amount + " ticket=" + ticket + " reference=" + reference);

    }

    private void internalStartTransaction(DeviceType explicitType,
                                          boolean allowSelection) {
        if (state == State.Disposed) {
            log("StartTransaction", "Ignored: disposed");
            return;
        }
        if (isTransactionActive) {
            log("StartTransaction", "Ignored: transaction already active");
            return;
        }
        log("allowSelection=" + allowSelection + " explicitType=" + explicitType, "");
        if (explicitType != null) {
            this.deviceType = explicitType;
            ensurePermissionsThenProceed(false);
        } else {
            ensurePermissionsThenProceed(allowSelection);
        }
    }

    public void cancelTransaction() {
        if (sharedVtp != null) {
            sharedVtp.cancelCurrentFlow();
        }
        finishWithTimeout();
    }

    public void Dispose() {
        log("Dispose", "Disposing binding");
        dismissStatusDialog();
        if (sharedVtp != null && sharedVtp.getIsInitialized()) {
            try {
                sharedVtp.deinitialize();
            } catch (Exception e) {
                log("Dispose", "Deinitialize error: " + e.getMessage());
            }
        }
        state = State.Disposed;
        callback = null;
        activityRef.clear();
    }

    public void ConfigureLog(Context context) {
        Log4jHelper.configureLog4j(context);
    }


    /**
     * Attempts to find the filename of the first configured FileAppender or RollingFileAppender.
     * @return The absolute path of the log file, or null if not found.
     */
    public String GetLogFilePath() {
        // Get the LoggerContext for the current application
        LoggerContext ctx = (LoggerContext) LogManager.getContext(false);
        // Get the Configuration which holds all appenders
        Configuration config = ctx.getConfiguration();


        // Get a map of all appenders configured globally
        Map<String, Appender> appenders = config.getAppenders();

        for (Appender app : appenders.values()) {
            if (app instanceof RollingFileAppender) {
                // Return the file path for a RollingFileAppender
                String fileName = ((RollingFileAppender) app).getFileName();
                if (fileName != null) {
                    return new File(fileName).getAbsolutePath();
                }
            } else if (app instanceof FileAppender) {
                // Return the file path for a standard FileAppender
                String fileName = ((FileAppender) app).getFileName();
                if (fileName != null) {
                    return new File(fileName).getAbsolutePath();
                }
            }
        }

        return null; // Return null if no suitable file appender is found
    }


    public void InitLog(){
        try{
            Logger logger = Log4jHelper.getLogger(VTP.class.getSimpleName());
            logger.info("initializeDevicePool");
        } catch (Exception e) {
            e.printStackTrace();
        }
    }

    // Permissions ----------------------------------------------------------------

    public void registerPermissionLauncher(Activity activity) {
        if (permissionLauncher != null) return;
        permissionLauncher =
                ((AppCompatActivity) activity)
                        .registerForActivityResult(new ActivityResultContracts.RequestMultiplePermissions(),
                                result -> {
                                    boolean granted = validatePermissions(result);
                                    if (!granted) {
                                        showPermissionDeniedDialog();
                                        transition(State.Idle);
                                    } else {
                                        log("Permissions", "Granted");
                                        afterPermissions(true);//Reset this flag from the allowSelection.
                                    }
                                });
    }

    private void ensurePermissionsThenProceed(boolean selection) {
        transition(State.RequestingPermissions);
        pendingPermissions.clear();
        if (Build.VERSION.SDK_INT < Build.VERSION_CODES.S) {
            addIfMissing(Manifest.permission.ACCESS_FINE_LOCATION);
        } else {
            addIfMissing(Manifest.permission.BLUETOOTH_SCAN);
            addIfMissing(Manifest.permission.BLUETOOTH_CONNECT);
        }
        if (Build.VERSION.SDK_INT >= Build.VERSION_CODES.TIRAMISU) {
            addIfMissing(Manifest.permission.POST_NOTIFICATIONS);
        }
        if (pendingPermissions.isEmpty()) {
            log("Permissions", "Already granted");
            afterPermissions(selection);
        } else {
            permissionLauncher.launch(pendingPermissions.toArray(new String[0]));
        }
    }

    private void addIfMissing(String perm) {
        Activity act = activityRef.get();
        if (act == null) return;
        if (ContextCompat.checkSelfPermission(act, perm) != PackageManager.PERMISSION_GRANTED) {
            pendingPermissions.add(perm);
        }
    }

    private boolean validatePermissions(Map<String, Boolean> map) {

        // No permissions to check -> pass
        if (map == null || map.isEmpty()) return true;

        if (Build.VERSION.SDK_INT < Build.VERSION_CODES.S) {
            // If the map contains ACCESS_FINE_LOCATION, it must be true; otherwise ignore it.
            return !map.containsKey(Manifest.permission.ACCESS_FINE_LOCATION)
                    || Boolean.TRUE.equals(map.get(Manifest.permission.ACCESS_FINE_LOCATION));
        }

        // For Android S+ only enforce keys that exist in the map
        boolean scanOk = !map.containsKey(Manifest.permission.BLUETOOTH_SCAN)
                || Boolean.TRUE.equals(map.get(Manifest.permission.BLUETOOTH_SCAN));

        boolean connectOk = !map.containsKey(Manifest.permission.BLUETOOTH_CONNECT)
                || Boolean.TRUE.equals(map.get(Manifest.permission.BLUETOOTH_CONNECT));

        return scanOk && connectOk;

    }

    private void showPermissionDeniedDialog() {
        Activity act = validActivity();
        if (act == null) {
            log("Activity is null", "TRUE");
            return;
        }
        new AlertDialog.Builder(act)
                .setTitle("Permissions")
                .setMessage("Required permissions were not granted. Transaction canceled.")
                .setPositiveButton("OK", (d, w) -> finishWithTimeout())
                .setCancelable(false)
                .show();
    }

    private void afterPermissions() {
        afterPermissions(false);
    }

    private void afterPermissions(boolean selectionAllowed) {
        if (selectionAllowed) {
            showConnectionSelectionDialog();
        } else {
            proceedConnectionFlow();
        }
    }

    // Connection selection -------------------------------------------------------

    private void showConnectionSelectionDialog() {
        transition(State.SelectingConnection);
        Activity act = validActivity();
        if (act == null) {
            log("Activity is null", "TRUE");
            finishWithTimeout();
            return;
        }

        CharSequence[] options = {"Bluetooth", "USB"};
        new AlertDialog.Builder(act)
                .setTitle("Choose Moby Connection Method")
                .setItems(options, (d, which) -> {
                    if ("Bluetooth".contentEquals(options[which])) {
                        deviceType = DeviceType.IngenicoRuaBluetooth;
                    } else {
                        deviceType = DeviceType.IngenicoRuaUsb;
                    }
                    proceedConnectionFlow();
                })
                .setCancelable(false)
                .show();
    }

    private boolean startSale() {
        if (IsDeviceConnected()) {
            transition(State.Ready);
            sendStatus(STATUS_CONNECTED, null);
            beginSale();
            return true;
        }
        return false;
    }

    private void proceedConnectionFlow() {
        if (!startSale()) {
            //In case sale flow has not been initialized then we will go with the Device Choose
            if (deviceType == DeviceType.IngenicoRuaUsb) {
                initializeSdk();
            } else {
                scanBluetoothDevices();
            }
        }
    }

    // Scanning / Initialization --------------------------------------------------

    private void scanBluetoothDevices() {
        transition(State.Scanning);
        if (sharedVtp == null) {
            log("scanBluetoothDevices", "sharedVtp null");
            finishWithTimeout();
            return;
        }
        log("scanBluetoothDevices", "Scanning...");
        try {
            sharedVtp.scanBluetoothDevicesWithConfiguration(validActivity(),
                    triPOSConfig.getSharedConfig(deviceType),
                    new BluetoothScanRequestListener() {
                        @Override
                        public void onScanRequestCompleted(ArrayList<String> list) {
                            ArrayList<String> moby = new ArrayList<>();
                            for (String d : list) if (d.startsWith("M")) moby.add(d);
                            if (moby.isEmpty()) {
                                showRetryScanDialog();
                            } else {
                                showDeviceSelection(moby);
                            }
                        }

                        @Override
                        public void onScanRequestError(Exception e) {
                            log("scanBluetoothDevices", "Error: " + e.getMessage());
                            if (e instanceof BluetoothDeviceScanException) {
                                showRetryScanDialog();
                            } else {
                                showMessage("Scan Error", e.getMessage(), true);
                            }
                        }
                    });
        } catch (Exception e) {
            // SendLog("ScanBTDevices", e.getMessage() != null ? e.getMessage() : "exception");

        }
    }

    private void showRetryScanDialog() {
        Activity act = validActivity();
        if (act == null) return;
        new AlertDialog.Builder(act)
                .setTitle("Moby Device Not Found")
                .setMessage("Moby device not detected. Please retry scanning. If the issue persists, restart the Moby 5500 device.")
                .setPositiveButton("Retry", (d, w) -> scanBluetoothDevices())
                .setNegativeButton("Cancel", (d, w) -> finishWithTimeout())
                .setCancelable(false)
                .show();
    }

    private void showDeviceSelection(ArrayList<String> moby) {
        Activity act = validActivity();
        if (act == null) return;
        new AlertDialog.Builder(act)
                .setCancelable(false)
                .setTitle("Choose Moby Device")
                .setItems(moby.toArray(new String[0]), (d, which) -> {
                    triPOSConfig.getSharedConfig(deviceType)
                            .getDeviceConfiguration()
                            .setIdentifier(moby.get(which));
                    initializeSdk();
                }).show();
    }

    private void initializeSdk() {
        transition(State.Initializing);
        if (sharedVtp == null) {
            log("initializeSdk", "sharedVtp null");
            finishWithTimeout();
            return;
        }
        log("initializeSdk", "Initializing deviceType=" + deviceType);
        new Thread(() -> {
            try {
                sharedVtp.initialize(validActivity().getApplicationContext(),
                        triPOSConfig.getSharedConfig(deviceType),
                        connectionListener,
                        otaListener);
            } catch (Exception e) {
                log("initializeSdk", "Initialization error: " + e.getMessage());
                mainHandler.post(()->{
                    finishWithTimeout("",e.getMessage(),true);
                });
            }
        }).start();
    }

    private final OTAUpdateListener otaListener = new OTAUpdateListener() {
        @Override public void onOverTheAirUpdateStarted(OTAUpdateType type, java.util.Hashtable table) {
            log("OTA", "Started: " + type);
            mainHandler.post(()->{
                showStatusMessage(type.toString()+"Update Started");
            });
        }

        @Override
        public void onOverTheAirUpdateFinished(OTAUpdateType type, java.util.Hashtable table) {
            log("OTA", "Finished: " + type);
            mainHandler.post(()->{
                showStatusMessage(type.toString()+"Update Finished");
            });
        }

        @Override
        public void onOverTheAirUpdateProgress(OTAUpdateType type, double pct, java.util.Hashtable table) {
            log("OTA", "Progress " + type + ": " + pct);
            mainHandler.post(()->{
              showStatusMessage(type.toString()+"Update in progress."+"Progress:"+pct);
            });
        }
    };

    // Central cleanup:
    private void cleanupAfterTransaction() {
        // sharedVtp.setStatusListener(null);
        resetTransactionFields();
        isTransactionActive = false;
        transition(State.Idle);
    }

    private final DeviceConnectionListener connectionListener = new DeviceConnectionListener() {
        @Override
        public void onConfirmPairing(java.util.List<BTPairingLedSequence> seq,
                                     String deviceName,
                                     ConfirmPairingListener listener) {
            Activity act = validActivity();
            if (act == null) return;
            act.runOnUiThread(new Runnable() {
                @Override
                public void run() {
                    new AlertDialog.Builder(act)
                            .setTitle("Bluetooth Pairing")
                            .setMessage("Pair with " + deviceName + "?")
                            .setPositiveButton("Confirm", (d, w) -> listener.confirmPairing())
                            .setNegativeButton("Cancel", (d, w) -> listener.cancelPairing())
                            .setCancelable(false)
                            .show();
                }
            });

        }


        @Override
        public void onConnected(Device device,
                                String description,
                                String model,
                                String serialNumber) {
            log("Device", "Connected model=" + model + " serial=" + serialNumber);
            transition(State.Ready);
            sendStatus(STATUS_CONNECTED, null);
            log("sharedVtp.getIsInitialized()", String.valueOf(sharedVtp.getIsInitialized()));
            log("sharedVtp.getDevice().getIsConnected()", String.valueOf(sharedVtp.getDevice().getIsConnected()));
            log("sharedVtp.getDevice().getIsInitialized()", String.valueOf(sharedVtp.getDevice().getIsInitialized()));
            log("Waiting for Sale Started ==>", "TRUE");
          /*  mainHandler.post(new Runnable() {
                @Override
                public void run()
                {
                    showStatusMessage("Connection in progress. Please wait.");
                }
            });
            mainHandler.postDelayed(() -> beginSale(), MIN_POST_CONNECT_DELAY_MS);*/
            beginSale();
        }


        @Override
        public void onDisconnected(Device device) {
            log("Device", "Disconnected");
            sendStatus(STATUS_DISCONNECTED, null);
            transition(State.Idle);
            mainHandler.post(()->{
                showStatusMessage("Device disconnected:"+device.getModel());
            });
        }

        @Override
        public void onError(Exception exception) {
            log("Device", "Error: " + exception.getMessage());
            sendStatus(STATUS_DISCONNECTED, null);
            transition(State.Idle);
            mainHandler.post(()->{
                showStatusMessage("onError:"+exception.getMessage());
            });
        }

        @Override
        public void onBatteryLow() {
            log("Device", "Battery low reported");
            mainHandler.post(()-> {
                showStatusMessage("Battery low reported");
            });
        }

        @Override
        public void onWarning(Exception e) {
            log("Device", "Warning: " + e.getMessage());
            mainHandler.post(()->{
                showStatusMessage(e.getMessage());
            });
        }
    };

    // Sale flow ------------------------------------------------------------------

    private void beginSale() {
        log("Begin Sale", "TRUE");
        if (state != State.Ready) {
            log("beginSale", "Invalid state=" + state);
            finishWithTimeout();
            return;
        }
        if (amount == null || amount.isBlank()) {
            log("beginSale", "Amount missing");
            finishWithTimeout();
            return;
        }

        transition(State.InTransaction);
        isTransactionActive = true;
        sendStatus(STATUS_IN_PROGRESS, null);

        try {
            sharedVtp.processSaleRequest(buildSaleRequest(), saleRequestListener, deviceInteractionListener);
            log("beginSale", "processSaleRequest dispatched");
        } catch (Exception e) {
            log("beginSale", "processSaleRequest error: " + e.getMessage());
            finishWithTimeout("Sale Error", e.getMessage(), true);
        }
    }

    private SaleRequest buildSaleRequest() {
        SaleRequest req = new SaleRequest();
        try {
            req.setTransactionAmount(new BigDecimal(amount));
        } catch (Exception e) {
            //req.setTransactionAmount(BigDecimal.ZERO);
            log("buildSaleRequest", "Invalid amount fallback 0");
        }
        req.setReferenceNumber(referenceNumber);
        req.setTicketNumber(ticketNumber);
        req.setCardholderPresentCode(CardHolderPresentCode.Present);
        req.setPinLessposConversionIndicator(true);
        return req;
    }

    private final SaleRequestListener saleRequestListener = new SaleRequestListener() {
        @Override
        public void onSaleRequestCompleted(SaleResponse saleResponse) {
            try {
                log("Sale", "Completed");
                mainHandler.post(() -> {
                    dismissStatusDialog();
                    log("dismissStatusDialog", "true");
                });

                CheckOutResponse checkOutResponse = new CheckOutResponse();

                // Default all fields to empty to guarantee null safety.
                String accountNumber = "";
                String cardType = "";
                String sequenceNumber = "";
                String hostMessage = "";
                String hostCode = "";
                String approvalNumber = "";
                String entryMode = "";
                String applicationIdentifier = "";
                String applicationLabel = "";
                String cryptoName = "";
                String transactionDate = "";
                String status = "";
                String signatureRequired = "";
                String bin = "";

                if (saleResponse != null) {
                    // Transaction date
                    Date txDate = saleResponse.getTransactionDateTime();
                    if (txDate != null) {
                        try {
                            DateFormat formatter = new SimpleDateFormat("dd-MM-yyyy hh:mm a", Locale.US);
                            transactionDate = safe(formatter.format(txDate));
                        } catch (Exception ex) {
                            log("DateFormatError", safe(ex.getMessage()));
                        }
                    }

                    // Card data
                    FinancialCardData card = saleResponse.getCard();
                    if (card != null) {
                        String masked = safe(card.getMaskedAccountNumber());
                        if (masked.length() > 4) {
                            accountNumber = masked.substring(masked.length() - 4);
                        } else {
                            accountNumber = masked;
                        }
                        cardType = safe(card.getCardLogo());
                        CardDataEntryMode mode = card.getEntryMode();
                        entryMode = mode != null ? safe(mode.name()) : "";
                        bin = safe(card.getBinValue());
                    }

                    // Host data
                    HostResponseData host = saleResponse.getHost();
                    if (host != null) {
                        sequenceNumber = safe(host.getTransactionID());
                        hostMessage = safe(host.getHostResponseMessage());
                        hostCode = safe(host.getHostResponseCode());
                        approvalNumber = safe(host.getApprovalNumber());

                        // Fallbacks
                        if (hostCode.isEmpty()) hostCode = safe(host.getExpressResponseCode());
                        if (hostMessage.isEmpty())
                            hostMessage = safe(host.getExpressResponseMessage());
                    }

                    // EMV data
                    EmvData emv = saleResponse.getEmv();
                    if (emv != null) {
                        applicationIdentifier = safe(emv.getApplicationIdentifier());
                        applicationLabel = safe(emv.getApplicationLabel());
                        cryptoName = safe(emv.getCryptogram());
                    }

                    // Status & signature
                    status = saleResponse.getTransactionStatus() != null
                            ? safe(GetTransactionStatus(saleResponse.getTransactionStatus()))
                            : "";
                    signatureRequired = String.valueOf(saleResponse.isSignatureRequired());
                }

                // Populate response object (all values guaranteed non-null).
                checkOutResponse.setAccountNumber(accountNumber);
                checkOutResponse.setApplicationIdentifier(applicationIdentifier);
                checkOutResponse.setApplicationLabel(applicationLabel);
                checkOutResponse.setCryptoName(cryptoName);
                checkOutResponse.setApprovalNumber(approvalNumber);
                checkOutResponse.setCardType(cardType);
                checkOutResponse.setCardTransactionEntry(entryMode);
                checkOutResponse.setAmount(amount);
                checkOutResponse.setHostCode(hostCode);
                checkOutResponse.setTicket(ticketNumber);
                checkOutResponse.setHostMessage(hostMessage);
                checkOutResponse.setTransactionDate(transactionDate);
                checkOutResponse.setTransactionId(sequenceNumber);
                checkOutResponse.setStatus(status);
                checkOutResponse.setSignatureRequired(signatureRequired);
                checkOutResponse.setBin(bin);

                String saleJsonData = new Gson().toJson(checkOutResponse);
                log("SaleJsonData", saleJsonData);
                sendStatus(STATUS_COMPLETED,
                        new Gson().fromJson(saleJsonData, new TypeToken<HashMap<String, String>>() {
                        }.getType()));
                cleanupAfterTransaction();
            } catch (Exception e) {
                log("onSaleRequestCompleted : Exception ", safe(e.getMessage()));
                e.printStackTrace();
            }
        }

        private String safe(String value) {
            return (value == null || value.isBlank()) ? "" : value.trim();
        }

        private String GetTransactionStatus(TransactionStatus transactionStatus) {
            String status = BurtonTransactionStatus.Pending.toString();
            switch (transactionStatus) {
                case Approved:
                case PartiallyApproved:
                case ApprovedByMerchant:
                case ApprovedExceptCashback:
                    status = BurtonTransactionStatus.Success.toString();
                    break;
                case Voided:
                    status = BurtonTransactionStatus.Void.toString();
                    break;
                case CommunicationError:
                case HostError:
                case CallIssuer:
                    status = BurtonTransactionStatus.Error.toString();
                    break;
                case Declined:
                    status = BurtonTransactionStatus.Declined.toString();
                    break;
                case NeedsToBeReversed:
                    status = BurtonTransactionStatus.Chargeback.toString();
                    break;
                case Unknown:
                    status = BurtonTransactionStatus.Unknown.toString();
                    break;
            }
            return status;
        }

        @Override
        public void onSaleRequestError(Exception e) {
            log("Sale", "Error: " + e.getMessage());
            mainHandler.post(new Runnable() {
                @Override
                public void run() {
                    showMessage("Sale Error", e.getMessage(), true);
                }
            });
        }
    };

    private final DeviceInteractionListener deviceInteractionListener = new DeviceInteractionListener() {
        @Override
        public void onAmountConfirmation(AmountConfirmationType t, BigDecimal amt, ConfirmAmountListener l) {
            l.confirmAmount(true);
        }

        @Override
        public void onChoiceSelections(String[] choices, SelectionType type, SelectChoiceListener listener) {
            mainHandler.post(() -> {
                showChoiceDialog("Select Choice", choices, listener);
            });
        }

        @Override
        public void onNumericInput(NumericInputType type, NumericInputListener listener) {
        }

        @Override
        public void onSelectApplication(String[] apps, SelectChoiceListener listener) {
            mainHandler.post(() -> {
                showChoiceDialog("Select Application", apps, listener);
            });
        }

        @Override
        public void onRemoveCard() {
            mainHandler.post(() -> {
                showStatusMessage("Please remove card.");
            });
        }

        @Override
        public void onCardRemoved() {
            mainHandler.post(() -> {
                showStatusMessage("Card removed.");
            });
        }

        @Override
        public void onPromptUserForCard(String prompt) {
            mainHandler.post(() -> {
                showStatusMessage(prompt);
            });
        }

        @Override
        public void onPromptUserForCard(String prompt, DisplayTextIdentifiers id) {
            mainHandler.post(() -> {
                showStatusMessage(mapDisplayIdentifier(id));
            });
        }

        @Override
        public void onWait(String message) {
            mainHandler.post(() -> {
                showStatusMessage(message);
            });
        }

        @Override
        public void onDisplayText(String text) {
            mainHandler.post(() -> {
                showStatusMessage(text);
            });
        }

        @Override
        public void onDisplayText(String text, DisplayTextIdentifiers id) {
            mainHandler.post(() -> {
                showStatusMessage(mapDisplayIdentifier(id));
            });
        }

        @Override
        public void onCardRemoveError(Exception exception) {
            mainHandler.post(() -> {
                showStatusMessage("Remove card error: " + exception.getMessage());
            });
        }
    };

    // UI helpers -----------------------------------------------------------------

    private void showChoiceDialog(String title, String[] options, DeviceInteractionListener.SelectChoiceListener listener) {
        Activity act = validActivity();
        if (act == null) return;
        act.runOnUiThread(new Runnable() {
            @Override
            public void run() {
                new AlertDialog.Builder(act)
                        .setTitle(title)
                        .setItems(options, (d, w) -> listener.selectChoice(w))
                        .setCancelable(false)
                        .show();
            }
        });

    }

    private void showStatusMessage(String message) {
        Activity act = validActivity();
        if (act == null) return;
        act.runOnUiThread(new Runnable() {
            @Override
            public void run() {
                if (statusDialog == null) {
                    statusDialog = new AlertDialog.Builder(act)
                            .setTitle("Transaction Status")
                            .setMessage(message)
                            .setPositiveButton("Cancel", (d, w) -> cancelTransaction())
                            .setCancelable(false)
                            .create();
                    statusDialog.show();
                } else {
                    if (!statusDialog.isShowing()) statusDialog.show();
                    statusDialog.setMessage(message);
                }
            }
        });
    }

    private void showMessage(String title, String message, boolean timeoutOnClose) {
        Activity act = validActivity();
        if (act == null) return;
        new AlertDialog.Builder(act)
                .setTitle(title)
                .setMessage(message)
                .setPositiveButton("OK", (d, w) -> {
                    if (timeoutOnClose) {
                        finishWithTimeout();
                        cleanupAfterTransaction();
                    }
                })
                .setCancelable(false)
                .show();
    }

    private void dismissStatusDialog() {
        if (statusDialog != null && statusDialog.isShowing()) {
            Activity act = activityRef.get();
            if (act != null && !act.isFinishing()) {
                statusDialog.dismiss();
            }
        }
        statusDialog = null;
    }

    // Result payload -------------------------------------------------------------

    private HashMap<String, String> buildResultPayload(SaleResponse r) {
        HashMap<String, String> map = new HashMap<>();
        if (r == null) return map;

        map.put("ticket", ticketNumber);
        map.put("reference", referenceNumber);
        map.put("status", mapTransactionStatus(r.getTransactionStatus()));

        BigDecimal approved = r.getApprovedAmount();
        map.put("amount", approved != null ? approved.toString() : amount);

        if (r.getCard() != null) {
            map.put("CardType", safe(r.getCard().getCardLogo()));
            map.put("EntryMode", r.getCard().getEntryMode() != null ? r.getCard().getEntryMode().name() : "");
            map.put("Last4", extractLast4(r.getCard().getMaskedAccountNumber()));
            map.put("Bin", safe(r.getCard().getBinValue()));
        }

        if (r.getEmv() != null) {
            map.put("ApplicationIdentifier", safe(r.getEmv().getApplicationIdentifier()));
            map.put("ApplicationLabel", safe(r.getEmv().getApplicationLabel()));
            map.put("Cryptogram", safe(r.getEmv().getCryptogram()));
        }

        HostResponseData host = r.getHost();
        if (host != null) {
            map.put("TransactionId", safe(host.getTransactionID()));
            map.put("HostCode", safe(host.getHostResponseCode(), host.getExpressResponseCode()));
            map.put("HostMessage", safe(host.getHostResponseMessage(), host.getExpressResponseMessage()));
            map.put("ApprovalNumber", safe(host.getApprovalNumber()));
        }

        map.put("SignatureRequired", String.valueOf(r.isSignatureRequired()));

        String date = new SimpleDateFormat("yyyy-MM-dd HH:mm:ss", Locale.US)
                .format(r.getTransactionDateTime());
        map.put("transactionDate", date);

        return map;
    }

    private String extractLast4(String masked) {
        if (masked == null || masked.length() < 4) return "";
        return masked.substring(masked.length() - 4);
    }

    private String safe(String primary) {
        return primary == null ? "" : primary;
    }

    private String safe(String primary, String fallback) {
        return (primary != null && !primary.isBlank()) ? primary : safe(fallback);
    }

    // Mapping helpers ------------------------------------------------------------

    private String mapStatus(VtpStatus v) {
        switch (v) {
            case GettingCardInput:
                return "Present card.";
            case GettingCardInputSwipe:
                return "Swipe card.";
            case GettingCardInputTapInsertSwipe:
                return "Tap / Insert / Swipe.";
            case ProcessingCardInput:
                return "Reading card.";
            case RemoveCard:
                return "Remove card.";
            case CardRemoved:
                return "Card removed.";
            case Finalizing:
                return "Finalizing...";
            case TransactionProcessing:
                return "Processing...";
            case ChipReadFailed:
                return "Chip read failed. Retry.";
            case SwipeReadFailed:
                return "Swipe failed. Retry.";
            case FailedToRetrieveCardData:
                return "Card data unreadable.";
            case CardDataRetrievalTimeOut:
                return "Card read timeout.";
            default:
                return v.name();
        }
    }

    private String mapDisplayIdentifier(DisplayTextIdentifiers d) {
        switch (d) {
            case InsertSwipeCard:
                return "Insert or swipe card.";
            case InsertSwipeTapCard:
                return "Tap, insert, or swipe your card.";
            case SwipeTapCard:
                return "Tap or swipe your card.";
            case SwipeCard:
                return "Swipe your card.";
            case ReTapCard:
                return "Retap your card.";
            case PleaseWait:
                return "Please wait...";
            case UseChipReader:
                return "Use chip reader.";
            case DoNotRemoveCard:
                return "Do not remove card.";
            case TransactionCancelled:
                return "Transaction canceled.";
            default:
                return d.name();
        }
    }

    private String mapTransactionStatus(TransactionStatus t) {
        switch (t) {
            case Approved:
            case PartiallyApproved:
            case ApprovedByMerchant:
            case ApprovedExceptCashback:
                return BurtonTransactionStatus.Success.toString();
            case Voided:
                return BurtonTransactionStatus.Void.toString();
            case Declined:
                return BurtonTransactionStatus.Declined.toString();
            case CommunicationError:
            case HostError:
            case CallIssuer:
                return BurtonTransactionStatus.Error.toString();
            case NeedsToBeReversed:
                return BurtonTransactionStatus.Chargeback.toString();
            case Unknown:
                return BurtonTransactionStatus.Unknown.toString();
            default:
                return BurtonTransactionStatus.Pending.toString();
        }
    }

    private void finishWithTimeout(String title, String message, boolean timeOutClose) {
        dismissStatusDialog();
        sendStatus(STATUS_TIMEOUT, null);
        resetTransactionFields();
        isTransactionActive = false;
        transition(State.Idle);
        showMessage(title, message, timeOutClose);
    }
    // State / cleanup ------------------------------------------------------------

    private void finishWithTimeout() {
        dismissStatusDialog();
        sendStatus(STATUS_TIMEOUT, null);
        resetTransactionFields();
        isTransactionActive = false;
        transition(State.Idle);
    }

    private void resetTransactionFields() {
        amount = "";
        ticketNumber = "";
        referenceNumber = "";
    }

    private void transition(State next) {
        log("State", state + " -> " + next);
        state = next;
    }

    private Activity validActivity() {
        Activity act = activityRef.get();
        if (act == null) {
            log("Activity is null", "TRUE");
            return null;
        }
        if (act.isFinishing() || (Build.VERSION.SDK_INT >= 17 && act.isDestroyed())) return null;
        return act;
    }

    private void sendStatus(String status, @Nullable HashMap<String, String> data) {
        if (callback != null) {
            callback.OnSendStatus(status, data);
        }
    }

    private void log(String tag, String msg) {
        Log.d(tag, msg);
        if (callback != null) {
            callback.log(tag, msg);
        }
    }

    // Utility --------------------------------------------------------------------

    public static String generateRandomTicketNumber() {
        int length = random.nextInt(16) + 1;
        StringBuilder b = new StringBuilder();
        for (int i = 0; i < length; i++) b.append(random.nextInt(10));
        return b.toString();
    }
}