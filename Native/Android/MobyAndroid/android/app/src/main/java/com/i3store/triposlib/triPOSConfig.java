package com.i3store.triposlib;

import com.vantiv.triposmobilesdk.ApplicationConfiguration;
import com.vantiv.triposmobilesdk.Configuration;
import com.vantiv.triposmobilesdk.DeviceConfiguration;
import com.vantiv.triposmobilesdk.HostConfiguration;
import com.vantiv.triposmobilesdk.StoreAndForwardConfiguration;
import com.vantiv.triposmobilesdk.TransactionConfiguration;
import com.vantiv.triposmobilesdk.enums.AddressVerificationCondition;
import com.vantiv.triposmobilesdk.enums.AidPreference;
import com.vantiv.triposmobilesdk.enums.ApplicationMode;
import com.vantiv.triposmobilesdk.enums.CurrencyCode;
import com.vantiv.triposmobilesdk.enums.DeviceType;
import com.vantiv.triposmobilesdk.enums.MarketCode;
import com.vantiv.triposmobilesdk.enums.PaymentProcessor;
import com.vantiv.triposmobilesdk.enums.TerminalType;
import com.vantiv.triposmobilesdk.enums.TransactionStoringMode;
import com.vantiv.triposmobilesdk.express.Application;
import com.vantiv.triposmobilesdk.express.Credentials;

import java.math.BigDecimal;

import javax.annotation.Nullable;

public class triPOSConfig
{

    private triPOSConfig()
    {
    }

    private static Configuration sharedConfig = null;

    private static Credentials credentials = null;

    private static Application app = null;

    private static DeviceConfiguration deviceConfig = null;

    private static TransactionConfiguration transactionConfig = null;

    private static StoreAndForwardConfiguration storeAndForwardConfiguration = null;


    public static  String AccountId = "";
    public static  String ApplicationId = "";
    public static  String AcceptorId = "";
    public static  String Token = "";
    public static  String ApplicationName = "i3Store";
    public static  String Version = "1.0.0.0";
    public static  String TerminalId = "";
    public static  String Identifier = "";

    public static Configuration getSharedConfig(@Nullable DeviceType deviceType)
    {
        if (sharedConfig == null)
        {
            sharedConfig = new Configuration();
            setupApplicationConfiguration();
            setupHostConfiguration();
            setupDeviceConfiguration(deviceType);
            setupTransactionConfiguration();
            setupStoreAndForwardConfiguration();
        }
        return sharedConfig;
    }

    private static void setupApplicationConfiguration()
    {
        ApplicationConfiguration appConfig = new ApplicationConfiguration();
        appConfig.setMarketCode(MarketCode.Retail);
        appConfig.setIdlePrompt(ApplicationName);
        appConfig.setApplicationMode(ApplicationMode.TestCertification);
        sharedConfig.setApplicationConfiguration(appConfig);
    }

    private static void setupHostConfiguration()
    {
        HostConfiguration hostConfig = new HostConfiguration();
        credentials = new Credentials(AccountId, Token, AcceptorId);
        hostConfig.setAcceptorId(credentials.getAcceptorID());
        hostConfig.setAccountId(credentials.getAccountID());
        hostConfig.setAccountToken(credentials.getAccountToken());
        hostConfig.setPaymentProcessor(PaymentProcessor.Worldpay);
        // Application config
        app = new Application(ApplicationId, ApplicationName, Version);
        hostConfig.setApplicationId(app.getApplicationID());
        hostConfig.setApplicationName(app.getApplicationName());
        hostConfig.setApplicationVersion(app.getApplicationVersion());
        hostConfig.setHostRequestTimeout(75);
      //  hostConfig.setVaultId("174");
        sharedConfig.setHostConfiguration(hostConfig);
    }

    private static void setupDeviceConfiguration(DeviceType deviceType)
    {
        if(deviceType == null){
            deviceType = DeviceType.IngenicoRuaBluetooth;
        }
        deviceConfig = new DeviceConfiguration();
        deviceConfig.setContactlessAllowed(true);
        deviceConfig.setDeviceType(deviceType);
        deviceConfig.setKeyedEntryAllowed(false);
        deviceConfig.setTerminalId(TerminalId);
        deviceConfig.setTerminalType(TerminalType.Mobile);
        deviceConfig.setContactlessDetectionTime(new BigDecimal(2.5));
        deviceConfig.setHeartbeatEnabled(true);
        deviceConfig.setSleepTimeoutSeconds(new BigDecimal(3600));
        deviceConfig.setIdentifier(Identifier);
        sharedConfig.setDeviceConfiguration(deviceConfig);
    }

    private static void setupTransactionConfiguration()
    {
        transactionConfig = new TransactionConfiguration();
        transactionConfig.setCurrencyCode(CurrencyCode.USD);
        transactionConfig.setAddressVerificationCondition(AddressVerificationCondition.Never);
        transactionConfig.setConvenienceFeeConfirmationEnabled(false);
        transactionConfig.setEmvAllowed(true);
        transactionConfig.setTipAllowed(false);
        transactionConfig.setTipEntryAllowed(false);
        transactionConfig.setDebitAllowed(true);
        transactionConfig.setCashbackAllowed(false);
        transactionConfig.setCashbackEntryAllowed(false);
        transactionConfig.setGiftCardAllowed(false);
        transactionConfig.setQuickChipAllowed(true);
        transactionConfig.setPreReadQuickChipPlaceHolderAmount(BigDecimal.ONE);
        transactionConfig.setHealthcareSupported(false);
        transactionConfig.setDynamicCurrencyConversionEnabled(true);
        transactionConfig.setCustomAidSelectionEnabled(false);
        transactionConfig.setDuplicateTransactionsAllowed(true);
        transactionConfig.setEbtCashBenefitsAllowed(false);
        transactionConfig.setAidPreference(AidPreference.Global);
        transactionConfig.setEbtFoodStampsAllowed(false);
        transactionConfig.setShouldConfirmSurchargeAmount(false);
        transactionConfig.setPartialApprovalAllowed(false);
        transactionConfig.setConvenienceFeeConfirmationEnabled(false);
        sharedConfig.setTransactionConfiguration(transactionConfig);
    }

    private static void setupStoreAndForwardConfiguration()
    {
        storeAndForwardConfiguration = new StoreAndForwardConfiguration();
        storeAndForwardConfiguration.setNumberOfDaysToRetainProcessedTransactions(1);
        storeAndForwardConfiguration.setShouldTransactionsBeAutomaticallyForwarded(true);
        storeAndForwardConfiguration.setStoringTransactionsAllowed(false);
        storeAndForwardConfiguration.setTransactionAmountLimit(200);
        storeAndForwardConfiguration.setUnprocessedTotalAmountLimit(500);
        storeAndForwardConfiguration.setTransactionStoringMode(TransactionStoringMode.Disabled);
        sharedConfig.setStoreAndForwardConfiguration(storeAndForwardConfiguration);
    }

    public static void clearConfig()
    {
        sharedConfig = null;
        credentials = null;
        app = null;
        deviceConfig = null;
    }


    public static Application getApp()
    {
        return app;
    }
}
