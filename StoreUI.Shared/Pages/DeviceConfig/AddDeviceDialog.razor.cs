using Microsoft.AspNetCore.Components;
using MudBlazor;
using Nextended.Core.Extensions;
using StoreApi;
using StoreInterface.Enums;
using StoresUI.Shared.Extensions;
using StoresUI.Shared.Models.DeviceConfig;
using StoresUI.Shared.Resources;
using StoreUI.Pages.Interfaces;
using static StoresUI.Shared.Utils.AppConstants;

namespace StoreUI.Pages.Pages.DeviceConfig;

/// <summary>
/// Represents the current state of the device configuration dialog flow.
/// </summary>
enum PageState
{
    /// <summary>
    /// The dialog is loading data or performing an asynchronous operation.
    /// </summary>
    Loading,
    
    /// <summary>
    /// The user is selecting or configuring a USB device.
    /// </summary>
    AddUsbDevice,
    
    /// <summary>
    /// The dialog is actively scanning for Bluetooth Low Energy devices.
    /// </summary>
    ScanningBleDevices,
    
    /// <summary>
    /// The user is selecting or configuring a Bluetooth device.
    /// </summary>
    AddBluetoothDevice,
    
    /// <summary>
    /// The user is choosing the connection method (USB, Bluetooth, etc.).
    /// </summary>
    ChooseConnectionMethod,
}

/// <summary>
/// A Blazor dialog component for adding and configuring new devices (receipt printers and card readers).
/// 
/// This component manages the complete device setup workflow including:
/// - Connection method selection (USB or Bluetooth)
/// - Device discovery and enumeration
/// - Device selection and configuration
/// - Persistence of device configuration to the server
/// 
/// The component handles both USB and Bluetooth Low Energy (BLE) devices, with specialized
/// scanning and discovery logic based on the device type and connection method.
/// </summary>
/// <remarks>
/// The component uses a state machine pattern with the <see cref="PageState"/> enum to manage
/// the multi-step dialog flow. It also subscribes to device change events from injected services
/// and properly disposes of these subscriptions when the component is destroyed.
/// </remarks>
public partial class AddDeviceDialog: MudComponentBase, IDisposable
{
    /// <summary>
    /// The current page state controlling which UI should be displayed.
    /// </summary>
    private PageState _pageState = PageState.ChooseConnectionMethod;

    /// <summary>
    /// The previous page state used for handling cancellation and navigation within the dialog flow.
    /// </summary>
    private PageState _previousPageState = PageState.ChooseConnectionMethod;

    /// <summary>
    /// The collection of currently available USB devices matching the selected device type.
    /// </summary>
    private List<Device> UsbDevices { get; set; } = [];

    /// <summary>
    /// The device being configured through this dialog. This parameter is passed from the parent component.
    /// </summary>
    [Parameter] public Device Device { get; set; } = new();

    /// <summary>
    /// The current device configuration loaded from persistent storage, containing all configured devices.
    /// </summary>
    private DeviceConfiguration Config { get; set; } = new();

    /// <summary>
    /// A message displayed to the user during loading or scanning operations.
    /// </summary>
    public string LoadingMessage { get; set; } = string.Empty;

    /// <summary>
    /// Inject Mud Service responsible for displaying snackbar notifications to the user.
    /// </summary>
    [Inject] public ISnackbar? SnackbarService { get; set; }

    /// <summary>
    /// Injected service for managing USB printer device operations and enumeration.
    /// </summary>
    [Inject] public IUsbPrinterService? UsbPrinterService { get; set; }

    /// <summary>
    /// Injected service for managing Bluetooth Low Energy printer device operations and scanning.
    /// </summary>
    [Inject] public IBlePrinterService? BlePrinterService { get; set; }

    /// <summary>
    /// Injected service for managing card reader device discovery, connection, and operations.
    /// </summary>
    [Inject] public ICardReaderService? CardReaderService { get; set; }

    /// <summary>
    /// The title text displayed at the top of the dialog, updated as the user progresses through the configuration steps.
    /// </summary>
    private string _dialogTitle = Titles.ChooseConnectionMethod;

    /// <summary>
    /// The collection of discovered Bluetooth Low Energy devices or card readers.
    /// </summary>
    private List<Device> BluetoothDevices { get; set; } = [];

    /// <summary>
    /// The MudDialogInstance cascaded from the parent dialog, used to control dialog actions (e.g., cancel/close).
    /// </summary>
    [CascadingParameter] MudDialogInstance? MudDialog { get; set; }

