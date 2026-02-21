namespace StoreUI.Pages.Interfaces;

/// <summary>
/// Defines a cross-platform abstraction for persistent key-value storage used to manage application data across sessions.
/// </summary>
public interface IAppPersistentStorageService
{
    /// <summary>
    /// Stores a value with the specified key in the platform-specific storage.
    /// </summary>
    /// <typeparam name="T">The type of value to store</typeparam>
    /// <param name="key">The unique identifier for the stored value</param>
    /// <param name="value">The value to store</param>
    Task SetItemAsync<T>(string key, T value);

    /// <summary>
    /// Stores a value with the specified key in the platform-specific storage.
    /// </summary>
    /// <typeparam name="T">The type of value to store</typeparam>
    /// <param name="key">The unique identifier for the stored value</param>
    /// <returns>The stored value if found; otherwise, default value of T</returns>
    Task<T?> GetItemAsync<T>(string key);

    /// <summary>
    /// Removes a value with the specified key from the platform-specific storage.
    /// </summary>
    /// <param name="key">The unique identifier of the value to remove</param>
    Task RemoveItemAsync(string key);

    ///<summary>
    /// Clears all stored values from the platform-specific storage.
    /// </summary>
    Task ClearAsync();
}
