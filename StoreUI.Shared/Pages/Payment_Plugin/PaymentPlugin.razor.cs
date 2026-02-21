using EmbeddedApiInterface.Extensions;
using Microsoft.AspNetCore.Components;
using Microsoft.Extensions.Logging;
using Microsoft.JSInterop;
using MudBlazor;
using Nextended.Core.Extensions;
using StoreApi;
using StoreInterface.Enums;
using StoreInterface.Models.Trans;
using StoresUI.Shared.Resources;
using StoreUI.Pages.Interfaces;
using StoreUI.Pages.Pages.Base;
using System.Globalization;

namespace StoreUI.Pages.Pages.Payment_Plugin;

public partial class PaymentPlugin : AuthPageBase
{
    // --- iframe/link state ---
    private string PaymentPluginIframeLink = string.Empty;
    private string IframeKey = Guid.NewGuid().ToString();

    // --- UI / progress ---
    private DateTime _loadStartTime;
    private bool _renderOptimizationsApplied = false;

    // --- tokens / cache flow ---
    private bool _isUsingCachedTokens = false;
    private bool _hasUpdatedFromApi = false;

    // --- Moby / device state ---
    private const string sale = "sale";
    private const string scan = "scan";
    private string Amount = "";
    private string ConvenienceFee = string.Empty;
    private DeviceInfoModel? DeviceConfig { get; set; } = null;
    private string TransactionId = string.Empty;
    private bool IsDeviceCheckedOut = false;
    private string BatchPaymentId = string.Empty;
    private string MobyBatchId = string.Empty;

    private readonly bool _isAutoPrintReceiptEnabled = TerminalData.DataApi.StoreUser.Terminal.TerminalConfig.PrintReceipt;

    // --- DI / plumbing ---
    [Inject] IAppStorageService? AppStorageService { get; set; }
    [Inject] public IDownloadService? DownloadService { get; set; }
    [Inject] private ILogger<PaymentPlugin>? Logger { get; set; }

    [Inject] ISnackbar? Snackbar { get; set; }
    [Inject] private IJSRuntime JSRuntime { get; set; }
    [Inject] public IUsbPrinterService? UsbPrinterService { get; set; }

    // --- callbacks ---
    [Parameter] public EventCallback RefreshCallBack { get; set; }
    [CascadingParameter] private MudDialogInstance MudDialog { get; set; }

    // --- view state (preloader id, etc.) ---
    private Dictionary<string, object> ViewState { get; } = new();

    // --- tokens currently in use by the iframe ---
    private string ConfigToken { get; set; } = string.Empty;
    private string UserToken { get; set; } = string.Empty;

    private CartDeviceCheckoutResponse CartDeviceCheckoutResponse;
    private string InputValue { get; set; } = string.Empty;

    private StoresUI.Shared.Utils.DataTransfer data = StoresUI.Shared.Utils.DataTransfer.Instance;

    private DotNetObjectReference<PaymentPlugin>? _dotNetRef;

    private const int MaxPreloadAgeMs = 30000;

    protected override async Task OnInitializedAsync()
    {
        await base.OnInitializedAsync();
        _loadStartTime = DateTime.Now;

        Logger?.LogDebug("PaymentPlugin: OnInitializedAsync started at {Time}", _loadStartTime);

        // Pre-initialize some data to avoid doing it during rendering
        if (Snackbar != null)
            Snackbar.Configuration.PositionClass = Defaults.Classes.Position.BottomCenter;

        data = StoresUI.Shared.Utils.DataTransfer.Instance;
    }

    /// <summary>
    /// Registers event handlers required by this component.
    /// Ensures the <see cref="DownloadService.DownloadStateChanged"/> handler is attached exactly once.
    /// </summary>
    /// <remarks>
    /// This method unsubscribes before subscribing to avoid duplicate event handlers when the component
    /// is re-initialized. Always calls <c>base.RegisterEvents()</c> to allow base classes to register
    /// their own handlers.
    /// </remarks>
    protected override void RegisterEvents()
    {
        if (DownloadService != null)
        {
            DownloadService.DownloadStateChanged -= DownloadStateChanged;
            DownloadService.DownloadStateChanged += DownloadStateChanged;
        }

        if(data != null)
        {
            data.LogReceiver += OnLogReceived;
        }

        base.RegisterEvents();
    }

