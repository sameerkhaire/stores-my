using Microsoft.AspNetCore.Components;
using MudBlazor;
using Nextended.Core.Extensions;
using StoreApi;
using StoreInterface.Enums;
using StoreInterface.Models.Tenant;
using StoresUI.Shared.Models.DeviceConfig;
using StoresUI.Shared.Resources;
using StoreUI.Pages.Interfaces;
using StoreUI.Pages.Pages.Base;
using static StoresUI.Shared.Utils.AppConstants;

namespace StoreUI.Pages.Pages.DeviceConfig;

/// <summary>
/// Page component responsible for displaying and managing device configuration
/// such as receipt printers and card readers.
/// </summary>
/// <remarks>
/// This page is an authenticated page (inherits from <see cref="AuthPageBase"/>)
/// and initializes sample device lists on component initialization. Methods are
/// provided to simulate connecting and disconnecting devices and placeholders
/// exist for adding new devices.
/// </remarks>
public partial class DeviceConfigPage : AuthPageBase, IDisposable
{   
    /// <summary>
    /// Gets or sets the list of available printers configured for the store/terminal.
    /// </summary>
    /// <remarks>
    /// Each entry represents a discovered or configured printer device with its
    /// connection method, type and current connection state.
    /// </remarks>
    private List<Device> Printers { get; set; } = new();

    /// <summary>
    /// Gets or sets the list of available card readers configured for the store/terminal.
    /// </summary>
    /// <remarks>
    /// Each <see cref="Device"/> in this list represents a physical card reader
    /// (Bluetooth, USB, etc.) and contains its connection state.
    /// </remarks>
    private List<Device> CardReaders { get; set; } = new();
    
    /// <summary>
    /// Gets or sets the current device configuration containing all configured devices.
    /// </summary>
    private DeviceConfiguration Config { get; set; } = new();

    /// <summary>
    /// Gets or sets the message displayed when no devices are configured.
    /// The message varies based on which device types are missing.
    /// </summary>
    public string NoDeviceMessage { get; set; } = string.Empty;

    /// <summary>
    /// Gets or sets the TriPOS merchant configuration fetched from the server.
    /// </summary>
    private TenantMerchantTriPosResponse? TriPosConfigResponse { get; set; }

    /// <summary>
    /// Defines the set of connection states that restrict connect actions.
    /// Prevents initiating connect operations when devices are already connecting, connected, or disconnecting.
    /// </summary>
    private readonly HashSet<ConnectionState> _restrictConnectActionStates = new()
    {
        ConnectionState.Connected,
        ConnectionState.Connecting,
        ConnectionState.Disconnecting,
    };

    /// <summary>
    /// Initializes the component and subscribes to device service events.
    /// </summary>
    /// <remarks>
    /// This method starts device scanning for BLE printers and card readers,
    /// and establishes event subscriptions for device state changes, pairing requests, and firmware updates.
    /// </remarks>
    protected override void OnInitialized()
    {
        base.OnInitialized();
        if (BlePrinterService is not null)
        {
            BlePrinterService.StartScan();
            BlePrinterService.OnBleDeviceChanged += OnBleDeviceChanged;
            BlePrinterService.OnPrinterStateChanged += OnPrinterStateChanged;
        }

        if (UsbPrinterService is not null)
        {
            UsbPrinterService.OnUsbDeviceChanged += OnUsbDeviceChanged;
            UsbPrinterService.OnPrinterStateChanged += OnPrinterStateChanged;
        }

        if (CardReaderService is not null)
        {
            CardReaderService.StartScan();
            CardReaderService.OnDevicePairing += OnDevicePairing;
            CardReaderService.OnFirmwareUpdate += OnFirmwareUpdate;
            CardReaderService.OnDeviceDiscovered += OnCardReaderDiscovered;
            CardReaderService.OnDeviceConnectionChanged += OnDeviceConnectionChanged;
        }
    }

    /// <summary>
    /// Handles card reader discovery events by refreshing the component state.
    /// </summary>
    /// <param name="sender">The source of the event.</param>
    /// <param name="devices">The list of discovered card reader devices.</param>
    private void OnCardReaderDiscovered(object? sender, List<Device> devices)
    {
        _ = InvokeAsync(StateHasChanged);
    }

