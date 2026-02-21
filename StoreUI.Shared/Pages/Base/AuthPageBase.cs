using Microsoft.AspNetCore.Components;
using MudBlazor;
using StoreApi;
using StoreInterface.Enums;
using StoreInterface.Models.Trans;
using StoreUI.Pages.Components.Printer;
using StoreUI.Pages.Interfaces;
using StoreUI.Pages.Pages.CommonComponents;
using StoreUI.Pages.Pages.DeviceConfig;
using StoreUI.Pages.Services;
using System.Text;

namespace StoreUI.Pages.Pages.Base;

/// <summary>
/// Base class for pages that require authentication
/// </summary>
public abstract class AuthPageBase : StorePageBase
{
    #region Injection

    /// <summary>
    /// Inject Mud Service responsible for displaying snackbar notifications to the user.
    /// </summary>
    [Inject] ISnackbar? SnackbarService { get; set; }

    /// <summary>
    /// Inject version service to get the API version information from server.
    /// </summary>
    [Inject] IVersionService? VersionService { get; set; }

    /// <summary>
    /// Service responsible for store authentication.
    /// </summary>
    [Inject]
    protected ISwitchLayoutService? SwitchLayoutService { get; set; }
    
    /// <summary>
    /// Service responsible for drawer state.
    /// </summary>
    [Inject]
    protected IDrawerService? DrawerService { get; set; }

    /// <summary>
    /// Service responsible for managing USB printer connections, printing, and device enumeration.
    /// </summary>
    [Inject]
    protected IUsbPrinterService? UsbPrinterService { get; set; }
    
    /// <summary>
    /// Service responsible for managing BLE printer connections, printing, and device enumeration.
    /// </summary>
    [Inject]
    protected IBlePrinterService? BlePrinterService { get; set; }

    /// <summary>
    /// Service responsible for managing card reader connections, firmware updates and pairing.
    /// </summary>
    [Inject]
    protected ICardReaderService? CardReaderService { get; set; }

    #endregion

    #region Properties

    /// <summary>
    /// Determines whether the AppBar should be displayed on the page.
    /// </summary>
    /// <remarks>
    /// Default is <c>true</c> for authenticated pages.
    /// </remarks>
    protected override bool ShowAppBar => true;

    /// <summary>
    /// Determines whether the Header should be displayed on the page.
    /// </summary>
    /// <remarks>
    /// Default is <c>true</c> for authenticated pages.
    /// </remarks>
    protected override bool ShowHeader => true;

    /// <summary>
    /// Gets a value indicating whether the header is visible.
    /// </summary>
    protected bool IsHeaderVisible => SharedHeaderStateService?.IsHeaderVisible ?? false;

    /// <summary>
    /// Indicates whether the user is authenticated or not.
    /// </summary>
    protected bool IsAuthenticated => AuthenticationService?.IsAuthenticated ?? false;

    #endregion

    protected override void OnInitialized()
    {
        base.OnInitialized();

        if (SharedHeaderStateService != null)
        {
            SharedHeaderStateService.ShowHeader = ShowHeader;
        }
    }

    protected override async Task OnStoreInitializedAsync()
    {
        // Attempt to get the authentication result
        var authResult = AuthenticationService != null
            ? await AuthenticationService.ValidateAuthenticationAsync()
            : null;

        // Redirect to log in if authentication is failed
        if (authResult is { IsSuccess: false })
        {
            MarkCanceled();
            NavigateToLogin();
            return;
        }

        // Ensure session is started
        await EnsureSessionStarted();
        
        // Sync drawer state 
        if (DrawerService != null)
            await DrawerService.EnsureSyncedAsync();

        VersionService?.GetApiVersion();
        await OnAuthenticatedInitializedAsync();
    }

    /// <summary>
    /// Method is called after successful authentication and store initialization.
    /// </summary>
    /// <remarks>
    /// If you wish to initialize only the database without enforcing authentication, override <see cref="OnStoreInitializedAsync"/>.
    /// </remarks>
    protected virtual Task OnAuthenticatedInitializedAsync() => Task.CompletedTask;

    private async Task EnsureSessionStarted()
    {
        if (SessionLifecycleService is null)
            return;
        
        await SessionLifecycleService.EnsureSessionStartedAsync();
    }

    /// <summary>
    /// Displays a general-purpose dialog with customizable title, message, and buttons.
    /// </summary>
    /// <param name="title">The title text displayed in the dialog header.</param>
    /// <param name="message">The main message content of the dialog.</param>
    /// <param name="positiveButtonText">The text displayed on the positive (confirm) button.</param>
    /// <param name="negativeButtonText">The text displayed on the negative (cancel) button. Defaults to an empty string if not provided.</param>
    /// <param name="maxWidth">The maximum width of the dialog. Defaults to <see cref="MaxWidth.Small"/>.</param>
    /// <returns>
    /// A task that represents the asynchronous operation. The task result is <c>true</c> if the user clicks the positive button;
    /// otherwise, <c>false</c> if the user clicks the negative button or closes the dialog.
    /// </returns>
    protected async Task<bool> ShowGeneralDialog(string title, string message, string positiveButtonText, string negativeButtonText = "", MaxWidth maxWidth = MaxWidth.Small)
    {
        var parameters = new DialogParameters<GeneralDialog>
        {
            { dialog => dialog.Message, message },
            { dialog => dialog.DialogTitle, title },
            { dialog => dialog.ButtonText, positiveButtonText },
            { dialog => dialog.NegativeButtonText, negativeButtonText },
        };
        DialogResult? result = null;
        if (DialogService != null)
        {
            var dialog = await DialogService.ShowAsync<GeneralDialog>(string.Empty, parameters, GeneralDialog.GetDialogOptions(maxWidth));
            result = await dialog.Result;
        }
        return result is { Canceled: false };
    }

