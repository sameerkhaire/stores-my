using Blazored.SessionStorage;
using StoreUI.Pages.Interfaces;

namespace Store.WebAssembly.Services;

public class WebStorageService(ISessionStorageService sessionStorageService) : IAppStorageService
{
    public async Task SetItemAsync<T>(string key, T value)
    {
        try
        {
            await sessionStorageService.SetItemAsync(key, value);
        }
        catch (Exception ex)
        {
            Console.WriteLine(ex);
        }
    }

    public async Task<T?> GetItemAsync<T>(string key)
    {
        try
        {
            return await sessionStorageService.GetItemAsync<T>(key);
        }
        catch (Exception ex)
        {
            Console.WriteLine(ex);
            return default;
        }
    }

    public async Task RemoveItemAsync(string key)
    {
        try
        {
            await sessionStorageService.RemoveItemAsync(key);
        }
        catch (Exception ex)
        {
            Console.WriteLine(ex);
        }
    }
    
    public async Task ClearAsync()
    {
        try
        {
            await sessionStorageService.ClearAsync();
        }
        catch (Exception ex)
        {
            Console.WriteLine(ex);
        }
    }
}
