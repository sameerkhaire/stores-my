using StoreUI.Pages.Services.Session.Initializers;

namespace StoreUI.Pages.Interfaces.Session;

/// <summary>
/// Defines a unit of session initialization/teardown.
/// </summary>
public interface ISessionInitializer
{
    /// <summary>
    /// Order for initialization. Lower runs first.
    /// </summary>
    SessionInitializeOrder Order { get; }

    /// <summary>
    /// Indicates whether the initializer has been initialized.
    /// </summary>
    bool IsInitialized { get; }

    /// <summary>
    /// Run when a session starts.
    /// </summary>
    Task InitializeAsync();

    /// <summary>
    /// Run when a session ends.
    /// </summary>
    Task TeardownAsync();
}