    /// <summary>
    /// The list of available connection methods that users can select from.
    /// </summary>
    public List<ConnectionMethod> AvailableConnectionMethods { get; set; } =
    [
        ConnectionMethod.Bluetooth,
        ConnectionMethod.Usb,
        //ConnectionMethod.Wifi,
    ];

    /// <summary>
    /// Releases all resources and unsubscribes from service events.
    /// Ensures that event handlers registered during initialization are properly cleaned up
    /// to prevent memory leaks and unexpected behavior.
    /// </summary>
    public void Dispose()
    {
        if (Device.Type == DeviceType.ReceiptPrinter)
        {
            if (BlePrinterService is not null)
            {
                BlePrinterService.OnBleDeviceChanged -= OnBleDeviceChanged;
                BlePrinterService.OnScanStateChanged -= OnScanStateChanged;
                BlePrinterService.OnPermissionDenied -= OnPermissionDenied;
            }
        }

        if (Device.Type == DeviceType.CardReader)
        {
            if (CardReaderService is not null)
            {
                CardReaderService.OnScanStateChanged -= OnScanStateChanged;
                CardReaderService.OnPermissionDenied -= OnPermissionDenied;
                CardReaderService.OnDeviceDiscovered -= OnCardReaderDiscovered;
            }
        }

        if (UsbPrinterService is not null)
        {
            UsbPrinterService.OnUsbDeviceChanged -= OnUsbDeviceChanged;
        }
    }

    /// <summary>
    /// Handles the user canceling the current operation and returns to the previous page state.
    /// </summary>
    private void OnCancel()
    {
        _pageState = _previousPageState;
    }

    /// <summary>
    /// Fetches discovered BLE printer devices from the printer service.
    /// If devices are already cached, updates the local collection. Otherwise, initiates a new scan.
    /// </summary>
    private void FetchBleDevices()
    {
        var discoveredBleDevices = BlePrinterService?.DiscoveredBleDevices;
        if (discoveredBleDevices != null && discoveredBleDevices.Any())
        {
            BluetoothDevices.Clear();
            BluetoothDevices.AddRange(discoveredBleDevices);
            _ = InvokeAsync(StateHasChanged);
        }
        else
        {
            BlePrinterService?.StartScan(askPermission: true);
        }
    }

    /// <summary>
    /// Fetches discovered card reader devices from the card reader service.
    /// If devices are already cached, updates the local collection. Otherwise, initiates a new scan.
    /// </summary>
    private void FetchCardReaders()
    {
        var discoveredCardReaders = CardReaderService?.DiscoveredCardReaders;
        if (discoveredCardReaders != null && discoveredCardReaders.Any())
        {
            BluetoothDevices.Clear();
            BluetoothDevices.AddRange(discoveredCardReaders);
        }
        else
        {
            CardReaderService?.StartScan(askPermission: true);
        }
    }

    /// <summary>
    /// Fetches the list of attached USB devices from the printer service and filters them by the current device type.
    /// Triggers a UI update after populating the local collection.
    /// </summary>
    private void FetchUsbDevices()
    {
        var attachedUsbDevices = UsbPrinterService?.AttachedUsbDevices;
        UsbDevices.Clear();
        var filteredDevices = attachedUsbDevices?.Where(aud => aud.Type == Device.Type);
        UsbDevices.AddRange(filteredDevices ?? []);
        _ = InvokeAsync(StateHasChanged);
    }

    /// <summary>
    /// Initializes the component and registers event handlers for device change notifications.
    /// Loads the current device configuration from persistent storage asynchronously.
    /// </summary>
    protected override void OnInitialized()
    {
        base.OnInitialized();
        if (Device.Type == DeviceType.ReceiptPrinter)
        {
            if (BlePrinterService is not null)
            {
                BlePrinterService.OnBleDeviceChanged += OnBleDeviceChanged;
                BlePrinterService.OnScanStateChanged += OnScanStateChanged;
                BlePrinterService.OnPermissionDenied += OnPermissionDenied;
            }
        }

        if (Device.Type == DeviceType.CardReader)
        {
            if (CardReaderService is not null)
            {
                CardReaderService.OnScanStateChanged += OnScanStateChanged;
                CardReaderService.OnPermissionDenied += OnPermissionDenied;
                CardReaderService.OnDeviceDiscovered += OnCardReaderDiscovered;
            }
        }

        if (UsbPrinterService is not null)
        {
            UsbPrinterService.OnUsbDeviceChanged += OnUsbDeviceChanged;
        }

        _ = FetchDeviceConfigurations();
    }