    /// <summary>
    /// Handles device connection state changes for card readers.
    /// Updates the device state, manages service references, and notifies the user of connection failures.
    /// </summary>
    /// <param name="sender">The source of the event.</param>
    /// <param name="e">Event arguments containing the device name, connection method, and new connection state.</param>
    /// <remarks>
    /// When a USB card reader connects, this method updates the <see cref="ICardReaderService.ConnectedCardReader"/> 
    /// property to maintain consistency between the configured device and the service's connected device reference.
    /// Failed connection attempts are converted to Disconnected state and a user-facing error message is displayed.
    /// </remarks>
    private void OnDeviceConnectionChanged(object? sender, DeviceConnectionChangedEventArgs e)
    {
        var connectionChangedDevice = CardReaders.FirstOrDefault(c => c.Name == e.Name && c.ConnectionMethod == e.ConnectionMethod);
        if (connectionChangedDevice is not null)
        {
            connectionChangedDevice.State = e.State == ConnectionState.FailedToConnect ? ConnectionState.Disconnected : e.State;
        }

        if (e.State == ConnectionState.FailedToConnect)
        {
            ShowSnackbarMessage(Messages.UnableToConnect, Severity.Error);
        }

        // Since we are fetching the Usb Card Reader device from different source than ICardReaderService,
        // We need to update the ICardReaderService.ConnectedCardReader accordingly.
        if (connectionChangedDevice?.ConnectionMethod == ConnectionMethod.Usb)
        {
            if (CardReaderService is not null)
            {
                if (connectionChangedDevice?.State == ConnectionState.Connected)
                {
                    CardReaderService.ConnectedCardReader = connectionChangedDevice;
                }

                if (connectionChangedDevice?.State == ConnectionState.Disconnecting)
                {
                    CardReaderService.ConnectedCardReader = null;
                }
            }
        }
        MapConfigDevices();
    }

    /// <summary>
    /// Handles card reader pairing requests by displaying a confirmation dialog.
    /// </summary>
    /// <param name="sender">The source of the event.</param>
    /// <param name="deviceName">The name of the device requesting pairing.</param>
    public void OnDevicePairing(object? sender, string deviceName)
    {
        if (string.IsNullOrEmpty(deviceName)) return;
        _ = ShowConfirmPairingDialog(deviceName);
    }

    /// <summary>
    /// Handles firmware update events by displaying a firmware update dialog.
    /// </summary>
    /// <param name="sender">The source of the event.</param>
    /// <param name="e">Event arguments containing the device name and firmware update details.</param>
    public void OnFirmwareUpdate(object? sender, FirmwareUpdateEventArgs e)
    {
        if (string.IsNullOrEmpty(e.DeviceName)) return;
        _ = ShowFirmwareUpdateDialog(e.DeviceName);
    }

    /// <summary>
    /// Unsubscribes from all device service events and performs cleanup.
    /// </summary>
    /// <remarks>
    /// This method removes all event subscriptions established in <see cref="OnInitialized"/>.
    /// It is called when the component is disposed to prevent memory leaks.
    /// </remarks>
    public void Dispose()
    {
        if (BlePrinterService is not null)
        {
            BlePrinterService.OnBleDeviceChanged -= OnBleDeviceChanged;
            BlePrinterService.OnPrinterStateChanged -= OnPrinterStateChanged;
        }

        if (UsbPrinterService is not null)
        {
            UsbPrinterService.OnUsbDeviceChanged -= OnUsbDeviceChanged;
            UsbPrinterService.OnPrinterStateChanged += OnPrinterStateChanged;
        }

        if (CardReaderService is not null)
        {
            CardReaderService.OnDevicePairing -= OnDevicePairing;
            CardReaderService.OnDeviceDiscovered -= OnCardReaderDiscovered;
            CardReaderService.OnDeviceConnectionChanged -= OnDeviceConnectionChanged;
        }
    }

    /// <summary>
    /// Handles USB device change events by refreshing the component state.
    /// </summary>
    /// <param name="sender">The source of the event.</param>
    /// <param name="e">Event arguments containing USB device change details.</param>
    private void OnUsbDeviceChanged(object? sender, UsbDeviceChangedEventArgs e)
    {
        _ = InvokeAsync(StateHasChanged);
    }

    /// <summary>
    /// Handles BLE device discovery events by refreshing the component state.
    /// </summary>
    /// <param name="sender">The source of the event.</param>
    /// <param name="e">Event arguments containing BLE device details.</param>
    private void OnBleDeviceChanged(object? sender, BleDeviceChangedEventArgs e)
    {
        _ = InvokeAsync(StateHasChanged);
    }

