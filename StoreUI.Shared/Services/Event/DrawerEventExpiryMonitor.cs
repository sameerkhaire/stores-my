using Common.Utility.Comparers.Events;
using Common.Utility.Models;
using StoreApi;
using StoreInterface;
using StoreInterface.Models.Drawer;
using StoreInterface.Models.Event;
using StoreUI.Pages.Interfaces;
using StoreUI.Pages.Services.Drawer;

namespace StoreUI.Pages.Services.Event;

/// <summary>
/// Watches the currently active drawer for an associated event and schedules a one-shot timer to notify
/// when that event expires.
/// </summary>
/// <remarks>
/// IMPORTANT: This class must be used after user is authenticated and <see cref="StoreUser"/> is available,
/// </remarks>
public class DrawerEventExpiryMonitor : IEventExpiryMonitor
{
    private readonly IDrawerService _drawerService;
    private readonly ITimerService _timerService;

    private readonly EventModelComparer _cmp = new();
    private Guid _expiryTimerId;
    private string? _eventId;
    private bool _disposed;
    private EventModel? _eventModel;

    private const string TerminalConfigKey = "DrawerEventInformation";

    /// <summary>
    /// Gets the currently monitored event model, or <c>null</c> when not monitoring.
    /// </summary>
    public EventModel? MonitoredEvent => _eventModel;

    /// <summary>
    /// Gets a value indicating whether an event is currently being monitored.
    /// </summary>
    public bool IsMonitoring => _eventModel != null;

    /// <summary>
    /// Raised when a monitored event has expired and should be shown to the user.
    /// </summary>
    public event Action<EventModel>? EventExpired;

    public event Action<EventModel?>? EventChanged;

    public DrawerEventExpiryMonitor(IDrawerService drawerService, ITimerService timerService)
    {
        _drawerService = drawerService;
        _timerService = timerService;
        _drawerService.DrawerStateChanged += OnDrawerChanged;

        _ = StartOrUpdateAsync(_drawerService.CurrentDrawer);
    }

    private void OnDrawerChanged(DrawerStateChangeArgs args)
        => _ = StartOrUpdateAsync(args.Current);

    /// <summary>
    /// Start or update the monitoring state based on the provided drawer model's event id.
    /// </summary>
    /// <param name="currentDrawer">The current drawer model to base monitoring on.</param>
    public async Task StartOrUpdateAsync(DrawerModel? currentDrawer)
    {
        if (_disposed)
            return;

        // No drawer or no event -> stop
        if (currentDrawer is null || string.IsNullOrWhiteSpace(currentDrawer.EventId))
        {
            Stop();
            return;
        }

        var res = await TerminalData.DataApi.EventGet(new EventIdRequest { EventId = currentDrawer.EventId });

        if (!res.IsSuccess || res.Data == null)
            return;

        // Same event data already monitoring
        if (_cmp.Equals(_eventModel, res.Data))
            return;

        // Event changed, stop previous 
        Stop(silent: true);

        _eventId = res.Data.EventId;
        _eventModel = res.Data;
        EventChanged?.Invoke(_eventModel);

        // Immediate expiry check
        var tenantNow = TenantNow();
        if (IsExpired(_eventModel, tenantNow))
        {
            await MaybeRaiseOnceAsync(_eventModel);
            return;
        }

        var expiryAtTenant = ComputeExpiryInstantTenant(_eventModel, tenantNow);

        // No expiry -> No timer
        if (expiryAtTenant == null)
            return;

        var delay = (DateTime)expiryAtTenant - tenantNow;

        if (delay < TimeSpan.Zero)
            delay = TimeSpan.Zero;
        
        //TODO : Remove in future
        Console.WriteLine($"[DrawerEventExpiryMonitor] StartOrUpdateAsync - scheduling expiry for {_eventId} at {expiryAtTenant} (delay {delay})");

        _expiryTimerId = _timerService.ScheduleOneShot(delay, async () =>
        {
            var tn = TenantNow();
            if (_eventModel != null && IsExpired(_eventModel, tn))
                await MaybeRaiseOnceAsync(_eventModel);
        });
    }
    
    /// <summary>
    /// Refreshes the monitor by re-evaluating the currently active drawer.
    /// </summary>
    public Task RefreshAsync() => StartOrUpdateAsync(_drawerService.CurrentDrawer);

    private static DateTime TenantNow()
    {
        var utc = DateTime.UtcNow;
        return TerminalData.DataApi.StoreUser.TimeUtcToUser(utc);
    }

    private static bool IsExpired(EventModel ev, DateTime tenantNow)
    {
        var today = tenantNow.Date;
        var nowTime = TimeOnly.FromDateTime(tenantNow);
        var endDateTenant = ev.EndDate.HasValue
            ? TerminalData.DataApi.StoreUser.TimeUtcToUser(ev.EndDate.Value)
            : (DateTime?)null;

        // No end date and no end time -> never expires
        if (endDateTenant == null && ev.EndTime == null)
            return false;

        // Event date is in the past -> expired
        if (endDateTenant != null && endDateTenant.Value.Date < today)
            return true;

        // BOTH EndDate and EndTime provided
        if (endDateTenant != null && ev.EndTime.HasValue)
        {
            if (endDateTenant.Value.Date == today)
            {
                var dailyEnd = today.Add(ev.EndTime.Value.ToTimeSpan());
                var finalEnd = endDateTenant.Value;
                var cutoff = dailyEnd < finalEnd ? dailyEnd : finalEnd;
                return tenantNow >= cutoff;
            }
            
            // Not on final day yet: fall back to daily EndTime rule
            if (nowTime >= ev.EndTime.Value)
                return true;
        }
        
        // ONLY daily EndTime
        if (ev.EndTime.HasValue)
            return nowTime >= ev.EndTime.Value;

        // ONLY EndDate (with its time-of-day) remaining
        if (endDateTenant != null && endDateTenant.Value.Date == today)
        {
            var endTimeOfDay = TimeOnly.FromTimeSpan(endDateTenant.Value.TimeOfDay);
            if (nowTime >= endTimeOfDay)
                return true;
        }

        return false;
    }

