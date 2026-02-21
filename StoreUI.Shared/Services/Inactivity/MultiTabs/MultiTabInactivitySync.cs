using Microsoft.JSInterop;

namespace StoreUI.Pages.Services.Inactivity.MultiTabs;

public class MultiTabInactivitySync(IJSRuntime js) : IMultiTabInActivitySync
{
    private const string ModulePath = "./js/inactivity/multiTabInactivity.js";
    private IJSObjectReference? _module;
    private DotNetObjectReference<MultiTabInactivitySync>? _dotNetRef;
    private Action? _externalActivityCallback;
    private bool _initialized;

    public async Task InitializeAsync(Action externalActivityCallback)
    {
        if (_initialized || !OperatingSystem.IsBrowser())
            return;

        _externalActivityCallback = externalActivityCallback;
        _module = await js.InvokeAsync<IJSObjectReference>("import", ModulePath);
        _dotNetRef = DotNetObjectReference.Create(this);
        await _module.InvokeVoidAsync("initInactivitySync", _dotNetRef);
        _initialized = true;
    }

    public async Task BroadcastActivityAsync()
    {
        if (!_initialized || _module is null)
            return;

        await _module.InvokeVoidAsync("broadcastActivity");
    }

    [JSInvokable(nameof(OnExternalActivity))]
    public void OnExternalActivity(string isoUtc)
    {
        _externalActivityCallback?.Invoke();
    }

    public async ValueTask DisposeAsync()
    {
        try
        {
            if (_module is not null)
            {
                await _module.InvokeVoidAsync("disposeInactivitySync");
                await _module.DisposeAsync();
            }
        }
        catch
        {
            /* ignore */
        }

        _dotNetRef?.Dispose();
    }
}