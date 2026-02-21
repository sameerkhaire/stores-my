using Microsoft.Extensions.Options;
using StoreUI.Pages.Services.Inactivity.MultiTabs;

namespace StoreUI.Pages.Services.Inactivity;

/// <summary>
/// Tracks user inactivity and raises events when activity is observed, a warning
/// threshold is reached, or a timeout occurs.
/// </summary>
public class InactivityService : IInactivityService, IInactivityConfigurator, IDisposable
{
    private readonly IActivityEventSource _eventSource;
    private readonly IOptionsMonitor<InactivityOptions> _optionsMonitor;
    private readonly IMultiTabInActivitySync? _multiTabSync;

    private InactivityOptions _options;
    private Timer? _timer;
    private DateTimeOffset _lastActivityUtc;
    private bool _warned;

    private const int DefaultCheckIntervalMs = 1000;

    /// <summary>
    /// Raised whenever user activity is observed. Subscribers can use this to
    /// cancel warnings or update UI.
    /// </summary>
    public event Action? Activity;

    /// <summary>
    /// Raised once when the configured warning window is reached. The provided
    /// <see cref="TimeSpan"/> indicates the remaining time until timeout.
    /// </summary>
    public event Action<TimeSpan>? Warning;

    /// <summary>
    /// Raised when the configured inactivity timeout is reached.
    /// </summary>
    public event Action? Timeout;

    /// <summary>
    /// True if the inactivity tracker is currently running.
    /// </summary>
    public bool IsRunning { get; private set; }

    /// <summary>
    /// Returns the remaining time until timeout from now. Returns <see cref="TimeSpan.Zero"/>
    /// when the timeout has already been reached.
    /// </summary>
    public TimeSpan Remaining
    {
        get
        {
            var inactive = DateTimeOffset.UtcNow - _lastActivityUtc;
            var remaining = _options.Timeout - inactive;
            return remaining <= TimeSpan.Zero ? TimeSpan.Zero : remaining;
        }
    }

    public InactivityService(
        IActivityEventSource eventSource,
        IOptionsMonitor<InactivityOptions> optionsMonitor,
        IMultiTabInActivitySync? multiTabSync = null)
    {
        _eventSource = eventSource;
        _optionsMonitor = optionsMonitor;
        _multiTabSync = multiTabSync;

        _options = optionsMonitor.CurrentValue;
        _lastActivityUtc = DateTimeOffset.UtcNow;

        _optionsMonitor.OnChange(OnOptionsChanged);
        _eventSource.Activity += OnActivityObserved;
    }

    /// <summary>
    /// Starts the inactivity tracker.
    /// </summary>
    public async Task StartAsync()
    {
        if (IsRunning || !_options.Enabled) return;

        await EnsureEventSourceInitializedAsync();

        //Multi-tab sync
        if (_multiTabSync is not null && _options.MultiTabSync)
            await _multiTabSync.InitializeAsync(OnExternalActivity);

        _lastActivityUtc = DateTimeOffset.UtcNow;
        _warned = false;

        var isStarted = await _eventSource.StartAsync();

        if (!isStarted)
            return;
        
        _timer = new Timer(OnTick,
            state: null,
            dueTime: TimeSpan.FromSeconds(1),
            period: TimeSpan.FromMilliseconds(DefaultCheckIntervalMs));
        
        IsRunning = true;
    }

    /// <summary>
    /// Stops the inactivity tracker and event source listeners.
    /// </summary>
    public async Task StopAsync()
    {
        if (!IsRunning) return;

        _timer?.Dispose();
        _timer = null;
        IsRunning = false;

        await _eventSource.StopAsync();
    }

    /// <summary>
    /// Reset the inactivity timer as if an activity was observed right now.
    /// Also clears any previously raised warning state.
    /// </summary>
    public void Reset()
    {
        _lastActivityUtc = DateTimeOffset.UtcNow;
        _warned = false;
        Activity?.Invoke();
        _ = BroadcastActivityAsync();
    }

    /// <summary>
    /// Set a new inactivity timeout value.
    /// </summary>
    /// <param name="timeout">New timeout interval.</param>
    /// <param name="resetTimer">If true, reset the last-activity timestamp to now.</param>
    public void SetTimeout(TimeSpan timeout, bool resetTimer = true)
    {
        _options.Timeout = timeout;
        _warned = false;

        if (resetTimer)
            _lastActivityUtc = DateTimeOffset.UtcNow;
    }

    private async Task EnsureEventSourceInitializedAsync()
    {
        try
        {
            await _eventSource.InitializeAsync(_options);
        }
        catch (Exception ex)
        {
            Console.WriteLine(ex.Message);
        }
    }

    private void OnOptionsChanged(InactivityOptions newOptions)
    {
        _options = newOptions;
        _warned = false;

        if (!_options.Enabled)
        {
            _ = StopAsync();
            return;
        }

        if (_options.AutoStart && !IsRunning)
            _ = StartAsync();
    }

    private void OnActivityObserved()
    {
        _lastActivityUtc = DateTimeOffset.UtcNow;
        if (_warned) _warned = false;
        Activity?.Invoke();
        _ = BroadcastActivityAsync();
    }

    private void OnExternalActivity()
    {
        // External tab activity
        _lastActivityUtc = DateTimeOffset.UtcNow;
        if (_warned) _warned = false;
        Activity?.Invoke();
    }

    private Task BroadcastActivityAsync()
        => _multiTabSync != null && OperatingSystem.IsBrowser()
            ? _multiTabSync.BroadcastActivityAsync()
            : Task.CompletedTask;

    private void OnTick(object? obj)
    {
        if (!IsRunning) return;

        var now = DateTimeOffset.UtcNow;
        var inactive = now - _lastActivityUtc;

        if (inactive >= _options.Timeout)
        {
            try
            {
                Timeout?.Invoke();
            }
            catch
            {
                /* user code */
            }

            _ = StopAsync();
            return;
        }

        var warnAt = _options.Timeout - _options.WarningBeforeTimeout;

        if (_warned || _options.WarningBeforeTimeout <= TimeSpan.Zero || inactive < warnAt)
            return;

        _warned = true;
        var remaining = _options.Timeout - inactive;
        try
        {
            Warning?.Invoke(remaining <= TimeSpan.Zero ? TimeSpan.Zero : remaining);
        }
        catch
        {
            // ignored
        }
    }

    /// <summary>
    /// Disposes the service, stopping it if running and cleaning up resources.
    /// </summary>
    public void Dispose()
    {
        _ = StopAsync();
        _timer?.Dispose();
        _timer = null;
        _eventSource.Activity -= OnActivityObserved;
    }
}