    /// <summary>
    /// Unregisters event handlers previously added in <see cref="RegisterEvents"/>.
    /// </summary>
    /// <remarks>
    /// This method must be called during component disposal or when the component no longer needs to
    /// listen for download state changes to prevent memory leaks and unexpected callbacks.
    /// Always calls <c>base.UnregisterEvents()</c> for proper cleanup of base class handlers.
    /// </remarks>
    protected override void UnregisterEvents()
    {
        if (DownloadService != null)
            DownloadService.DownloadStateChanged -= DownloadStateChanged;

        if (data != null)
        {
            data.LogReceiver -= OnLogReceived;
        }

        base.UnregisterEvents();
    }

    private void OnLogReceived(object? sender, (string tag, string message) e)
    {
        Logger?.LogInformation($"{e.tag} : {e.message}");
    }

    /// <summary>
    /// Handler invoked when the download service changes state.
    /// Updates the component loading indicator when a download is in progress.
    /// </summary>
    /// <param name="sender">The source of the event (may be null).</param>
    /// <param name="e">Event arguments containing the download identifier and new state.</param>
    /// <remarks>
    /// - The property name in <see cref="DownloadStateEventArgs"/> is intentionally <c>DonwloadId</c>.
    /// - If <c>DonwloadId</c> is null or empty this method returns early to ignore invalid events.
    /// - This method is intentionally lightweight and non-blocking; it calls <see cref="SetLoading(bool)"/>
    ///   which triggers UI updates as necessary.
    /// </remarks>
    private void DownloadStateChanged(object? sender, DownloadStateEventArgs e)
    {
        if (string.IsNullOrEmpty(e.DonwloadId)) return;
        Logger?.LogDebug("PaymentPlugin: DownloadStateChanged - Id={Id}, State={State}", e.DonwloadId, e.State);
        if (e.State == DownloadState.InProgress)
        {
            JS?.InvokeVoidAsync("paymentOverlay.showSpinner", true);
        }
        else
        {
            JS?.InvokeVoidAsync("paymentOverlay.hideSpinner");
        }
    }

    private volatile bool _dialogOpen = false;
    protected override async Task OnAfterRenderAsync(bool firstRender)
    {
        if (!firstRender) return;
            Logger?.LogDebug("PaymentPlugin: OnAfterRenderAsync firstRender");

        _dialogOpen = true; // guard for background refreshes

        try
        {
            _dotNetRef?.Dispose();
            _dotNetRef = DotNetObjectReference.Create(this);

            // guarantee overlay/iframe exists before wiring
            await JSRuntime.InvokeVoidAsync("paymentOverlay.bind", _dotNetRef);
            await JSRuntime.InvokeVoidAsync("paymentOverlay.setLog", true); // verbose logs
            Console.WriteLine("[PaymentPlugin] overlay bound");
        }
        catch (Exception ex)
        {
            Console.WriteLine($"[PaymentPlugin] bind failed: {ex.Message}");
        }

        // Load tokens into memory (cache-first); DO NOT touch iframe src here
        try
        {
            var cached = await GetCachedTokens();
            if (cached != null)
            {
                _isUsingCachedTokens = true;
                UserToken = cached.UserToken;
                ConfigToken = cached.ConfigToken;
                PaymentPluginIframeLink = cached.PluginUrl;
                Console.WriteLine("[PaymentPlugin] using cached tokens");
            }
            else
            {
                await GetUserConfigTokens();
                Console.WriteLine("[PaymentPlugin] fetched tokens from API (first run)");
            }
        }
        catch (Exception ex)
        {
            Logger?.LogError(ex, "[PaymentPlugin] token load failed: {ex.Message}");
            await GetUserConfigTokens();
        }

        // Point overlay at our dialog content and show (no reload)
        try
        {
            await JSRuntime.InvokeVoidAsync("paymentOverlay.setHost", "paymentOverlayHost");
            SetLoading(); // small spinner until OnIframeLoaded nudge fires
            await JSRuntime.InvokeVoidAsync("paymentOverlay.show");
            Console.WriteLine("[PaymentPlugin] overlay show requested");
        }
        catch (Exception ex)
        {
            Console.WriteLine($"[PaymentPlugin] show failed: {ex.Message}");
        }

        // Optional rendering nudge
        try { await JSRuntime.InvokeVoidAsync("optimizeIframeRendering", "paymentIframe"); } catch { }

    }


