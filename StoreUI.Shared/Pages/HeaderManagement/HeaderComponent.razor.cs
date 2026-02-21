using Common.Utility.Barcode.Policy;
using Common.Utility.Models;
using Microsoft.AspNetCore.Components;
using MudBlazor;
using StoreApi;
using StoreInterface.Models.Event;
using StoresUI.Shared.Resources;
using StoreUI.Pages.Interfaces;
using StoreUI.Pages.Navigation;
using StoreUI.Pages.Pages.Base;
using StoreUI.Pages.Pages.CommonComponents.DashboardLayout;
using StoreUI.Pages.Services;
using System;

namespace StoreUI.Pages.Pages.HeaderManagement;

public partial class HeaderComponent : AuthPageBase
{
    [Inject] private ITimerService? TimerService { get; set; }

    [Inject] private IEventExpiryMonitor? EventExpiryMonitor { get; set; }

    [Parameter] public EventCallback OnSyncButtonClick { get; set; }

    [Parameter] public HeaderConfigurationModel? HeaderData { get; set; }

    [Inject] public PendingBarcodeStore PendingBarcodeStore { get; set; } = default!;

    [CascadingParameter] private MudDialogInstance? MudDialog { get; set; }

    private HeaderConfigurationModel? _headerConfigurationData = new();

    public HeaderConfigurationModel? HeaderConfigurationData
    {
        get => _headerConfigurationData;
        set
        {
            _headerConfigurationData = value;
            InvokeAsync(StateHasChanged);
        }
    }

    private string currentTime = DateTime.Now.ToString("MM/dd/yyyy hh:mm tt");

    private string SalePeriodTime = "";

    // TimerService subscription ids
    private Guid _alignSubId;
    private Guid _minuteSubId;

    public bool IsConnected { get; set; }
    private System.Timers.Timer timer = new();
    [Inject] public IAppStorageService? AppStorageService { get; set; }
    [Inject] HomePageCallbackService? HomePageActionCallback { get; set; }
    [Inject] SharedHeaderStateService? HeaderStateService { get; set; }

    [Inject] IBarcodeHelper BarcodeHelper { get; set; }

    [Inject] protected IWidgetState? WidgetState { get; set; }

    /// <summary>
    /// Opens the hardware drawer.
    /// </summary>
    private void OpenDrawerHardware() => DrawerService?.OpenCashDrawerHardware();

    /// <summary>
    /// Gets a value indicating whether the cash drawer is currently connected and available for use.
    /// </summary>
    public bool IsCashDrawerConnected => DrawerService?.IsCashDrawerConnected == true;

    //Using static values for now
    private string EventName = string.Empty;
    private string EventDurationString = string.Empty;
    private string DailyHoursString = string.Empty;

    public Origin TransformOrigin { get; set; } = Origin.TopCenter;
    public Origin AnchorOrigin { get; set; } = Origin.BottomCenter;

    protected override async Task OnAuthenticatedInitializedAsync()
    {
        await SetNoEvent();
        RegisterEvent();
        SetupHeaderDetails();
    }

    private void RegisterEvent()
    {
        if (DrawerService != null)
        {
            DrawerService.PrinterStateChanged += OnPrinterStateChanged;
        }

        if (EventExpiryMonitor != null)
            EventExpiryMonitor.EventChanged += OnEventChanged;
    }

    /// <summary>
    /// This will return the current tenant time in the format "MM/dd/yyyy hh:mm tt".
    /// </summary>
    /// <returns></returns>
    private string GetCurrentTime()
    {
        var dateTimeLocal = TimeUtcUserToday();
        var dateTimeTenant = TerminalData.DataApi.StoreUser.TimeUtcToUser(dateTimeLocal);
        return dateTimeTenant.ToString("MM/dd/yyyy hh:mm tt");
    }

    // Summary:
    //     Returns a datetime in UTC that is the start of the day in the user's timezone.
    private static DateTime TimeUtcUserToday()
    {
        DateTime dateTime = TerminalData.DataApi.StoreUser.TimeUtcToUser(DateTime.UtcNow);
        DateTime value = new DateTime(dateTime.Year, dateTime.Month, dateTime.Day, dateTime.Hour, dateTime.Minute,
            dateTime.Second, dateTime.Millisecond, DateTimeKind.Unspecified);
        return TerminalData.DataApi.StoreUser.TimeUserToUtc(value);
    }


    /// <summary>
    ///  This method is used to setup the header details like the header configuration data, dashboard layout list, and other related information.
    /// </summary>
    /// <returns></returns>
    private void SetupHeaderDetails()
    {
        if (SharedHeaderStateService != null)
        {
            HeaderStateService.OnHeaderUpdate -= SharedHeaderStateService_OnHeaderUpdate;
            HeaderStateService.OnHeaderUpdate += SharedHeaderStateService_OnHeaderUpdate;
            if (HeaderStateService.HeaderConfigurationData != null)
            {
                UpdateHeaderValues(SharedHeaderStateService.HeaderConfigurationData);
            }
        }
    }

    private void SharedHeaderStateService_OnHeaderUpdate(HeaderConfigurationModel obj)
    {
        UpdateHeaderValues(obj);
    }

