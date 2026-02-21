using StoreUI.Pages.Interfaces;

namespace Store.MAUI.Services;

public class PrintService : IPrintService
{
    public Task PrintAsync(string divId)
    {
        throw new NotImplementedException();
    }

    public Task PrintAsync()
    {
        throw new NotImplementedException();
    }
    
    public Task PrintUrlAsync(string url)
    {
        return Task.CompletedTask;
    }
    
}