    private static DateTime? ComputeExpiryInstantTenant(EventModel ev, DateTime tenantNow)
    {
        // If already expired, return now
        if (IsExpired(ev, tenantNow))
            return tenantNow;

        // No end date and no end time -> never expires
        if (ev.EndDate == null && ev.EndTime == null)
            return null;

        var today = tenantNow.Date;

        var endDateTenant = ev.EndDate.HasValue
            ? TerminalData.DataApi.StoreUser.TimeUtcToUser(ev.EndDate.Value)
            : (DateTime?)null;

        // Both EndDate & EndTime
        if (endDateTenant != null && ev.EndTime.HasValue)
        {
            // End date is today
            if (endDateTenant.Value.Date == today)
            {
                var dailyEnd = today.Add(ev.EndTime.Value.ToTimeSpan());
                var finalEnd = endDateTenant.Value;
                var cutoff = dailyEnd < finalEnd ? dailyEnd : finalEnd;
                return cutoff < tenantNow ? tenantNow : cutoff;
            }

            // Before final day: next daily EndTime today
            var candidate = today.Add(ev.EndTime.Value.ToTimeSpan());
            return candidate < tenantNow ? tenantNow : candidate;
        }

        // Only EndTime
        if (ev.EndTime.HasValue)
        {
            var candidate = today.Add(ev.EndTime.Value.ToTimeSpan());
            return candidate < tenantNow ? tenantNow : candidate;
        }

        // Only EndDate (with time-of-day)
        if (endDateTenant != null)
        {
            var endDay = endDateTenant.Value.Date;
            if (endDay > today)
            {
                return endDateTenant.Value; // future final moment
            }

            // Same day (IsExpired already checked)
            var candidate = endDateTenant.Value;
            return candidate < tenantNow ? tenantNow : candidate;
        }

        // Fallback never expires
        return null;
    }

    private static async Task<bool> AlreadyShownTodayAsync(string eventId, DateTime tenantNow)
    {
        var cfg = await TerminalData.DataApi.TerminalConfigGet<DrawerEventInfoModel>(TerminalConfigKey);

        if (cfg is { IsSuccess: true, Data: not null })
        {
            var d = cfg.Data;
            if (d.EventId == eventId && d is { IsEventExpireyConfirmed: true, EventExpiryShownDate: not null })
            {
                // Convert stored timestamp (which may be UTC) into tenant local before date compare
                var shownTenant = TerminalData.DataApi.StoreUser.TimeUtcToUser(
                    d.EventExpiryShownDate.Value.Kind == DateTimeKind.Unspecified
                        ? DateTime.SpecifyKind(d.EventExpiryShownDate.Value, DateTimeKind.Utc)
                        : d.EventExpiryShownDate.Value);
                
                return shownTenant.Date == tenantNow.Date;
            }
        }

        return false;
    }

    private async Task MaybeRaiseOnceAsync(EventModel ev)
    {
        var nowTenant = TenantNow();
        if (await AlreadyShownTodayAsync(ev.EventId, nowTenant))
            return;

        EventExpired?.Invoke(ev);
    }

    /// <summary>
    /// Confirms that the currently monitored event's expiry has been acknowledged and persists the confirmation
    /// into terminal configuration.
    /// </summary>
    /// <param name="info">A <see cref="DrawerEventInfoModel"/> containing the event id and confirmation flag to save.</param>
    /// <returns>
    /// <c>true</c> when the confirmation was successfully saved; otherwise <c>false</c>.
    /// </returns>
    public async Task<bool> ConfirmExpiryAsync(DrawerEventInfoModel info)
    {
        if (_disposed)
            return false;

        // Not monitoring any event or event id mismatch
        if (_eventModel == null || _eventModel.EventId != info.EventId)
            return false;

        // Already confirmed today
        var nowTenant = TenantNow();
        if (await AlreadyShownTodayAsync(info.EventId, nowTenant))
            return false;

        var response = await TerminalData.DataApi.TerminalConfigSave(info, TerminalConfigKey);
        return response.IsSuccess;
    }

    /// <summary>
    /// Stop monitoring the current event and cancel any scheduled expiry callbacks.
    /// </summary>
    public void Stop(bool silent = false)
    {
        if (_expiryTimerId != Guid.Empty)
        {
            _timerService.Unsubscribe(_expiryTimerId);
            _expiryTimerId = Guid.Empty;
        }

        _eventModel = null;
        _eventId = null;

        if (!silent)
            EventChanged?.Invoke(null);
    }

    /// <summary>
    /// Dispose the monitor: stop monitoring, unsubscribe from drawer change notifications and clear event handlers.
    /// </summary>
    public void Dispose()
    {
        if (_disposed)
            return;

        _disposed = true;
        Stop();
        _drawerService.DrawerStateChanged -= OnDrawerChanged;
        EventExpired = null;
    }
}