    /// <summary>
    /// Cache tokens for future use
    /// </summary>
    private async Task UpdateTokensCache(string userToken, string configToken, string pluginUrl, string basePluginUrl)
    {
        try
        {
            var tokenData = new CachedTokenData
            {
                UserToken = userToken,
                ConfigToken = configToken,
                PluginUrl = pluginUrl,
                BasePluginUrl = basePluginUrl,
                CacheTime = DateTime.UtcNow
            };
            if (AppStorageService == null) return;
            await AppStorageService.SetItemAsync("CachedPaymentTokens", tokenData);
            Logger?.LogDebug("PaymentPlugin: Tokens cached at {Time}", tokenData.CacheTime);
        }
        catch (Exception ex)
        {
           Logger?.LogError(ex, "PaymentPlugin: Error caching tokens");
           // Console.WriteLine($"Error caching tokens: {ex.Message}");
        }
    }

    /// <summary>
    /// Get cached tokens
    /// </summary>
    private async Task<CachedTokenData?> GetCachedTokens()
    {
        try
        {
            if (AppStorageService == null) return null;
            return await AppStorageService.GetItemAsync<CachedTokenData>("CachedPaymentTokens");
        }
        catch (Exception ex)
        {
           Logger?.LogError(ex, "PaymentPlugin: Error retrieving cached tokens");
            return null;
        }
    }

    // <summary>
    /// Here we will deRegister the DotNetObjectReference to avoid memory leaks.
    /// </summary>
    public new void Dispose()
    {
        try
        {
            // Do NOT dispose overlay or iframe events — they persist across opens.
            if (data != null) data.receiveStatus -= ReceiveStatus;
        }
        catch (Exception ex) { Console.WriteLine($"Error in Dispose: {ex.Message}"); }

        _dotNetRef?.Dispose();
        _dotNetRef = null;
        base.Dispose();
    }

    /*private new void SetLoading(bool isLoading = true)
    {
        if (IsLoading == isLoading) return;
        IsLoading = isLoading;
        _ = InvokeAsync(StateHasChanged);
    }*/

    /// <summary>
    /// This method will be called from the Moby.js to receive the batch payment id after the payment is processed.
    /// </summary>
    /// <param name="batchPaymentId">string</param>
    [JSInvokable]
    public async Task OnReceiveBatchPaymentId(string batchPaymentId)
    {
        BatchPaymentId = batchPaymentId;

        // In case of Moby device checkout flow
        if (!string.IsNullOrEmpty(MobyBatchId))
        {
            MobyBatchId = string.Empty;
            await PostPaymentCompleteAsync(batchPaymentId);
            return;
        }

        //Check out complete
        await CheckOutComplete(batchPaymentId);
    }

    private static async Task<bool> IsPaymentSuccessful(string batchPaymentId)
    {
        try
        {
            var responseWrapper = await TerminalData.DataApi.TransactionGet(new() { TransactionId = batchPaymentId });
            return responseWrapper.Data?.Status == TransactionStatus.Success;
        }
        catch (Exception ex)
        {
            Console.WriteLine($"Error while fetching transaction details: {ex.Message}");
        }
        return false;
    }


    /// <summary>
    /// Handles the print receipt command received from the payment plugin.
    /// Attempts to print the receipt using the connected USB printer.
    /// If the printer is not connected, shows the manage printer dialog and retries printing.
    /// </summary>
    /// <param name="batchPaymentId">The batch payment ID for which to print the receipt.</param>
    [JSInvokable]
    public void OnReceivePrintReceiptCommand(string batchPaymentId)
        => _ = ProcessPrintReceiptCommand(batchPaymentId);

