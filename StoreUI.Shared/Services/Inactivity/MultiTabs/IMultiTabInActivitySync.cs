namespace StoreUI.Pages.Services.Inactivity.MultiTabs;

public interface IMultiTabInActivitySync : IAsyncDisposable
{
    Task InitializeAsync(Action externalActivityCallback);
    Task BroadcastActivityAsync();
}