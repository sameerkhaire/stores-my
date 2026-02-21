using Blazored.LocalStorage;
using StoreUI.Pages.Interfaces;

namespace Store.WebAssembly.Services;

/// <summary>
/// Provides persistent storage operations using the browser's local storage.
/// </summary>
public class WebPersistentStorageService(
        ILocalStorageService localStorageService) : IAppPersistentStorageService
{
    /// <summary>
    /// Stores an item in persistent storage.
    /// </summary>
    /// <typeparam name="T">The type of the value to store.</typeparam>
    /// <param name="key">The storage key.</param>
    /// <param name="value">The value to store.</param>
    public async Task SetItemAsync<T>(string key, T value)
    {
        try
        {
            await localStorageService.SetItemAsync(key, value);
        }
        catch (Exception ex)
        {
            Console.WriteLine(ex);
        }
    }

    /// <summary>
    /// Retrieves an item from persistent storage.
    /// </summary>
    /// <typeparam name="T">The type of the value to retrieve.</typeparam>
    /// <param name="key">The storage key.</param>
    /// <returns>The value if found; otherwise, the default value for the type.</returns>
    public async Task<T?> GetItemAsync<T>(string key)
    {
        try
        {
            return await localStorageService.GetItemAsync<T>(key);
        }
        catch (Exception ex)
        {
            Console.WriteLine(ex);
            return default;
        }
    }

    /// <summary>
    /// Removes an item from persistent storage.
    /// </summary>
    /// <param name="key">The storage key.</param>
    public async Task RemoveItemAsync(string key)
    {
        try
        {
            await localStorageService.RemoveItemAsync(key);
        }
        catch (Exception ex)
        {
            Console.WriteLine(ex);
        }
    }

    /// <summary>
    /// Clears all items from persistent storage.
    /// </summary>
    public async Task ClearAsync()
    {
        try
        {
            await localStorageService.ClearAsync();
        }
        catch (Exception ex)
        {
            Console.WriteLine(ex);
        }
    }
}
