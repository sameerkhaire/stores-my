using StoreApi;
using StoresUI.Shared.Utils;
using StoreUI.Pages.Interfaces;
using StoreUI.Pages.Interfaces.Session;
using StoreUI.Pages.Services.Inactivity;

namespace StoreUI.Pages.Services.Session.Initializers;

/// <summary>
/// Initializes and manages session inactivity handling by configuring timeouts based on Tenant settings.
/// </summary>
/// <remarks>
/// Events for warnings and timeouts are triggered on <see cref="IAppState"/>.
/// Use <see cref="AppConstants.EventKeys.InactivityWarning"/> and <see cref="AppConstants.EventKeys.InactivityTimeout"/> to subscribe to these events.
/// </remarks>
/// <param name="inactivity">The inactivity service used to monitor and signal user inactivity events.</param>
/// <param name="configurator">The configurator responsible for setting inactivity timeout parameters.</param>
/// <param name="appState">The application state manager used to update and trigger state changes in response to inactivity events.</param>
internal class InactivitySessionInitializer(
    IInactivityService inactivity,
    IInactivityConfigurator configurator,
    IAppState appState) : ISessionInitializer
{
    private bool _wired;
    private bool _timeOut;
    private bool _warned;

    public SessionInitializeOrder Order => SessionInitializeOrder.InactivityInitialize;

    public bool IsInitialized => inactivity.IsRunning;

    public async Task InitializeAsync()
    {
        //configure inactivity service
        var timeout = TerminalData.DataApi.StoreUser.TerminalWeb
            ? TerminalData.DataApi.StoreUser.Tenant.Config.WebTimeout
            : TerminalData.DataApi.StoreUser.Tenant.Config.TerminalTimeout;
        configurator.SetTimeout(TimeSpan.FromSeconds(timeout), resetTimer: true);

        if (!_wired)
        {
            inactivity.Timeout += OnTimeout;
            inactivity.Warning += OnWarning;
            inactivity.Activity += OnActivity;
            _wired = true;
        }

        if (!inactivity.IsRunning)
            await inactivity.StartAsync();
        else
            inactivity.Reset();
    }

    public async Task TeardownAsync()
    {
        // Unwire events to avoid leaks
        if (_wired)
        {
            inactivity.Timeout -= OnTimeout;
            inactivity.Warning -= OnWarning;
            inactivity.Activity -= OnActivity;
            _wired = false;
        }

        _timeOut = false;
        _warned = false;
        _ = inactivity.StopAsync();
    }

    private void OnTimeout()
    {
        if (_timeOut)
            return;

        _timeOut = true;
        appState.TriggerEvent(AppConstants.EventKeys.InactivityTimeout);
    }

    private void OnWarning(TimeSpan remaining)
    {
        if (_warned)
            return;

        _warned = true;

        // update app state
        appState.SetState(AppConstants.StateKeys.InactivityWarning, remaining);
        appState.TriggerEvent(AppConstants.EventKeys.InactivityWarning);
    }

    private void OnActivity()
    {
        if (!_timeOut && _warned)
            _warned = false;
    }
}
