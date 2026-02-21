namespace StoreUI.Pages.App;

/// <summary>
/// Provides data for state change events, including the key and old/new values.
/// </summary>
/// <param name="key">The key identifying the state that changed.</param>
/// <param name="oldValue">The previous value of the state.</param>
/// <param name="newValue">The new value of the state.</param>
public sealed class StateChangedEventArgs(
    string key,
    object? oldValue,
    object? newValue) : EventArgs
{
    /// <summary>
    /// Gets the key identifying the state that changed.
    /// </summary>
    public string Key { get; } = key;

    /// <summary>
    /// Gets the previous value of the state.
    /// </summary>
    public object? OldValue { get; } = oldValue;

    /// <summary>
    /// Gets the new value of the state.
    /// </summary>
    public object? NewValue { get; } = newValue;
}