    private async Task ProcessPrintReceiptCommand(string? batchPaymentId, bool openDrawer = false)
        => _ = await ShowManagePrinterDialog(batchPaymentId ?? BatchPaymentId, openDrawer);

    /// <summary>
    /// Method to handle post-payment completion tasks such as printing receipts and opening cash drawers.
    /// </summary>
    /// <param name="batchId">The batch ID of the completed payment.</param>
    /// <param name="openDrawer">Indicates whether to open the cash drawer hardware.</param>
    /// <returns></returns>
    private async Task PostPaymentCompleteAsync(string batchId, bool openDrawer = false)
    {
        if (_isAutoPrintReceiptEnabled)
        {
            await ProcessPrintReceiptCommand(batchId, openDrawer);
            return;
        }

        if (openDrawer)
            DrawerService?.OpenCashDrawerHardware();
    }

    [JSInvokable]
    public void OnReceiveDownloadReceiptCommand(string receiptDownloadUrl)
        => DownloadService?.DownloadFromUrl(receiptDownloadUrl);

    /// <summary>
    /// This will be called from the IframeEvent.js while iFrame loads successfully.
    /// </summary>
    [JSInvokable]
    public void OnIframeLoaded()
    {
        try
        {
            if (ViewState.TryGetValue("PreloadId", out var preloadId))
                JSRuntime.InvokeVoidAsync("usePreloadedIframe", preloadId, "paymentIframe");

            var loadTime = (DateTime.Now - _loadStartTime).TotalMilliseconds;
            Console.WriteLine($"Iframe loaded in {loadTime}ms");

            InvokeAsync(() => SetLoading(false));
        }
        catch (Exception ex)
        {
            Console.WriteLine($"Error in OnIframeLoaded: {ex.Message}");
            SetLoading(false);
        }
    }

    /// <summary>
    /// This will be called from the IframeEvent.js while iFrame loads fails.
    /// </summary>

    [JSInvokable]
    public void OnIframeError()
    {
        SetLoading(false);
        _ = InvokeAsync(StateHasChanged);
        ShowMessage(Strings.FrameNotLoaded, Severity.Error, Icons.Material.Outlined.Error);
        CloseDismiss();
    }

    /// <summary>
    /// This is sample method for base we need customize based on moby550 events.
    /// </summary>
    private async void SendMessageToIFrame(string status, string? batchId = null)
    {
        if (status == "TRANSACTION_COMPLETED" && string.IsNullOrWhiteSpace(batchId)) return;

        var jsonObject = string.IsNullOrWhiteSpace(batchId)
            ? new { type = "Moby", Action = status, Data = "" }
            : new { type = "Moby", Action = status, Data = batchId };

        Console.WriteLine("Data Send to Payment Plugin===>" + jsonObject);
        await JSRuntime.InvokeVoidAsync("sendMessage", jsonObject);
    }

    // === Buttons coming from iframe (Cancel / Continue) ===
    [JSInvokable]
    public void CloseDismiss()
    {
        Logger?.LogInformation("PaymentPlugin: CloseDismiss invoked from JS");
        try { JSRuntime.InvokeVoidAsync("paymentOverlay.hide"); } catch { }
        try { JSRuntime.InvokeVoidAsync("paymentOverlay.clearHost"); } catch { }
        _dialogOpen = false;
        data.receiveStatus -= ReceiveStatus;
        MudDialog.Cancel();
    }

    /// <summary>
    /// This will be called from the Moby.js to continue the refresh cart after the payment is processed.
    /// </summary>
    [JSInvokable]
    public void OrderSummaryContinue()
    {
         Logger?.LogInformation("PaymentPlugin: OrderSummaryContinue invoked");

        RefreshCallBack.InvokeAsync().ForgetOrThrow();
        CloseDismiss();
    }

