using Microsoft.AspNetCore.Components;
using MudBlazor;
using StoreApi;
using StoreInterface.Enums;
using StoreInterface.Models.Trans;
using StoresUI.Shared.Models.DeviceConfig;
using StoresUI.Shared.Resources;
using StoreUI.Pages.Interfaces;
using StoreUI.Pages.Print;
using System.Text;
using static StoresUI.Shared.Utils.AppConstants;

namespace StoreUI.Pages.Components.Printer;

public partial class ManagePrinterComponent
{
    /// <summary>
    /// The MudDialogInstance cascaded from the parent dialog, used to control dialog actions (e.g., cancel/close).
    /// </summary>
    [CascadingParameter] MudDialogInstance? MudDialog { get; set; }

    /// <summary>
    /// Inject Mud Service responsible for displaying snackbar notifications to the user.
    /// </summary>
    [Inject] ISnackbar? SnackbarService { get; set; }

    /// <summary>
    /// Service for printing via system print dialog.
    /// </summary>
    [Inject] public IPrintService? WindowPrintService { get; set; }

    /// <summary>
    /// Service for managing USB printers.
    /// </summary>
    [Inject] public IUsbPrinterService? UsbPrinterService { get; set; }

    /// <summary>
    /// Service for managing BLE printers.
    /// </summary>
    [Inject] public IBlePrinterService? BlePrinterService { get; set; }

    /// <summary>
    /// Open cash drawer after printing receipt.
    /// </summary>
    [Parameter] public bool OpenDrawer { get; set; }

    /// <summary>
    /// Transaction or batch ID used to fetch the receipt.
    /// </summary>
    [Parameter] public string TransactionOrBatchId { get; set; } = string.Empty;

    /// <summary>
    /// Gets or sets the current device configuration containing all configured devices.
    /// </summary>
    private DeviceConfiguration Config { get; set; } = new();

    /// <summary>
    /// Indicates whether BLE scanning is active.
    /// </summary>
    public bool IsScanning { get; set; }

    public bool FetchingConfiguredDevices { get; set; }

    /// <summary>
    /// Currently selected BLE printer device from the dropdown.
    /// </summary>
    public Device? SelectedPrinter { get; set; }

    /// <summary>
    /// List of discovered BLE devices available for selection.
    /// </summary>
    public List<Device> AvailablePrinters { get; set; } = new();

    /// <summary>
    /// List of printer devices configured for selection.
    /// </summary>
    public List<Device> ConfiguredPrinters { get; set; } = new();

    /// <summary>
    /// List of printer devices physically attached for selection.
    /// </summary>
    public List<Device> PhysicallyAttachedPrinters { get; set; } = new();

    public Device? ConnectedPrinter => AvailablePrinters.FirstOrDefault(d => d.Connected);

    /// <summary>
    /// Message to display in the status alert.
    /// </summary>
    private string StatusMessage { get; set; } = string.Empty;

    /// <summary>
    /// Severity of the status alert shown in the UI.
    /// </summary>
    private Severity StatusSeverity { get; set; } = Severity.Info;

    /// <summary>
    /// HTML content of the transaction receipt used for printing.
    /// </summary>
    private string HTMLReceipt { get; set; } = string.Empty;

    /// <summary>
    /// Initializes the component, loads attached printers, and sets up event handlers.
    /// Subscribes to USB and BLE printer service events and populates initial device lists.
    /// </summary>
    protected override void OnInitialized()
    {
        if (BlePrinterService is not null)
        {
            PhysicallyAttachedPrinters.AddRange(BlePrinterService.DiscoveredBleDevices);
            BlePrinterService.OnBleDeviceChanged += OnBleDeviceChanged;
            BlePrinterService.OnPermissionDenied += OnPermissionDenied;
            BlePrinterService.OnPrinterStateChanged += OnPrinterStateChanged;
            SelectedPrinter = BlePrinterService.ConnectedPrinter;
            if (SelectedPrinter is not null)
            {
                SelectedPrinter.ConnectionMethod = ConnectionMethod.Bluetooth;
            }
            BlePrinterService?.StartScan(askPermission: true);
        }

        if (UsbPrinterService is not null)
        {
            // Load attached USB printers and subscribe to state changes
            PhysicallyAttachedPrinters.AddRange(UsbPrinterService.AttachedUsbDevices);
            UsbPrinterService.OnUsbDeviceChanged += OnUsbDeviceChanged;
            UsbPrinterService.OnPrinterStateChanged += OnPrinterStateChanged;
            UsbPrinterService.OnUsbPermissionResult += OnUsbPermissionResult;
            if (SelectedPrinter == null)
            {
                SelectedPrinter = UsbPrinterService.ConnectedPrinter;
                if (SelectedPrinter is not null)
                {
                    SelectedPrinter.ConnectionMethod = ConnectionMethod.Usb;
                }
            }
        }
        _ = FetchDeviceConfigurations();
        base.OnInitialized();
    }

