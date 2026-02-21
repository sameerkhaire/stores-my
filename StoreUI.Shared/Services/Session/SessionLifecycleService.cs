using StoreUI.Pages.Interfaces;
using StoreUI.Pages.Interfaces.Session;
using StoreUI.Pages.Services.Drawer;

namespace StoreUI.Pages.Services.Session;

/// <summary>
/// Default implementation of <see cref="ISessionLifecycleService"/> that integrates with the
/// inactivity service, storage services and navigation to manage session start and end.
/// </summary>
/// <param name="authenticationService">Authentication service for auth related tasks</param>
/// <param name="drawerService">Drawer service to clear drawer state on session end</param>
/// <param name="initializers">Collection of session initializers to run on session start</param>
internal class SessionLifecycleService(
    IAuthenticationService authenticationService,
    IDrawerService drawerService,
    IEnumerable<ISessionInitializer> initializers)
    : ISessionLifecycleService
{

    private readonly List<ISessionInitializer> _initializers = [.. initializers.OrderBy(i => i.Order)];

    public bool IsSessionActive => _initializers.All(i => i.IsInitialized);

    /// <summary>
    /// Start or refresh a session.
    /// This stores the auth token, optionally refreshes user data, configures the inactivity timeout,
    /// wires up timeout events and starts or resets the inactivity tracker.
    /// </summary>
    /// <param name="refreshUser">If true, refresh user information from the API.</param>
    public async Task StartSessionAsync()
    {

        //run initializers
        foreach (var initializer in _initializers)
        {
            try
            {
                if (!initializer.IsInitialized)
                    await initializer.InitializeAsync();
            }
            catch
            {
                //log and continue
                Console.WriteLine($"Session initializer {initializer.GetType().Name} failed during InitializeAsync.");
            }
        }
    }

    /// <summary>
    /// End the current session.
    /// </summary>
    /// <returns>True if the session ended successfully, otherwise false.</returns>
    public async Task<bool> EndSessionAsync()
    {

        // clear drawer state
        drawerService.Clear(DrawerStateChangeReason.SessionEnd);

        // logout
        var loggedOut = await authenticationService.LogoutAsync();

        // Teardown initializers
        foreach (var initializer in _initializers.AsEnumerable().Reverse())
        {
            try
            {
                await initializer.TeardownAsync();
            }
            catch
            {
                //log and continue
                Console.WriteLine($"Session initializer {initializer.GetType().Name} failed during CleanupAsync.");
            }
        }

        return loggedOut;
    }

    public async Task EnsureSessionStartedAsync()
    {
        if (IsSessionActive)
            return;

        await StartSessionAsync();
    }
}