    /// <summary>
    /// CheckOut Complete API will be called.
    /// </summary>
    private async Task CheckOutComplete(string batchPaymentId)
    {
        Logger?.LogInformation("PaymentPlugin: CheckOutComplete called for BatchId={BatchId}", batchPaymentId);

        if (batchPaymentId.IsNullOrWhiteSpace())
        {
            ShowMessage(Strings.SomethingWentWrong, Severity.Warning, Icons.Material.Outlined.Info);
            return;
        }

        await IsBusyFor(async () =>
        {
            try
            {
                var request = new CartCheckoutCompleteRequest()
                {
                    UserToken = UserToken,
                    TransactionOrBatchId = batchPaymentId
                };

                var resp = await TerminalData.DataApi.CartCheckoutComplete(request);

                if (resp != null)
                {
                    if (resp.IsSuccess)
                    {
                        Logger?.LogInformation("PaymentPlugin: CheckOutComplete succeeded for BatchId={BatchId}", batchPaymentId);

                        // Open cash drawer only if payment method is cash or check
                        var shouldOpenDrawer = resp.Data?.
                        Transactions.Any(t => t.PaymentMethod == PaymentMethodType.Cash || t.PaymentMethod == PaymentMethodType.Check) ?? false;
                        
                        if (resp.Data?.Transactions.All(t => t.Status == TransactionStatus.Success) == true)
                        {
                            await PostPaymentCompleteAsync(resp.Data?.BatchId ?? string.Empty, shouldOpenDrawer);
                        }
                    }
                    else if (resp.IsError)
                    {
                        Logger?.LogWarning("PaymentPlugin: CheckOutComplete returned error: {Error}", resp?.Error?.Message);
                        ShowMessage(resp?.Error?.Message ?? string.Empty, Severity.Warning, Icons.Material.Outlined.Info);
                    }
                }
                else
                {
                    Logger?.LogWarning("PaymentPlugin: CheckOutComplete returned null response");
                    ShowMessage("Failed to complete checkout", Severity.Warning, Icons.Material.Outlined.Info);
                }
            }
            catch (TimeoutException tex)
            {
                Logger?.LogWarning(tex, "PaymentPlugin: CheckOutComplete timed out");
                ShowMessage("Request timed out. Please try again.", Severity.Warning, Icons.Material.Outlined.Info);
            }
            catch (Exception ex)
            {
                Logger?.LogError(ex, "PaymentPlugin: Exception in CheckOutComplete");
                ShowMessage("An error occurred while completing your payment", Severity.Error, Icons.Material.Outlined.Error);
            }
        });
    }

    // === Tokens (fallback first-load) ===

    private async Task GetUserConfigTokens()
    {
        try
        {
            var responseWrapper = await TerminalData.DataApi.CartCheckout();

            if (responseWrapper.IsSuccess && responseWrapper.Data != null)
            {
                ConfigToken = responseWrapper.Data.PluginConfigToken;
                UserToken = responseWrapper.Data.UserToken;

                PaymentPluginIframeLink = GetPaymentPluginLink(responseWrapper.Data.PluginUrl);
                await JSRuntime.InvokeVoidAsync("warmOriginForUrl", PaymentPluginIframeLink);
                await InvokeAsync(StateHasChanged);

                _ = UpdateTokensCache(UserToken, ConfigToken, PaymentPluginIframeLink, responseWrapper.Data.PluginUrl);
            }
            else
            {
                ShowMessage(responseWrapper.Error?.Message ?? string.Empty, Severity.Warning, Icons.Material.Outlined.Info);
                await RefreshCallBack.InvokeAsync();
                CloseDismiss();
            }
        }
        catch (TimeoutException tex)
        {
            Console.WriteLine($"API request timed out: {tex.Message}");
            ShowMessage("Request timed out. Please try again.", Severity.Warning, Icons.Material.Outlined.Info);
            CloseDismiss();
        }
        catch (Exception ex)
        {
            Console.WriteLine($"Exception: {ex.Message}");
            CloseDismiss();
        }
    }

    /// <summary>
    /// This method will return the generated payment plugin URL
    /// </summary>
    private string GetPaymentPluginLink(string paymentPluginUrl)
        => $"{paymentPluginUrl}#user={UserToken}&config={ConfigToken}";