    private async void UpdateHeaderValues(HeaderConfigurationModel headerConfigurationModel)
    {
        HeaderConfigurationData = headerConfigurationModel;

        IsConnected = TerminalData.StoreDataStatus.Online;
        HandleCurrentTime();

        await InvokeAsync(StateHasChanged);
    }

    private void HandleCurrentTime()
    {
        if (HeaderConfigurationData is { IsDateTimeVisible: true })
        {
            _ = UpdateTime();
            StartTenantTimer();
        }
        else
        {
            CancelTimerSubscriptions();
        }
    }

    /// <summary>
    /// Opens the barcode scanner from the header using the configured scan policy.
    /// </summary>
    private void OnClickOfScanBarcodeFromHeader()
    {
        var policy = BarcodeScanPolicies.UpcAWithEan13Normalization()
            .WithMessage(Strings.BarcodeFormatUnsupported);

        BarcodeHelper.OpenBarCodeScanner(
            showFilePicker: false,
            onScanOfBarcode: EventCallback.Factory.Create<string>(this, OnHeaderBarcodeScanned),
            policy: policy);
    }

    /// <summary>
    /// Stores the scanned barcode and navigates to Home so it can be consumed and processed.
    /// </summary>
    private async Task OnHeaderBarcodeScanned(string barcode)
    {
        PendingBarcodeStore.Set(barcode);

        await Task.Yield();
        await InvokeAsync(() =>
        {
            NavigationManager?.NavigateTo(Routes.NavRoutes.Home, replace: true);
        });
    }

    private void StartTenantTimer()
    {
        CancelTimerSubscriptions();
        if (TimerService is null)
            return;

        var now = DateTime.Now;

        // Align to next minute
        var msToNextMinute = 60_000 - (now.Second * 1000 + now.Millisecond);

        if (msToNextMinute < 5)
            msToNextMinute = 60_000;

        _alignSubId = TimerService.ScheduleOneShot(
            delay: TimeSpan.FromMilliseconds(msToNextMinute),
            async () =>
            {
                await UpdateTime();

                if (TimerService is null)
                    return;

                _minuteSubId = TimerService.Subscribe(
                    interval: TimeSpan.FromMinutes(1),
                    callback: UpdateTime);
            });
    }

    private void CancelTimerSubscriptions()
    {
        if (_alignSubId != Guid.Empty)
        {
            TimerService?.Unsubscribe(_alignSubId);
            _alignSubId = Guid.Empty;
        }

        if (_minuteSubId != Guid.Empty)
        {
            TimerService?.Unsubscribe(_minuteSubId);
            _minuteSubId = Guid.Empty;
        }
    }

    private async Task UpdateTime()
    {
        currentTime = DateTime.Now.ToString("MM/dd/yyyy hh:mm tt");
        await InvokeAsync(StateHasChanged);
    }

    /// <summary>
    /// This method is called when the sync button is clicked.
    /// </summary>
    private async void OnSyncButtonClicked()
    {
        await OnSyncButtonClick.InvokeAsync();
    }

    /// <summary>
    /// This method is used to dispose the timer when the component is disposed.
    /// </summary>
    protected override void UnregisterEvents()
    {
        base.UnregisterEvents();

        timer.Stop();
        timer.Dispose();
        CancelTimerSubscriptions();

        if (DrawerService != null)
        {
            DrawerService.PrinterStateChanged -= OnPrinterStateChanged;
        }

        if (HeaderStateService != null)
            HeaderStateService.OnHeaderUpdate -= SharedHeaderStateService_OnHeaderUpdate;

        if (EventExpiryMonitor != null)
            EventExpiryMonitor.EventChanged -= OnEventChanged;
    }

    /// <summary>
    /// Set the Default placeholder text
    /// </summary>
    private async Task SetNoEvent()
    {
        EventName = "No Event";
        EventDurationString = "--";
        DailyHoursString = "--";
        await InvokeAsync(StateHasChanged);
    }

    private async Task ApplyEvent(EventModel ev)
    {
        EventName = ev.Name;

        if (ev is { StartDate: not null, EndDate: not null })
        {
            var sd = TerminalData.DataApi.StoreUser.TimeUtcToUser(ev.StartDate.Value)
                .ToString("MM/dd/yyyy hh:mm tt");
            var ed = TerminalData.DataApi.StoreUser.TimeUtcToUser(ev.EndDate.Value)
                .ToString("MM/dd/yyyy hh:mm tt");
            EventDurationString = $"{sd} - {ed}";
        }
        else
            EventDurationString = "--";

        if (ev is { StartTime: not null, EndTime: not null })
            DailyHoursString = $"{ev.StartTime:hh\\:mm tt} - {ev.EndTime:hh\\:mm tt}";
        else
            DailyHoursString = "--";

        await InvokeAsync(StateHasChanged);
    }

    private void OnPrinterStateChanged(object? sender, PrinterStateEventArgs e) => InvokeAsync(StateHasChanged);

    private void OnEventChanged(EventModel? ev)
    {
        if (ev == null)
        {
            _ = SetNoEvent();
            return;
        }

        _ = ApplyEvent(ev);
    }

    private Task<DialogResult?> OnPrinterIconClick() => ShowManagePrinterDialog(string.Empty);
}