    /// <summary>
    /// Asynchronously fetches transaction details and receipt on initialization.
    /// Also selects configured default printers if available.
    /// </summary>
    protected override async Task OnInitializedAsync()
    {
        await base.OnInitializedAsync();
        _ = FetchTransactionDetails();
    }

    /// <summary>
    /// Fetches the transaction receipt using the provided transaction or batch ID.
    /// Updates the HTMLReceipt property and status message.
    /// </summary>
    /// <returns>A task representing the asynchronous operation.</returns>
    private async Task FetchTransactionDetails()
    {
        if (string.IsNullOrEmpty(TransactionOrBatchId))
        {
            return;
        }

        try
        {
            var receiptRequest = new TransactionReceiptRequest
            {
                Download = true,
                Format = "receipt",
                TransactionOrBatchId = TransactionOrBatchId,
            };
            var responseWrppaer = await TerminalData.DataApi.TransactionReceipt(receiptRequest);
            if (responseWrppaer.IsSuccess && responseWrppaer.Data != null)
            {
                HTMLReceipt = Encoding.UTF8.GetString(responseWrppaer.Data);
            }
            else
            {
                StatusMessage = "Failed to fetch the transaction receipt.";
                StatusSeverity = Severity.Error;
            }
        }
        catch (Exception ex)
        {
            // Log exception if fetching receipt fails
            Console.WriteLine($"Exception in OnReceivePrintReceiptCommand: {ex}");
        }
        finally
        {
            _ = InvokeAsync(StateHasChanged);
        }
    }

    /// <summary>
    /// Indicates whether the printer is currently connected.
    /// </summary>
    public bool IsPrinterConnected => ConnectedPrinter != null;

    private TaskCompletionSource<bool>? _printerConnectedTaskCompletionSource;

    /// <summary>
    /// Handler invoked when the set of attached USB devices changes.
    /// Updates the component's local list of attached USB devices and requests a UI refresh.
    /// </summary>
    /// <param name="sender">The event sender (usually the <see cref="UsbPrinterService"/> instance).</param>
    /// <param name="e">
    /// Event arguments describing the USB device change. Contains the affected <see cref="UsbDevice"/>
    /// and the <see cref="UsbDeviceChangeType"/> (attached/detached).
    /// </param>
    /// <remarks>
    /// - Clears the local <see cref="AttachedUsbDevice"/> list, repopulates it from
    ///   <see cref="IUsbPrinterService.AttachedUsbDevices"/> and invokes <see cref="StateHasChanged"/>
    ///   via <see cref="InvokeAsync(Func{Task})"/> to ensure the UI is updated on the Blazor renderer thread.
    /// - If <see cref="UsbPrinterService"/> is null, an empty collection is used as a safe fallback.
    /// </remarks>
    private void OnUsbDeviceChanged(object? sender, UsbDeviceChangedEventArgs e)
    {
        // Refresh the local list of attached USB devices
        PhysicallyAttachedPrinters.RemoveAll(d => d.ConnectionMethod == ConnectionMethod.Usb);

        // Add current devices from the service; use an empty array if the service is not available
        PhysicallyAttachedPrinters.AddRange(UsbPrinterService?.AttachedUsbDevices ?? []);

        MapAvailableDevices();
    }

    /// <summary>
    /// Handler invoked when BLE discovered device list changes.
    /// Updates the component's local list of discovered BLE devices and requests a UI refresh.
    /// </summary>
    /// <param name="sender">Event sender.</param>
    /// <param name="e">Event arguments describing the BLE change.</param>
    private void OnBleDeviceChanged(object? sender, BleDeviceChangedEventArgs e)
    {
        // Refresh the local list of attached USB devices
        PhysicallyAttachedPrinters.RemoveAll(d => d.ConnectionMethod == ConnectionMethod.Bluetooth);

        // Add current devices from the service; use an empty array if the service is not available
        var discoveredDevices = BlePrinterService?.DiscoveredBleDevices;
        if (discoveredDevices != null)
        {
            PhysicallyAttachedPrinters.AddRange(discoveredDevices);
        }

        MapAvailableDevices();
    }