    /// <summary>
    /// Asynchronously retrieves the current device configuration from the server and populates the <see cref="Config"/> property.
    /// Logs any errors encountered during the fetch operation to the console.
    /// </summary>
    private async Task FetchDeviceConfigurations()
    {
        try
        {
            var configuredDeviceResponseWrapper = await TerminalData.DataApi
                .TerminalConfigGet<DeviceConfiguration>(TerminalConfigKeys.DeviceConfig);

            if (configuredDeviceResponseWrapper is { Data: not null, IsSuccess: true })
            {
                Config = configuredDeviceResponseWrapper.Data;
            }
        }
        catch (Exception ex)
        {
            Console.WriteLine($"Error while fetching device configs: {ex.Message}");
        }
    }

    /// <summary>
    /// Initializes the device selection flow based on the selected connection method.
    /// Updates the page state and fetches appropriate devices for the selected method.
    /// </summary>
    private void InitializeDeviceSelectionFlow()
    {
        switch (Device.ConnectionMethod)
        {
            case ConnectionMethod.Usb:
                _pageState = PageState.AddUsbDevice;
                FetchUsbDevices();
                break;
            case ConnectionMethod.Bluetooth:
                _pageState = PageState.AddBluetoothDevice;
                var (isScanning, fetchDevices) = Device.Type switch
                {
                    DeviceType.CardReader => (CardReaderService?.IsScanning == true, FetchCardReaders),
                    DeviceType.ReceiptPrinter => (BlePrinterService?.IsScanning == true, FetchBleDevices),
                    _ => (false, (Action)(() => { })),
                };

                if (isScanning)
                {
                    OnScanStateChanged(this, new BleScanStateEventArgs(true));
                }
                else
                {
                    fetchDevices();
                }
                break;
        }
    }

    /// <summary>
    /// Initiates a new device scan for the current device type.
    /// Starts BLE scanning for receipt printers or card reader scanning as appropriate.
    /// </summary>
    private void OnScanForNew()
    {
        if (Device.Type == DeviceType.ReceiptPrinter)
        {
            BlePrinterService?.StartScan(askPermission: true);
        }

        if (Device.Type == DeviceType.CardReader)
        {
            CardReaderService?.StartScan(askPermission: true);
        }
    }

    /// <summary>
    /// Handles the selection of a USB device and persists the device configuration to the server.
    /// Copies relevant device properties (name, default status, vendor ID, product ID) to the dialog's device.
    /// </summary>
    /// <param name="usbDevice">The USB device selected by the user.</param>
    private void OnUsbDeviceSelected(Device usbDevice)
    {
        Device.Name = usbDevice.Name;
        Device.Default = usbDevice.Default;
        Device.VendorId = usbDevice.VendorId;
        Device.ProductId = usbDevice.ProductId;

        _ = PersistDeviceOnServer();
    }

    /// <summary>
    /// Handles the selection of a Bluetooth device and persists the device configuration to the server.
    /// Copies relevant device properties (name, default status, Bluetooth address) to the dialog's device.
    /// </summary>
    /// <param name="bleDevice">The Bluetooth device selected by the user.</param>
    private void OnBleDeviceSelected(Device bleDevice)
    {
        Device.Name = bleDevice.Name;
        Device.Default = bleDevice.Default;
        Device.Address = bleDevice.Address;

        _ = PersistDeviceOnServer();
    }

    /// <summary>
    /// Asynchronously saves the configured device to the server and closes the dialog on success.
    /// Adds the device to the current configuration, persists it via the API, and closes the dialog if successful.
    /// Logs any errors encountered during the persistence operation to the console.
    /// </summary>
    private async Task PersistDeviceOnServer()
    {
        if (Config.Devices.Any(d => d.Name == Device.Name && d.ConnectionMethod == Device.ConnectionMethod))
        {
            ShowSnackbarMessage(Messages.UnableToAdd, Severity.Error);
            return;
        }
        Config.Devices.Add(Device);
        try
        {
            var configuredDeviceResponseWrapper = await TerminalData.DataApi
                .TerminalConfigSave(Config, TerminalConfigKeys.DeviceConfig);

            if (configuredDeviceResponseWrapper is { IsSuccess: true })
            {
                MudDialog?.Close();
            }
        }
        catch (Exception ex)
        {
            Console.WriteLine($"Error while persisting device configs: {ex.Message}");
        }
    }

