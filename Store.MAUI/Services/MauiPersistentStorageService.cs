using System.Text.Json;
using StoreUI.Pages.Interfaces;

namespace Store.MAUI.Services;

public class MauiPersistentStorageService : IAppPersistentStorageService
{
    public async Task SetItemAsync<T>(string key, T value)
    {
        try
        {
            var jsonString = JsonSerializer.Serialize(value);
            await SecureStorage.SetAsync(key, jsonString);
        }
        catch (Exception e)
        {
            Console.WriteLine(e);
        }
    }

    public async Task<T?> GetItemAsync<T>(string key)
    {
        try
        {
            var jsonString = await SecureStorage.GetAsync(key);
            return jsonString == null ? default : JsonSerializer.Deserialize<T>(jsonString);
        }
        catch (Exception e)
        {
            Console.WriteLine(e);
            return default;
        }
    }

    public async Task RemoveItemAsync(string key)
    {
        try
        {
            SecureStorage.Remove(key);
            await Task.CompletedTask;
        }
        catch (Exception e)
        {
            Console.WriteLine(e);
        }
    }

    public Task ClearAsync()
    {
        try
        {
            SecureStorage.RemoveAll();
        }
        catch (Exception ex)
        {
            Console.WriteLine(ex);
        }

        return Task.CompletedTask;
    }
}