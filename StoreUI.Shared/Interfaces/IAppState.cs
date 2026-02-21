using System.ComponentModel;
using StoreUI.Pages.App;

namespace StoreUI.Pages.Interfaces;

public interface IAppState
{
    /// <summary>
    /// Event triggered when a state value changes from <see cref="SetState{T}"/>.
    /// </summary>
    /// <remarks>
    /// The string parameter represents the key of the changed state.
    /// </remarks>
    event EventHandler<StateChangedEventArgs>? StateChanged;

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
    /// <param name="force">Forcefully set the value to the state even if new value is same as old value.</param>
    /// <remarks>
    /// Method will trigger the <see cref="StateChanged"/> event
    /// </remarks>
    void SetState<T>(string key, T value, bool force = false);

    /// <summary>
    /// Sets the state value for the specified key, using a custom equality comparer to determine if the value has changed.
    /// </summary>
    /// <typeparam name="T">The type of the state value.</typeparam>
    /// <param name="key">The key to associate with the state value.</param>
    /// <param name="value">The new value to set for the specified key.</param>
    /// <param name="comparer">An equality comparer used to determine if the new value is different from the existing value.</param>
    /// <param name="force">Forcefully set the value to the state even if new value is same as old value.</param>
    /// <remarks>
    /// This method triggers the <see cref="StateChanged"/> event if the state value changes.
    /// </remarks>
    void SetState<T>(string key, T value, IEqualityComparer<T> comparer, bool force = false);

    /// <summary>
    /// Clears the state value associated with the specified key.
    /// </summary>
    /// <param name="key">The key of the state value to remove.</param>
    void ClearState(string key);
}