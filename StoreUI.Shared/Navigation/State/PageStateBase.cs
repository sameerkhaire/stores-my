namespace StoreUI.Pages.Navigation.State;

/// <summary>
/// Base class for page-specific navigation/workflow state objects persisted via <see cref="NavigationState"/>.
/// </summary>
/// <remarks>
/// Each derived state must provide a unique <see cref="PageKey"/> which is used to build its storage key.
/// Optionally a <see cref="DefaultReturnUrl"/> can be supplied to guide navigation when restoring state.
/// Implementations typically add scalar properties (IDs, paging info, filter criteria) and transient UI flags.
/// </remarks>
public abstract class PageStateBase
{
    /// <summary>
    /// Logical unique key for this page state. Used to compose storage keys inside <see cref="NavigationState"/>.
    /// </summary>
    public abstract string PageKey { get; }

    /// <summary>
    /// Optional default return/navigation URL associated with this state. Can be used by workflows
    /// to redirect back to the originating page if no explicit route is provided elsewhere.
    /// </summary>
    public virtual string? DefaultReturnUrl => null;
}
