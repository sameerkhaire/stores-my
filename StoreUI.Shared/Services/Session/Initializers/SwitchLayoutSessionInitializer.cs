using StoreUI.Pages.Interfaces;
using StoreUI.Pages.Interfaces.Session;

namespace StoreUI.Pages.Services.Session.Initializers;

/// <summary>
/// Provides session initialization logic for switch layout.
/// </summary>
/// <param name="switchLayoutService">The switch layout service.</param>
internal class SwitchLayoutSessionInitializer(ISwitchLayoutService switchLayoutService) : ISessionInitializer
{
    public SessionInitializeOrder Order => SessionInitializeOrder.SwitchLayoutInitialize;

    public bool IsInitialized => switchLayoutService.IsInitialized;

    public async Task InitializeAsync()
    {
        await switchLayoutService.InitialiseAsync();
    }

    public async Task TeardownAsync() => switchLayoutService.Clear();
}
