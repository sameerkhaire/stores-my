using StoreUI.Pages.Interfaces;

namespace StoreUI.Pages.Navigation.State;

/// <summary>
/// Provides strongly-typed storage and retrieval of per-page navigation/workflow state objects.
/// </summary>
/// <remarks>
/// Wraps an underlying <see cref="IAppState"/> key/value store and applies a deterministic key prefix
/// ("navstate_") to avoid collisions with unrelated application state keys.
/// Each stored value must derive from <see cref="PageStateBase"/> to ensure it carries a unique <see cref="PageStateBase.PageKey"/>.
/// Typical usage:
/// <code>
/// var pageState = new SomePageState { ... };
/// navigationState.SetState(pageState.PageKey, pageState);
/// var restored = navigationState.GetState<SomePageState>(pageState.PageKey);
/// </code>
/// You can clear a previously stored state via <see cref="ClearState"/> after consumption.
/// </remarks>
public class NavigationState(IAppState appState)
{
    /// <summary>
    /// Underlying application state abstraction used for persistence and change notification.
    /// </summary>
    private readonly IAppState _appState = appState;

    /// <summary>
    /// Builds the fully qualified storage key for a given logical page key.
    /// </summary>
    /// <param name="pageKey">Logical page key (usually the value of <see cref="PageStateBase.PageKey"/>).</param>
    /// <returns>Prefixed key suitable for storage inside <see cref="IAppState"/>.</returns>
    private static string BuildKey(string pageKey) => $"navstate_{pageKey}";

    /// <summary>
    /// Stores (or replaces) the navigation state for the specified page key.
    /// </summary>
    /// <typeparam name="T">Concrete state type deriving from <see cref="PageStateBase"/>.</typeparam>
    /// <param name="pageKey">Logical page key identifying the state bucket.</param>
    /// <param name="state">The state instance to persist.</param>
    /// <remarks>
    /// If an existing value is present it will be overwritten. Downstream consumers can subscribe to
    /// <see cref="IAppState.RegisterEvent"/> / state change notifications to react to updates.
    /// </remarks>
    public void SetState<T>(string pageKey, T state) where T : PageStateBase
    {
        var key = BuildKey(pageKey);
        _appState.SetState(key, state);
    }

    /// <summary>
    /// Retrieves the stored navigation state for the specified page key.
    /// </summary>
    /// <typeparam name="T">Concrete state type expected (must match the stored type).</typeparam>
    /// <param name="pageKey">Logical page key used when storing the value.</param>
    /// <returns>The stored state instance if found; otherwise <c>null</c>.</returns>
    /// <remarks>
    /// Returns <c>null</c> if no state has been stored for <paramref name="pageKey"/> or if a type mismatch occurs.
    /// </remarks>
    public T? GetState<T>(string pageKey) where T : PageStateBase
    {
        var key = BuildKey(pageKey);
        return _appState.GetState<T>(key);
    }

    /// <summary>
    /// Clears (removes) any stored navigation state associated with the specified page key.
    /// </summary>
    /// <param name="pageKey">Logical page key identifying the state bucket to clear.</param>
    /// <remarks>
    /// This is typically called after a one-time restoration (e.g. reopening a dialog) to prevent stale state reuse.
    /// </remarks>
    public void ClearState(string pageKey)
    {
        var key = BuildKey(pageKey);
        _appState.ClearState(key);
    }
}