    /// <summary>
    /// Handles the event raised when required permissions are denied by the user.
    /// Currently a placeholder implementation for future permission denial handling.
    /// </summary>
    /// <param name="sender">The event source.</param>
    /// <param name="e">Event arguments (unused).</param>
    private void OnPermissionDenied(object? sender, EventArgs e)
    {

    }

    /// <summary>
    /// Handles scan state changes from Bluetooth device scanning services.
    /// Updates the page state to show or hide the scanning state based on the scan progress.
    /// </summary>
    /// <param name="sender">The event source.</param>
    /// <param name="e">Event arguments containing the new scanning state.</param>
    private void OnScanStateChanged(object? sender, BleScanStateEventArgs e)
    {
        if (e.IsScanning)
        {
            _previousPageState = _pageState;
            _pageState = PageState.ScanningBleDevices;
            BluetoothDevices.Clear();
        }
        else
        {
            if (_pageState == PageState.ScanningBleDevices)
            {
                _pageState = _previousPageState;
            }
        }
        _ = InvokeAsync(StateHasChanged);
    }

    /// <summary>
    /// Handles BLE device discovery events and updates the local Bluetooth device collection.
    /// </summary>
    /// <param name="sender">The event source.</param>
    /// <param name="e">Event arguments containing the changed BLE device information.</param>
    private void OnBleDeviceChanged(object? sender, BleDeviceChangedEventArgs e)
    {
        FetchBleDevices();
    }

    /// <summary>
    /// Handles USB device attachment/detachment events and updates the local USB device collection.
    /// </summary>
    /// <param name="sender">The event source.</param>
    /// <param name="e">Event arguments containing the changed USB device information.</param>
    private void OnUsbDeviceChanged(object? sender, UsbDeviceChangedEventArgs e)
    {
        FetchUsbDevices();
    }

    /// <summary>
    /// Handles card reader device discovery events and updates the local Bluetooth device collection with discovered card readers.
    /// Triggers a UI update after populating the list.
    /// </summary>
    /// <param name="sender">The event source.</param>
    /// <param name="cardReaders">The list of discovered card reader devices.</param>
    private void OnCardReaderDiscovered(object? sender, List<Device> cardReaders)
    {
        if (cardReaders != null && cardReaders.Count != 0)
        {
            BluetoothDevices.Clear();
            BluetoothDevices.AddRange(cardReaders);
        }
        _ = InvokeAsync(StateHasChanged);
    }

    /// <summary>
    /// Handles the user's connection method selection and initializes the appropriate device selection flow.
    /// Updates the dialog title to reflect the selected method and begins device enumeration.
    /// </summary>
    /// <param name="connectionMethod">The connection method selected by the user.</param>
    private void OnConnectionMethodSelected(ConnectionMethod connectionMethod)
    {
        Device.ConnectionMethod = connectionMethod;
        _dialogTitle = Titles.ChooseDevice.FormatWith(connectionMethod.GetResourceText());

        InitializeDeviceSelectionFlow();
    }

    /// <summary>
    /// Returns the appropriate UI icon for the specified connection method.
    /// Maps connection methods to their corresponding Material Design icon identifiers.
    /// </summary>
    /// <param name="connectionMethod">The connection method for which to retrieve the icon.</param>
    /// <returns>A string identifier representing the MudBlazor/Material Design icon for the connection method.</returns>
    private static string GetConnectionMethodIcon(ConnectionMethod connectionMethod) => connectionMethod switch
    {
        ConnectionMethod.Bluetooth => AppIcons.Outlined.Bluetooth,
        ConnectionMethod.Usb => AppIcons.Outlined.Usb,
        _ => AppIcons.Outlined.Wifi,
    };

    /// <summary>
    /// Displays a snackbar message to the user with customizable content, icon, severity level, and position.
    /// </summary>
    /// <param name="message">The text message to display in the snackbar.</param>
    /// <param name="severity">The severity level of the message, controlling the visual styling (e.g., Success, Error, Warning, Info).</param>
    /// <param name="positionClass">The CSS position class that determines where the snackbar appears on the screen.
    /// Defaults to <see cref="Defaults.Classes.Position.BottomCenter"/>.</param>
    /// <remarks>
    /// This method clears any previously displayed snackbar before showing the new message.
    /// If the <see cref="SnackbarService"/> is not available, the method returns without displaying a message.
    /// </remarks>
    protected void ShowSnackbarMessage(string message, Severity severity, string positionClass = Defaults.Classes.Position.BottomCenter)
    {
        if (SnackbarService is null) return;

        SnackbarService.Clear();
        SnackbarService.Configuration.PositionClass = positionClass;
        SnackbarService.Add(message, severity);
    }
}