    private void ShowMessage(string message, Severity severity, string icon)
    {
        Snackbar?.Add(message, severity, config => { config.Icon = icon; });
    }

    private void ResetToDefault()
    {
        TransactionId = string.Empty;
        Amount = string.Empty;
        ConvenienceFee = string.Empty;
        DeviceConfig = null;
        MobyBatchId = string.Empty;
    }

    /// <summary>
    /// This is called from the Moby.js to initiate the Moby device connection.
    /// </summary>
    [JSInvokable]
    public void ScanDevice()
    {
        Logger?.LogInformation("PaymentPlugin: ScanDevice invoked from JS");
        data.receiveStatus -= ReceiveStatus;
        HandleOnClickOfScanDevice(new string[] { scan, Amount });
    }

    public async Task HandleOnClickOfScanDevice(string[] text)
     {
        Logger?.LogInformation("PaymentPlugin: HandleOnClickOfScanDevice invoked with args={Args}", string.Join(',', text));
        // Subscribe to events
        data.receiveStatus += ReceiveStatus;
        MobyBatchId = string.Empty;

        var checkOutResponse = await GetDeviceCheckOut();
        Logger?.LogDebug("PaymentPlugin: GetDeviceCheckOut returned {Result}", checkOutResponse);
        if (checkOutResponse) { // this will be true in case for mobile and false for the web. Along with true, it should have success for the cart/DeviceCheckOut API.
                                // data.SendData(text);
            var value = new Dictionary<string, object>
            {
                ["acceptorId"] = GetValue("acceptorId", CartDeviceCheckoutResponse?.DeviceInfo?.Config) ?? string.Empty,
                ["accountId"] = GetValue("accountId", CartDeviceCheckoutResponse?.DeviceInfo?.Config) ?? string.Empty,
                ["applicationId"] = GetValue("applicationId", CartDeviceCheckoutResponse?.DeviceInfo?.Config) ?? string.Empty,
                ["token"] = GetValue("token", CartDeviceCheckoutResponse?.DeviceInfo?.Config) ?? string.Empty,
                ["transactionId"] = CartDeviceCheckoutResponse?.TransactionId ?? string.Empty,
                ["ticketNumber"] = CartDeviceCheckoutResponse?.TicketNumber ?? string.Empty,
                ["amount"] = Amount,
            };

            Logger?.LogDebug("PaymentPlugin: Sending cart data to Moby: {Data}", value);
            data.SendCart(value);
        }
    }
   

    public async Task<bool> GetDeviceCheckOut()
    {
        if (!OperatingSystem.IsBrowser())
        {
            Logger?.LogInformation("PaymentPlugin: GetDeviceCheckOut calling API for device checkout");
            //We are calling this for the cart checkout request to get the
            var request = new CartDeviceCheckoutRequest
            {
                UserToken = UserToken,
                PluginConfigToken = ConfigToken,
            };

            var response = await TerminalData.DataApi.CartDeviceCheckout(request);

            if (response.IsSuccess && response.Data != null)
            {
                Amount = response.Data.Amount.ToString() ?? string.Empty;
                ConvenienceFee = response.Data.ConvenienceFee.ToString() ?? string.Empty;
                TransactionId = response.Data.TransactionId ?? string.Empty;
                DeviceConfig = response.Data.DeviceInfo;
                CartDeviceCheckoutResponse = response.Data;
                return true;
            }
            else if (response.IsError)
            {
                ResetToDefault();
                Logger?.LogInformation("PaymentPlugin: GetDeviceCheckOut API Error "+response.Error?.Message.ToString());

                ShowMessage(response.Error.Message, Severity.Warning, Icons.Material.Outlined.Info);
                SendMessageToIFrame("error");
                return false;
            }
            return false;
        }
        return false;
    }

