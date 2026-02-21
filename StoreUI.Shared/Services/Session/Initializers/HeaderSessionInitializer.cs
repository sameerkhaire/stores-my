using StoreUI.Pages.Interfaces.Session;

namespace StoreUI.Pages.Services.Session.Initializers;

/// <summary>
/// Provides session initialization logic for header state.
/// </summary>
/// <param name="sharedHeaderStateService">The shared header state service.</param>
internal class HeaderSessionInitializer(SharedHeaderStateService sharedHeaderStateService) : ISessionInitializer
{
    public SessionInitializeOrder Order => SessionInitializeOrder.HeaderInitialize;

    public bool IsInitialized => sharedHeaderStateService.IsInitialized;

    public async Task InitializeAsync()
    {
        await sharedHeaderStateService.InitializeHeaderAsync();
    }

    public async Task TeardownAsync() => sharedHeaderStateService.Clear();
}
