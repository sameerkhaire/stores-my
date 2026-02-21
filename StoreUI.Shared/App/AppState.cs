using StoreUI.Pages.Interfaces;

namespace StoreUI.Pages.App;

/// <summary>
/// Manages the application state and implements property change notifications.
/// This class is responsible for maintaining UI-related state across the application.
/// </summary>
public class AppState : IAppState
{
    /// <summary>
    /// Stores event handlers grouped by event key.
    /// </summary>
    private readonly Dictionary<string, List<Func<Task>>> _events = [];

    /// <summary>
    /// Stores state values associated with their keys.
    /// </summary>
    private readonly Dictionary<string, object> _states = [];

    /// <summary>
    /// Event triggered when a state value changes from <see cref="SetState{T}"/>.
    /// </summary>
    /// <remarks>
    /// The string parameter represents the key of the changed state.
    /// </remarks>
    public event EventHandler<StateChangedEventArgs>? StateChanged;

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
    /// <param name="force">Forcefully set the value to the state even if new value is same as old value.</param>
    /// <remarks>
    /// Method will trigger the <see cref="StateChanged"/> event
    /// </remarks>
    public void SetState<T>(string key, T value, bool force = false)
    {
        var hadOld = _states.TryGetValue(key, out var oldObj);
        if (!force && hadOld && EqualityComparer<T>.Default.Equals((T)oldObj!, value))
            return;

        _states[key] = value!;
        StateChanged?.Invoke(this, new StateChangedEventArgs(key, hadOld ? oldObj : null, value));
    }
    
    /// <inheritdoc />
    public void SetState<T>(string key, T value, IEqualityComparer<T> comparer, bool force = false)
    {
        var hadOld = _states.TryGetValue(key, out var oldObj);
        
        if (!force && hadOld && oldObj is T oldVal && comparer.Equals(oldVal, value))
            return;

        _states[key] = value!;
        StateChanged?.Invoke(this, new StateChangedEventArgs(key, hadOld ? oldObj : null, value));
    }

    /// <summary>
    /// Retrieves the state value associated with the specified key.
    /// </summary>
    /// <typeparam name="T">The type of the state value.</typeparam>
    /// <param name="key">The key of the state value to retrieve.</param>
    /// <returns>The state value if found; otherwise, the default value of type T.</returns>
    public T? GetState<T>(string key) => _states.TryGetValue(key, out var val) ? (T)val : default;

    /// <summary>
    /// Clears the state value associated with the specified key.
    /// </summary>
    /// <param name="key">The key of the state value to remove.</param>
    public void ClearState(string key) => _states.Remove(key);
}