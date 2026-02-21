using Microsoft.JSInterop;

namespace StoreUI.Pages.Services.Inactivity;

/// <summary>
/// JavaScript-backed activity event source.
/// </summary>
public class JsActivityEventSource(IJSRuntime js) : IActivityEventSource, IAsyncDisposable
{
    private IJSObjectReference? _module;
    private DotNetObjectReference<JsActivityEventSource>? _selfRef;
    private bool _initialized;

    /// <summary>
    /// Raised when activity is observed by the JS event listeners.
    /// </summary>
    public event Action? Activity;

    /// <summary>
    /// Called from JS via <c>DotNet.invokeMethodAsync</c> when an activity event occurs.
    /// This method simply forwards the notification to subscribers of <see cref="Activity"/>.
    /// </summary>
    [JSInvokable]
    public void OnJsActivity() => Activity?.Invoke();

    /// <summary>
    /// Initialize the JS module and wire up browser event listeners using the provided options.
    /// </summary>
    /// <param name="options">Options that control which DOM events to observe and debounce interval.</param>
    public async Task InitializeAsync(InactivityOptions options)
    {
        try
        {
            if (_initialized) return;
            
            _module = await js.InvokeAsync<IJSObjectReference>("import", "./js/inactivity/jsActivityEventSource.js");

            _selfRef = DotNetObjectReference.Create(this);

            await _module.InvokeVoidAsync("init",
                _selfRef,
                options.Events,
                options.DebounceMs);

            _initialized = true;
        }
        catch (Exception e)
        {
            Console.WriteLine(e);
        }
    }

    /// <summary>
    /// Starts the JS event listeners.
    /// </summary>
    public async Task<bool> StartAsync()
    {
        if (_module is null)
            return false;

        await _module.InvokeVoidAsync("start");
        return true;
    }

    /// <summary>
    /// Stops the JS event listeners.
    /// </summary>
    public async Task StopAsync()
    {
        if (_module is null) return;
        await _module.InvokeVoidAsync("stop");
    }

    /// <summary>
    /// Dispose the JS resources and remove listeners when the service is disposed.
    /// </summary>
    public async ValueTask DisposeAsync()
    {
        try
        {
            if (_module is not null)
            {
                await _module.InvokeVoidAsync("dispose");
                await _module.DisposeAsync();
            }
        }
        catch
        {
            /* no-op */
        }
        finally
        {
            _selfRef?.Dispose();
            _module = null;
        }
    }
}