namespace StoreUI.Pages.Pages.CommonComponents.DashboardLayout;

/// <summary>
/// Represents the state management interface for widgets in the dashboard layout.
/// </summary>
public interface IWidgetState
{
    /// <summary>
    /// Registers an event handler for a specific event key.
    /// </summary>
    /// <param name="key">The event key to associate with the handler.</param>
    /// <param name="handler">The handler to invoke when the event is triggered.</param>
    void RegisterEvent(string key, Func<Task> handler);

    /// <summary>
    /// Unregisters a previously registered event handler for a specific event key.
    /// </summary>
    /// <param name="key">The event key to remove the handler from.</param>
    /// <param name="handler">The handler to be removed.</param>
    void UnregisterEvent(string key, Func<Task> handler);

    /// <summary>
    /// Synchronously triggers all registered event handlers for the specified event key.
    /// </summary>
    /// <param name="key">The event key whose handlers should be triggered.</param>
    void TriggerEvent(string key);
    
    /// <summary>
    /// Asynchronously triggers all registered event handlers for the specified event key.
    /// Handlers are executed sequentially; each handler completes before the next begins.
    /// </summary>
    /// <param name="key">The event key whose handlers should be triggered.</param>
    /// <returns>A task representing the asynchronous operation.</returns>
    Task TriggerEventAsync(string key);
    
    /// <summary>
    /// Retrieves the state value associated with the specified key.
    /// </summary>
    /// <typeparam name="T">The type of the state value.</typeparam>
    /// <param name="key">The key of the state value to retrieve.</param>
    /// <returns>The state value if found; otherwise, the default value of type T.</returns>
    T? GetState<T>(string key);
    
    /// <summary>
    /// Sets the state value for the specified key.
    /// </summary>
    /// <typeparam name="T">The type of the state value.</typeparam>
    /// <param name="key">The key to associate with the state value.</param>
    /// <param name="value">The value to set.</param>
    void SetState<T>(string key, T value);
}