    protected async Task<DialogResult?> ShowAddDeviceDialog(DeviceType deviceType)
    {
        var parameters = new DialogParameters<AddDeviceDialog>
        {
            { dialog => dialog.Device, new() { Type = deviceType } },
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

        DialogResult? result = null;
        if (DialogService != null)
        {
            var dialog = await DialogService.ShowAsync<AddDeviceDialog>(string.Empty, parameters, options);
            result = await dialog.Result;
        }
        return result;
    }

    /// <summary>
    /// Shows the manage printer dialog.
    /// Displays a dialog for managing printer settings and returns the result.
    /// If a default printer is connected and a transaction/batch ID is provided, prints directly.
    /// </summary>
    /// <param name="transactionOrBatchId">The transaction or batch ID for receipt printing.</param>
    /// <param name="openDrawer">Whether to open the cash drawer after printing.</param>
    /// <returns>
    /// A <see cref="Task{DialogResult}"/> representing the asynchronous operation.
    /// The result is the dialog outcome, or <c>null</c> if printing was handled directly.
    /// </returns>
    protected async Task<DialogResult?> ShowManagePrinterDialog(string transactionOrBatchId, bool openDrawer = false)
    {
        var hasTransactionId = !string.IsNullOrEmpty(transactionOrBatchId);
        var defaultUsbPrinterConnected = UsbPrinterService?.IsDefaultPrinterConnected == true;
        var defaultBlePrinterConnected = BlePrinterService?.IsDefaultPrinterConnected == true;

        // If we have a transaction ID and a default printer is connected, print directly
        if (hasTransactionId && (defaultUsbPrinterConnected || defaultBlePrinterConnected))
        {
            await PrintReceiptDirectlyAsync(transactionOrBatchId, openDrawer, defaultUsbPrinterConnected, defaultBlePrinterConnected);
            return null;
        }

        // Show the dialog for printer management
        return await ShowManagePrinterDialogCoreAsync(transactionOrBatchId, openDrawer);
    }

    /// <summary>
    /// Prints a receipt directly to the connected USB or BLE printer without showing a dialog.
    /// Fetches the receipt HTML from the server and sends it to the appropriate printer service.
    /// </summary>
    /// <param name="transactionOrBatchId">The transaction or batch ID used to retrieve the receipt from the server.</param>
    /// <param name="openDrawer">If <c>true</c>, opens the cash drawer after printing (USB only).</param>
    /// <param name="useUsb">If <c>true</c>, prints using the USB printer service.</param>
    /// <param name="useBle">If <c>true</c>, prints using the BLE printer service.</param>
    /// <returns>A task that represents the asynchronous print operation.</returns>
    /// <remarks>
    /// This method silently catches and logs any exceptions that occur during printing.
    /// A <see cref="ComponentBase.StateHasChanged"/> call is invoked after the operation completes.
    /// </remarks>
    private async Task PrintReceiptDirectlyAsync(string transactionOrBatchId, bool openDrawer, bool useUsb, bool useBle)
    {
        try
        {
            var receiptRequest = new TransactionReceiptRequest
            {
                Download = true,
                Format = "receipt",
                TransactionOrBatchId = transactionOrBatchId,
            };

            var responseWrapper = await TerminalData.DataApi.TransactionReceipt(receiptRequest);
            
            if (responseWrapper is not { IsSuccess: true, Data: not null })
                return;

            var htmlReceiptText = Encoding.UTF8.GetString(responseWrapper.Data);

            if (useBle)
                BlePrinterService?.PrintHtmlReceipt(htmlReceiptText);

            if (useUsb)
                UsbPrinterService?.PrintHTMLReceipt(htmlReceiptText, openDrawer);
        }
        catch (Exception ex)
        {
            Console.WriteLine($"Exception in PrintReceiptDirectlyAsync: {ex}");
        }
        finally
        {
            _ = InvokeAsync(StateHasChanged);
        }
    }

    /// <summary>
    /// Displays the manage printer dialog for printer management and receipt printing.
    /// </summary>
    /// <param name="transactionOrBatchId">The transaction or batch ID for receipt printing operations within the dialog.</param>
    /// <param name="openDrawer">If <c>true</c>, indicates the cash drawer should be opened after printing.</param>
    /// <returns>
    /// A task that represents the asynchronous operation. The task result contains the <see cref="DialogResult"/>
    /// from the dialog, or <c>null</c> if the <see cref="StorePageBase.DialogService"/> is unavailable.
    /// </returns>
    private async Task<DialogResult?> ShowManagePrinterDialogCoreAsync(string transactionOrBatchId, bool openDrawer)
    {
        if (DialogService is null)
            return null;

        var parameters = new DialogParameters<ManagePrinterDialog>
        {
            { dialog => dialog.OpenDrawer, openDrawer },
            { dialog => dialog.TransactionOrBatchId, transactionOrBatchId },
        };

        var options = new DialogOptions
        {
            NoHeader = true,
            FullWidth = true,
            CloseButton = false,
            BackdropClick = false,
            CloseOnEscapeKey = false,
            MaxWidth = MaxWidth.Small,
            BackgroundClass = "blur-dialog-overlay",
        };

        var dialog = await DialogService.ShowAsync<ManagePrinterDialog>(string.Empty, parameters, options);
        return await dialog.Result;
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
}