    /// <summary>
    /// Handles printer state changes and updates the status message.
    /// Updates connected printer references on the services when necessary.
    /// </summary>
    /// <param name="sender">Event sender.</param>
    /// <param name="e">Printer state event arguments.</param>
    private void OnPrinterStateChanged(object? sender, PrinterStateEventArgs e)
    {
        var connectedPrinter = ConnectedPrinter;
        var isPrinterConnected = e.State == PrinterState.Connected;
        _printerConnectedTaskCompletionSource?.TrySetResult(isPrinterConnected);
        if (connectedPrinter != null)
        {
            switch (connectedPrinter.ConnectionMethod)
            {
                case ConnectionMethod.Usb:
                    var connectedUsbPrinter = UsbPrinterService?.ConnectedPrinter;
                    if (connectedUsbPrinter != null)
                    {
                        connectedUsbPrinter!.Default = connectedPrinter.Default;
                    }
                    break;
                case ConnectionMethod.Bluetooth:
                    var connectedBlePrinter = BlePrinterService?.ConnectedPrinter;
                    if (connectedBlePrinter != null)
                    {
                        connectedBlePrinter!.Default = connectedPrinter.Default;
                    }
                    break;
            }
        }
        MapAvailableDevices();
    }

    /// <summary>
    /// Handles changes to the default printer toggle setting.
    /// Updates the default flag for all configured receipt printers, ensuring only one printer can be marked as default.
    /// </summary>
    /// <param name="isDefault">Whether the printer should be set as the default device.</param>
    /// <param name="forConnected">
    /// If <c>true</c>, applies the default setting to the currently connected printer (<see cref="ConnectedPrinter"/>).
    /// If <c>false</c>, applies the default setting to the currently selected printer (<see cref="SelectedPrinter"/>).
    /// </param>
    private void OnDefaultToggleChanged(bool isDefault, bool forConnected)
    {
        if ((!forConnected && SelectedPrinter == null) || (forConnected && ConnectedPrinter == null)) return;

        foreach (var dev in Config.Devices.Where(d => d.Type == DeviceType.ReceiptPrinter))
        {
            if (forConnected && dev.Name == ConnectedPrinter?.Name && dev.ConnectionMethod == ConnectedPrinter?.ConnectionMethod)
            {
                dev.Default = isDefault;
            }
            else if (!forConnected && dev.Name == SelectedPrinter?.Name && dev.ConnectionMethod == SelectedPrinter?.ConnectionMethod)
            {
                dev.Default = isDefault;
            }
            else
            {
                dev.Default = false;
            }
        }

        if (forConnected)
        {
            ConnectedPrinter!.Default = isDefault;
            var usbPrinter = UsbPrinterService?.ConnectedPrinter;
            if (usbPrinter?.State == ConnectionState.Connected)
            {
                usbPrinter.Default = isDefault;
            }

            var blePrinter = BlePrinterService?.ConnectedPrinter;
            if (blePrinter?.State == ConnectionState.Connected)
            {
                blePrinter.Default = isDefault;
            }
        }
        else
        {
            SelectedPrinter!.Default = isDefault;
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
        finally
        {
            MapAvailableDevices();
        }
    }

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

    /// <summary>
    /// Handles the result of a USB permission request for a printer device.
    /// If permission is denied, displays an error message.
    /// If permission is granted, attempts to connect to the USB device.
    /// </summary>
    /// <param name="sender">The event sender.</param>
    /// <param name="e">The event arguments containing the USB device and permission status.</param>
    private void OnUsbPermissionResult(object? sender, UsbPermissionEventArgs e)
    {
        if (!e.IsPermissionGranted || e.Device == null)
        {
            StatusSeverity = Severity.Error;
            StatusMessage = "USB permission denied. Please grant permission to access the printer.";
            _ = InvokeAsync(StateHasChanged);
        }
    }

    /// <summary>
    /// Handles the event when nearby device permission is denied for BLE scanning.
    /// Updates status message to inform the user to grant permission.
    /// </summary>
    /// <param name="sender">Event sender.</param>
    /// <param name="e">Event data (unused).</param>
    private void OnPermissionDenied(object? sender, EventArgs e)
    {
        StatusSeverity = Severity.Error;
        StatusMessage = "Near By Devices permission denied. Please grant permission to access the printer.";
        _ = InvokeAsync(StateHasChanged);
    }

    /// <summary>
    /// Handles the print action for the selected and connected printer.
    /// Sends the HTML receipt to the printer service (USB or BLE) after handling default printer selection.
    /// </summary>
    private void OnPrintReceipt()
    {
        if (ConnectedPrinter == null) return;

        switch (ConnectedPrinter.ConnectionMethod) {
            case ConnectionMethod.Bluetooth:
                BlePrinterService?.PrintHtmlReceipt(HTMLReceipt);
                break;
            case ConnectionMethod.Usb:
                UsbPrinterService?.PrintHTMLReceipt(HTMLReceipt, OpenDrawer);
                break;
        }
    }

    /// <summary>
    /// Handles the action to proceed with system print functionality.
    /// Opens the system print dialog with the HTML receipt.
    /// </summary>
    private void OnProceedWithSystemPrint()
    {
        var printOptions = new PrintOptions
        {
            Printable = HTMLReceipt,
            PrintType = PrintType.RawHtml,
        };
        _ = WindowPrintService?.PrintAsync(printOptions);
    }

    /// <summary>
    /// Disposes the component by unsubscribing from USB and BLE printer service events.
    /// Ensures that event handlers are removed to prevent memory leaks when the component is destroyed.
    /// </summary>
    public void Dispose()
    {
        if (UsbPrinterService == null)
            return;
        UsbPrinterService.OnUsbDeviceChanged -= OnUsbDeviceChanged;
        UsbPrinterService.OnPrinterStateChanged -= OnPrinterStateChanged;
        UsbPrinterService.OnUsbPermissionResult -= OnUsbPermissionResult;

        if (BlePrinterService == null)
            return;
        BlePrinterService.OnBleDeviceChanged -= OnBleDeviceChanged;
        BlePrinterService.OnPermissionDenied -= OnPermissionDenied;
        BlePrinterService.OnPrinterStateChanged -= OnPrinterStateChanged;
    }

    /// <summary>
    /// Connects the selected printer depending on the current connection state.
    /// Validates selection and triggers connect/disconnect on the appropriate service.
    /// </summary>
    private void ConnectPrinter()
    {
        if (SelectedPrinter == null)
        {
            StatusMessage = "Please select a printer before connecting.";
            StatusSeverity = Severity.Warning;
            return;
        }

        SelectedPrinter.State = ConnectionState.Connecting;
        switch (SelectedPrinter.ConnectionMethod)
        {
            case ConnectionMethod.Bluetooth:
                BlePrinterService?.Connect(SelectedPrinter);
                break;
            case ConnectionMethod.Usb:
                UsbPrinterService?.Connect(SelectedPrinter);
                break;
            default:
                return;
        }
    }

    private void DisconnectPrinter()
    {
        if (SelectedPrinter == null)
        {
            StatusMessage = "Please select a printer before disconnecting.";
            StatusSeverity = Severity.Warning;
            return;
        }

        SelectedPrinter.State = ConnectionState.Disconnecting;
        switch (SelectedPrinter.ConnectionMethod)
        {
            case ConnectionMethod.Bluetooth:
                BlePrinterService?.Disconnect();
                break;
            case ConnectionMethod.Usb:
                UsbPrinterService?.Disconnect();
                break;
            default:
                return;
        }
    }

    /// <summary>
    /// Cancels the current dialog operation and closes the dialog without saving changes.
    /// </summary>
    private void OnCancel()
    {
        MudDialog?.Cancel();
    }

    /// <summary>
    /// Handles the save action for the printer selection dialog.
    /// - Validates that a printer is selected.
    /// - Sets/clears default printers in both services appropriately.
    /// - Attempts to connect if not already connected and waits for connection before closing dialog.
    /// </summary>
    /// <returns>A task representing the asynchronous save and connect workflow.</returns>
    private async Task OnSave()
    {
        if (ConnectedPrinter?.State != ConnectionState.Connected)
        {
            _printerConnectedTaskCompletionSource = new TaskCompletionSource<bool>();
            ConnectPrinter();
        }

        var printerConnectedTask = _printerConnectedTaskCompletionSource?.Task;
        if (printerConnectedTask != null)
        {
            await printerConnectedTask;
        }
        MudDialog?.Close();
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
            FetchingConfiguredDevices = true;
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
            FetchingConfiguredDevices = false;
            MapAvailableDevices();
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
    private void MapAvailableDevices()
    {
        ConfiguredPrinters = [.. Config.Devices.Where(d => d.Type == DeviceType.ReceiptPrinter)];
        if (ConfiguredPrinters.Count != 0)
        {
            AvailablePrinters.Clear();
            ConfiguredPrinters.ForEach(device =>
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
                if (PhysicallyAttachedPrinters.Any(d => d.Name == device.Name && d.ConnectionMethod == device.ConnectionMethod))
                {
                    AvailablePrinters.Add(device);
                }
            });
        }
        _ = InvokeAsync(StateHasChanged);
    }
}