    public void ReceiveStatus(object sender, Tuple<string, IDictionary<string, string>> status)
    {
        try { 
            Logger?.LogDebug("PaymentPlugin: ReceiveStatus - status={Status}", status?.Item1);
            Logger?.LogDebug("PaymentPlugin: status is null", (status is null).ToString());

            if(status is not null)
            {
                if (status.Item1.Equals("TRANSACTION_COMPLETED") &&
                    string.IsNullOrWhiteSpace(TransactionId) == false &&
                    IsDeviceCheckedOut == false)
                {
                    Logger?.LogInformation("PaymentPlugin: ReceiveStatus TRANSACTION_COMPLETED - preparing DeviceCheckOutComplete");
                    IsDeviceCheckedOut = true;
                    Logger?.LogInformation("PaymentPlugin: status(Item1)", status.Item1);

                    if (status.Item2 != null)
                    {
                        // Loop over the dictionary
                        foreach (KeyValuePair<string, string> item in status.Item2)
                        {
                            try
                            {
                                Logger?.LogInformation(item.Key + "==>"+ item.Value);

                            }
                            catch (Exception ex)
                            {
                                Logger?.LogInformation("KeyValuePair For Loop"+ex+ex.Message);
                            }
                        }
                    }
                    else {
                        Logger?.LogInformation("PaymentPlugin: status.Item2 is null: TRUE");
                    }

                    var transactionDateStr = GetValue("transactionDate", status.Item2) ?? string.Empty;
                    DateTime transactionDateTime = DateTime.Now;
                    if(string.IsNullOrEmpty(transactionDateStr)) Logger?.LogWarning("PaymentPlugin: transactionDate is null or empty");

                        bool isValid = DateTime.TryParseExact(
                            transactionDateStr,
                            "dd-MM-yyyy hh:mm tt",          // expected date format
                            CultureInfo.InvariantCulture,  // avoid culture issues
                            DateTimeStyles.None,           // no special parsing rules
                            out transactionDateTime        // output variable
                        );

                        if (!isValid) Logger?.LogInformation("PaymentPlugin: transaction date time is not valid");
                   
                        var request = new DeviceCheckoutCompleteRequest
                        {
                            TransactionId = TransactionId,
                            Amount = Convert.ToDecimal(GetValue("amount", status.Item2) ?? "0.0"),
                            Status = GetTransactionStatus(GetValue("status", status.Item2) ?? string.Empty),
                            StatusDate = TerminalData.DataApi.StoreUser.TimeUserToUtc(transactionDateTime),
                            LastFour = (GetValue("accountNumber", status.Item2) ?? string.Empty),
                            Bin = (GetValue("bin", status.Item2) ?? string.Empty),
                            CardType = GetCardType(GetValue("cardType", status.Item2) ?? string.Empty),
                            TransactionType = TransactionType.Sale,
                            SignatureRequired = Convert.ToBoolean(GetValue("signatureRequired", status.Item2) ?? string.Empty),
                            Crypto = GetValue("cryptoName", status.Item2) ?? string.Empty,
                            ApprovalNumber = GetValue("approvalNumber", status.Item2) ?? string.Empty,
                            SequenceNumber = GetValue("transactionId", status.Item2) ?? string.Empty,
                            HostResponseCode = GetValue("hostCode", status.Item2) ?? string.Empty,
                            HostResponseMessage = GetValue("hostMessage", status.Item2) ?? string.Empty,
                            TicketNumber = GetValue("ticket", status.Item2) ?? string.Empty,
                            ApplicationIdentifier = GetValue("applicationIdentifier", status.Item2) ?? string.Empty,
                            ApplicationLabel = GetValue("applicationLabel", status.Item2) ?? string.Empty,
                            Entry = GetValue("cardTransactionEntry", status.Item2) ?? string.Empty
                        };

                    DeviceCheckOutComplete(status.Item1, request);
                    return;
                }

                if (status.Item1.Equals("TIMEOUT"))
                 {
                    Logger?.LogWarning("PaymentPlugin: ReceiveStatus TIMEOUT received - closing dialog");
                    CloseDismiss();
                    return;
                }

                SendMessageToIFrame(status.Item1);

            }
        }
        catch(Exception ex)
        {
            Logger?.LogError(ex, "PaymentPlugin: Receive Status: Exception in ReceiveStatus"+ex.Message);
        }
    }