    /// <summary>
    /// Handles printer state changes and updates the device configuration mapping.
    /// Displays error messages when printer connection fails.
    /// </summary>
    /// <param name="sender">The source of the event.</param>
    /// <param name="e">Event arguments containing the new printer state.</param>
    private void OnPrinterStateChanged(object? sender, PrinterStateEventArgs e)
    {
        if (e.State == PrinterState.FailToConnect)
        {
            ShowSnackbarMessage(Messages.UnableToConnect, Severity.Error);
        }
        MapConfigDevices();
    }

    /// <summary>
    /// Initializes the page after user authentication is confirmed.
    /// Fetches the device configurations from the server.
    /// </summary>
    /// <returns>A task representing the asynchronous operation.</returns>
    protected override async Task OnAuthenticatedInitializedAsync()
    {
        await base.OnAuthenticatedInitializedAsync();
        await IsBusyFor(FetchDeviceConfigurations);
        _ = FetchTriPosMerchantConfig();
    }

    /// <summary>
    /// Fetches device configurations from the terminal API.
    /// Retrieves saved device configuration and maps it to the internal lists.
    /// </summary>
    /// <returns>A task representing the asynchronous operation.</returns>
    /// <remarks>
    /// If the fetch fails, the error is logged to the console and the page continues with empty configuration.
    /// </remarks>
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
        finally
        {
            MapConfigDevices();
        }
    }

    /// <summary>
    /// Asynchronously fetches the TriPOS merchant configuration from the terminal API.
    /// </summary>
    /// <returns>A task representing the asynchronous operation.</returns>
    private async Task FetchTriPosMerchantConfig()
    {
        try
        {
            var triPosMerchantConfigResponse = await TerminalData.DataApi.TenantMerchantTriPosSetupGet(new());
            if (triPosMerchantConfigResponse is { Data: not null, IsSuccess: true })
            {
                TriPosConfigResponse = triPosMerchantConfigResponse.Data;
                if (CardReaderService is not null && TriPosConfigResponse is not null)
                {
                    CardReaderService.SetTriPosConfig(TriPosConfigResponse);
                }
            }
            else
            {
                TriPosConfigResponse = null;
            }
        }
        catch (Exception ex)
        {
            Console.WriteLine($"Error while fetching TriPOS merchant configs: {ex.Message}");
        }
    }

    /// <summary>
    /// Maps configured devices to the printer and card reader lists and updates their connection states.
    /// Synchronizes device states with the connected services and updates the no-device message accordingly.
    /// </summary>
    /// <remarks>
    /// This method:
    /// 1. Filters configured devices by type into Printers and CardReaders lists
    /// 2. Updates each device's connection state based on the currently connected device from services
    /// 3. Generates an appropriate message when no devices of a certain type are configured
    /// </remarks>
    private void MapConfigDevices()
    {
        Printers = [.. Config.Devices.Where(d => d.Type == DeviceType.ReceiptPrinter)];
        Printers.ForEach(device =>
        {
            if (device.ConnectionMethod == ConnectionMethod.Bluetooth)
            {
                var blePrinter = BlePrinterService?.ConnectedPrinter;
                if (blePrinter != null && blePrinter.Name == device.Name)
                {
                    device.State = blePrinter.State;
                }
                else
                {
                    device.State = ConnectionState.Disconnected;
                }
            }
            else if (device.ConnectionMethod == ConnectionMethod.Usb)
            {
                var usbPrinter = UsbPrinterService?.ConnectedPrinter;
                if (usbPrinter != null && usbPrinter.Name == device.Name)
                {
                    device.State = usbPrinter.State;
                }
                else
                {
                    device.State = ConnectionState.Disconnected;
                }
            }
        });

        CardReaders = [.. Config.Devices.Where(d => d.Type == DeviceType.CardReader)];
        CardReaders.ForEach(device =>
        {
            var connectedCardReader = CardReaderService?.ConnectedCardReader;
            if (connectedCardReader != null && connectedCardReader.Name == device.Name && connectedCardReader.ConnectionMethod == device.ConnectionMethod)
            {
                device.State = connectedCardReader.State;
            }
            else
            {
                device.State = ConnectionState.Disconnected;
            }
        });

        switch (CardReaders.Count)
        {
            case 0 when Printers.Count == 0:
                NoDeviceMessage = Messages.NoDevicesAdded;
                break;
            case 0:
                NoDeviceMessage = Messages.NoDeviceAdded.FormatWith(Labels.CardReader.ToLower());
                break;
            default:
            {
                if (Printers.Count == 0)
                {
                    NoDeviceMessage = Messages.NoDeviceAdded.FormatWith(Labels.Printers.ToLower());
                }

                break;
            }
        }
        _ = InvokeAsync(StateHasChanged);
    }

    /// <summary>
    /// Handler invoked to add a new card reader.
    /// Displays a dialog for adding a card reader device and refreshes the configuration if successful.
    /// </summary>
    /// <returns>A task representing the asynchronous operation.</returns>
    private async Task OnAddCardReader()
    {
        if (string.IsNullOrEmpty(TriPosConfigResponse?.AccountId) ||
            string.IsNullOrEmpty(TriPosConfigResponse?.AcceptorId) ||
            string.IsNullOrEmpty(TriPosConfigResponse?.AccountToken) ||
            string.IsNullOrEmpty(TriPosConfigResponse?.ApplicationId))
        {
            _ = ShowGeneralDialog(Titles.UnableToAddCardReader, Messages.UnableToAddCardReader, Buttons.Okay, maxWidth: MaxWidth.ExtraSmall);
            return;
        }

        var result = await ShowAddDeviceDialog(DeviceType.CardReader);
        if (result?.Canceled == false)
        {
            _ = IsBusyFor(FetchDeviceConfigurations);
        }
    }

    /// <summary>
    /// Handler invoked to add a new printer.
    /// Displays a dialog for adding a printer device and refreshes the configuration if successful.
    /// </summary>
    /// <returns>A task representing the asynchronous operation.</returns>
    private async Task OnAddPrinter()
    {
        var result = await ShowAddDeviceDialog(DeviceType.ReceiptPrinter);
        if (result?.Canceled == false)
        {
            _ = IsBusyFor(FetchDeviceConfigurations);
        }
    }

    /// <summary>
    /// Deletes the specified device after user confirmation.
    /// Removes the device from the configuration and persists the changes to the server.
    /// </summary>
    /// <param name="device">The device to delete. Must not be null.</param>
    /// <returns>A task representing the asynchronous operation.</returns>
    /// <remarks>
    /// A confirmation dialog is shown before deleting. If the user confirms, the device is removed
    /// from the configuration and saved to the server. A success or error message is displayed accordingly.
    /// </remarks>
    private async Task OnDelete(Device device)
    {
        var comfirmed = await ShowGeneralDialog(
            Titles.DeleteWithArg.FormatWith(Labels.Device),
            Messages.DeleteDeviceWithArg.FormatWith(device.Name),
            Buttons.Yes,
            Buttons.No
        );

        if (comfirmed)
        {
            _ = IsBusyFor(async () =>
            {
                Config.Devices.RemoveAll(d => d.Name == device.Name && d.ConnectionMethod == device.ConnectionMethod);

                try
                {
                    var configuredDeviceResponseWrapper = await TerminalData.DataApi
                        .TerminalConfigSave(Config, TerminalConfigKeys.DeviceConfig);

                    if (configuredDeviceResponseWrapper is { IsSuccess: true })
                    {
                        ShowSnackbarMessage(Messages.DeviceDeletedSuccessfully, Severity.Success);
                    }
                    else
                    {
                        ShowSnackbarMessage(configuredDeviceResponseWrapper.Error?.Message ?? "Error while deleting device", Severity.Error);
                    }
                }
                catch (Exception ex)
                {
                    Console.WriteLine($"Error while persisting device configs: {ex.Message}");
                }
                finally
                {
                    MapConfigDevices();
                }
            });
        }
    }

    /// <summary>
    /// Initiates a connection attempt to the specified device.
    /// Routes the connection request to the appropriate service based on device type and connection method.
    /// </summary>
    /// <param name="device">The device to connect to. Must not be null.</param>
    /// <remarks>
    /// The method determines the appropriate service to use:
    /// - Card readers use <see cref="ICardReaderService"/>
    /// - BLE printers use <see cref="IBlePrinterService"/>
    /// - USB printers use <see cref="IUsbPrinterService"/>
    /// 
    /// Unsupported connection methods (WiFi, Serial, Ethernet) are ignored.
    /// </remarks>
    private void OnConnect(Device device)
    {
        if (device.Type == DeviceType.CardReader)
        {
            CardReaderService?.Connect(device);
        }

        if (device.Type == DeviceType.ReceiptPrinter)
        {
            switch (device.ConnectionMethod)
            {
                case ConnectionMethod.Bluetooth:
                    BlePrinterService?.Connect(device);
                    break;
                case ConnectionMethod.Usb:
                    UsbPrinterService?.Connect(device);
                    break;
                case ConnectionMethod.Wifi:
                case ConnectionMethod.Serial:
                case ConnectionMethod.Unknown:
                case ConnectionMethod.Ethernet:
                    break;
            }
        }
    }

    /// <summary>
    /// Initiates a disconnection from the specified device.
    /// Routes the disconnection request to the appropriate service based on device type and connection method.
    /// </summary>
    /// <param name="device">The device to disconnect from. Must not be null.</param>
    /// <remarks>
    /// The method determines the appropriate service to use:
    /// - Card readers use <see cref="ICardReaderService"/> for Bluetooth and USB connections
    /// - BLE printers use <see cref="IBlePrinterService"/>
    /// - USB printers use <see cref="IUsbPrinterService"/>
    /// 
    /// Unsupported connection methods (WiFi, Serial, Ethernet) are ignored.
    /// Card reader devices are marked as Disconnecting before the disconnect request is sent.
    /// </remarks>
    private void OnDisconnect(Device device)
    {
        if (device.Type == DeviceType.CardReader)
        {
            switch (device.ConnectionMethod)
            {
                case ConnectionMethod.Usb:
                case ConnectionMethod.Bluetooth:
                    device.State = ConnectionState.Disconnecting;
                    CardReaderService?.Disconnect();
                    break;
                case ConnectionMethod.Wifi:
                case ConnectionMethod.Serial:
                case ConnectionMethod.Unknown:
                case ConnectionMethod.Ethernet:
                    break;
            }
        }

        if (device.Type != DeviceType.ReceiptPrinter) return;
        switch (device.ConnectionMethod)
        {
            case ConnectionMethod.Bluetooth:
                BlePrinterService?.Disconnect();
                break;
            case ConnectionMethod.Usb:
                UsbPrinterService?.Disconnect();
                break;
            case ConnectionMethod.Wifi:
            case ConnectionMethod.Serial:
            case ConnectionMethod.Unknown:
            case ConnectionMethod.Ethernet:
                break;
            default:
                throw new ArgumentOutOfRangeException();
        }
    }

    /// <summary>
    /// Handles the default device flag change event.
    /// Updates the configuration to ensure only one device of each type is marked as default.
    /// </summary>
    /// <param name="device">The device whose default status has changed.</param>
    /// <remarks>
    /// When a device is marked as default, all other devices of the same type are unmarked.
    /// Changes are persisted to the server immediately.
    /// </remarks>
    private void OnDefaultChanged(Device device)
    {
        foreach (var dev in Config.Devices.Where(d => d.Type == device.Type))
        {
            if (dev.Name == device.Name && dev.ConnectionMethod == device.ConnectionMethod)
            {
                dev.Default = device.Default;
            }
            else
            {
                dev.Default = false;
            }
        }

        // Updated the default status in the respective printer services as well for the connected printer.
        var usbPrinter = UsbPrinterService?.ConnectedPrinter;
        if (device.Name == usbPrinter?.Name && usbPrinter?.State == ConnectionState.Connected)
        {
            usbPrinter.Default = device.Default;
        }

        var blePrinter = BlePrinterService?.ConnectedPrinter;
        if (device.Address == blePrinter?.Address && blePrinter?.State == ConnectionState.Connected)
        {
            blePrinter.Default = device.Default;
        }

        _ = PersistDeviceOnServer();
    }

    /// <summary>
    /// Persists the current device configuration to the server.
    /// Displays a success or error message based on the result.
    /// </summary>
    /// <returns>A task representing the asynchronous operation.</returns>
    /// <remarks>
    /// If the save fails, the error is logged to the console but no error message is displayed to the user.
    /// </remarks>
    private async Task PersistDeviceOnServer()
    {
        try
        {
            var configuredDeviceResponseWrapper = await TerminalData.DataApi
                .TerminalConfigSave(Config, TerminalConfigKeys.DeviceConfig);

            if (configuredDeviceResponseWrapper is { IsSuccess: true })
            {
                ShowSnackbarMessage(Messages.DeviceUpdatedSuccessfully, Severity.Success);
            }
        }
        catch (Exception ex)
        {
            Console.WriteLine($"Error while persisting device configs: {ex.Message}");
        }
    }

    /// <summary>
    /// Displays a dialog for confirming device pairing.
    /// Sends pairing confirmation or cancellation to the card reader service based on user input.
    /// </summary>
    /// <param name="deviceName">The name of the device requesting pairing.</param>
    /// <returns>A task representing the asynchronous operation.</returns>
    /// <remarks>
    /// The dialog cannot be dismissed by clicking outside or pressing Escape.
    /// If the user cancels, the pairing request is cancelled via the card reader service.
    /// Otherwise, the pairing is confirmed.
    /// </remarks>
    private async Task ShowConfirmPairingDialog(string deviceName)
    {
        var parameters = new DialogParameters<ConfirmPairingDialog>
        {
            { dialog => dialog.DeviceName, deviceName },
        };

        var options = new DialogOptions
        {
            NoHeader = true,
            FullWidth = true,
            CloseButton = false,
            BackdropClick = false,
            CloseOnEscapeKey = false,
            MaxWidth = MaxWidth.ExtraSmall,
            BackgroundClass = "blur-dialog-overlay",
        };
        if (DialogService != null)
        {
            var dialog = await DialogService.ShowAsync<ConfirmPairingDialog>(string.Empty, parameters, options);
            var dialogResult = await dialog.Result;
            if (dialogResult?.Canceled == true)
            {
                CardReaderService?.CancelPairing();
            }
            else
            {
                CardReaderService?.ConfirmPairing();
            }
        }
    }

    /// <summary>
    /// Displays a dialog for firmware updates on a card reader device.
    /// </summary>
    /// <param name="deviceName">The name of the device to update.</param>
    /// <returns>A task representing the asynchronous operation.</returns>
    /// <remarks>
    /// The dialog cannot be dismissed by clicking outside or pressing Escape.
    /// The firmware update process is managed by the underlying card reader service.
    /// </remarks>
    private async Task ShowFirmwareUpdateDialog(string deviceName)
    {
        var parameters = new DialogParameters<FirmwareUpdateDialog>
        {
            { dialog => dialog.DeviceName, deviceName },
        };
        var options = new DialogOptions
        {
            NoHeader = true,
            FullWidth = true,
            CloseButton = false,
            BackdropClick = false,
            CloseOnEscapeKey = false,
            MaxWidth = MaxWidth.ExtraSmall,
            BackgroundClass = "blur-dialog-overlay",
        };
        if (DialogService != null)
        {
            await DialogService.ShowAsync<FirmwareUpdateDialog>(string.Empty, parameters, options);
        }
    }

    /// <summary>
    /// Determines if the connect action can be performed on the specified device.
    /// Returns an event callback for the connect action or null if the action is restricted.
    /// </summary>
    /// <param name="device">The device to check for connect capability.</param>
    /// <returns>An event callback for the OnConnect method if the action is allowed; otherwise null.</returns>
    /// <remarks>
    /// The connect action is restricted when any device of the same type is in a transitional state
    /// (Connecting, Connected, or Disconnecting).
    /// </remarks>
    private EventCallback<Device>? GetOnConnectEventCallback(Device device)
    {
        switch (device.Type)
        {
            case DeviceType.CardReader:
            {
                var anyCardReaderIsConnected = CardReaders.Any(cr => _restrictConnectActionStates.Contains(cr.State));
                var isDeviceDiscovered = CardReaderService?.DiscoveredCardReaders.Any(dcr => dcr.Name == device.Name && dcr.ConnectionMethod == device.ConnectionMethod) == true;
                if (anyCardReaderIsConnected || !isDeviceDiscovered)
                {
                    return null;
                }
                return EventCallback.Factory.Create<Device>(this, OnConnect);
            }
            case DeviceType.ReceiptPrinter:
            {
                var anyPrinterIsConnected = Printers.Any(pr => _restrictConnectActionStates.Contains(pr.State));
                bool isDeviceDiscovered;
                if (device.ConnectionMethod == ConnectionMethod.Bluetooth)
                {
                    isDeviceDiscovered = BlePrinterService?.DiscoveredBleDevices?.Any(drp => drp.Address == device.Address && drp.ConnectionMethod == device.ConnectionMethod) == true;
                }
                else
                {
                    isDeviceDiscovered = UsbPrinterService?.AttachedUsbDevices?.Any(aud => aud.Name == device.Name && aud.ConnectionMethod == device.ConnectionMethod) == true;
                }
                if (anyPrinterIsConnected || !isDeviceDiscovered)
                {
                    return null;
                }
                return EventCallback.Factory.Create<Device>(this, OnConnect);
            }
            default:
                return null;
        }
    }
}
