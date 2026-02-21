namespace StoreUI.Pages.Pages.CommonComponents.DashboardLayout;

/// <summary>
/// Represents the state management for widgets in the dashboard layout.
/// Provides storage for event handlers and state values.
/// </summary>
public class WidgetState : IWidgetState
{
    /// <summary>
    /// Stores event handlers grouped by event key.
    /// </summary>
    private readonly Dictionary<string, List<Func<Task>>> _events = new();

    /// <summary>
    /// Stores state values associated with their keys.
    /// </summary>
    private readonly Dictionary<string, object> _states = new();

    /// <summary>
    /// Registers an asynchronous event handler for a specific event key.
    /// </summary>
    /// <param name="key">The event key to associate with the handler.</param>
    /// <param name="handler">The asynchronous handler to invoke when the event is triggered.</param>
    public void RegisterEvent(string key, Func<Task> handler)
    {
        if (!_events.ContainsKey(key))
            _events[key] = [];
        _events[key].Add(handler);
    }

    /// <summary>
    /// Synchronously triggers all registered event handlers for the specified event key.
    /// </summary>
    /// <param name="key">The event key whose handlers should be triggered.</param>
    public void TriggerEvent(string key)
    {
        if (_events.TryGetValue(key, out var handlers))
        {
            foreach (var handler in handlers.OfType<Func<Task>>())
            {
                handler.Invoke();
            }
        }
    }

    /// <summary>
    /// Asynchronously triggers all registered event handlers for the specified event key.
    /// Handlers are executed sequentially; each handler completes before the next begins.
    /// </summary>
    /// <param name="key">The event key whose handlers should be triggered.</param>
    public async Task TriggerEventAsync(string key)
    {
        if (_events.TryGetValue(key, out var handlers))
        {
            foreach (var handler in handlers.OfType<Func<Task>>())
            {
                await handler.Invoke();
            }
        }
    }

    /// <summary>
    /// Unregisters a previously registered event handler for a specific event key.
    /// </summary>
    /// <param name="key">The event key to remove the handler from.</param>
    /// <param name="handler">The handler to be removed.</param>
    public void UnregisterEvent(string key, Func<Task> handler)
    {
        if (_events.TryGetValue(key, out var value))
            value.Remove(handler);
    }

    /// <summary>
    /// Sets the state value for the specified key.
    /// </summary>
    /// <typeparam name="T">The type of the state value.</typeparam>
    /// <param name="key">The key to associate with the state value.</param>
    /// <param name="value">The value to set.</param>
    public void SetState<T>(string key, T value) => _states[key] = value!;

    /// <summary>
    /// Retrieves the state value associated with the specified key.
    /// </summary>
    /// <typeparam name="T">The type of the state value.</typeparam>
    /// <param name="key">The key of the state value to retrieve.</param>
    /// <returns>The state value if found; otherwise, the default value of type T.</returns>
    public T? GetState<T>(string key) => _states.TryGetValue(key, out var val) ? (T)val : default;
}