    private void Print(string key, string value) => Console.WriteLine($"{key}:{value}");

    private PaymentMethodSubType GetCardType(string type)
    {
        if (string.IsNullOrEmpty(type)) return PaymentMethodSubType.Unknown;

        var cardType = type.ToLowerInvariant().Trim();
        if (cardType.Contains("visa")) return PaymentMethodSubType.Visa;
        if (cardType.Contains("master") || cardType.Contains("mc")) return PaymentMethodSubType.Mc;
        if (cardType.Contains("discover") || cardType.Contains("disc")) return PaymentMethodSubType.Disc;
        if (cardType.Contains("amex") || cardType.Contains("american express") || cardType.Contains("amx")) return PaymentMethodSubType.Amx;
        if (cardType.Contains("jcb")) return PaymentMethodSubType.Jcb;
        if (cardType.Contains("diner")) return PaymentMethodSubType.Diner;
        if (cardType.Contains("cup") || cardType.Contains("unionpay")) return PaymentMethodSubType.Cup;
        if (cardType.Contains("maestro")) return PaymentMethodSubType.Maestro;
        Logger?.LogDebug("PaymentPlugin: Unrecognized card type: {CardType}", type);
        return PaymentMethodSubType.Unknown;
    }

    private TransactionStatus GetTransactionStatus(string status) =>
        status switch
        {
            "Unknown" => TransactionStatus.Unknown,
            "Pending" => TransactionStatus.Pending,
            "Success" => TransactionStatus.Success,
            "Void" => TransactionStatus.Void,
            "Error" => TransactionStatus.Error,
            "Declined" => TransactionStatus.Declined,
            "Chargeback" => TransactionStatus.Chargeback,
            "ECheckChargeback" => TransactionStatus.ECheckChargeback,
            _ => TransactionStatus.Unknown
        };

    private async void DeviceCheckOutComplete(string status, DeviceCheckoutCompleteRequest request)
    {
        Logger?.LogInformation("PaymentPlugin: DeviceCheckOutComplete called for TransactionId={TransactionId}", request.TransactionId);
        var response = await TerminalData.DataApi.CartDeviceCheckoutComplete(request);

        if (response.IsSuccess)
        {
            Logger?.LogInformation("PaymentPlugin: DeviceCheckOutComplete Success for TransactionId={TransactionId}", request.TransactionId);

            var data = response.Data;
            if (data != null)
            {
                MobyBatchId = data.BatchId;
                Logger?.LogInformation("PaymentPlugin: DeviceCheckOutComplete Success for BatchId={TransactionId}", MobyBatchId);

                SendMessageToIFrame(status, data.BatchId);
            }
        }
        else if (response.IsError)
        {
            Logger?.LogWarning("PaymentPlugin: DeviceCheckOutComplete returned error: {Error}", response.Error.Message);
            SendMessageToIFrame(status);
            ShowMessage(response.Error.Message, Severity.Warning, Icons.Material.Outlined.Info);
        }
        IsDeviceCheckedOut = false; // reset
    }

    private string GetValue(string key, IDictionary<string, string>? data)
    {
      
        if (string.IsNullOrEmpty(key) || data is null) return string.Empty;
        var dataValue = data.TryGetValue(key, out var value) ? value?.ToString() ?? string.Empty : string.Empty;
        Logger?.LogWarning($"PaymentPlugin: GetValue called for {key}==={dataValue}");
        return dataValue;
    }

    // Helper to deserialize paymentPreload.info()
    private sealed class PaymentPreloadInfo
    {
        public bool has { get; set; }
        public string? url { get; set; }
        public long ageMs { get; set; }
        public bool mounted { get; set; }
    }
}

/// <summary>
/// Data structure for cached payment tokens
/// </summary>
public class CachedTokenData
{
    public string UserToken { get; set; } = string.Empty;
    public string ConfigToken { get; set; } = string.Empty;
    public string PluginUrl { get; set; } = string.Empty;
    public string BasePluginUrl { get; set; } = string.Empty;
    public DateTime CacheTime { get; set; }
}
