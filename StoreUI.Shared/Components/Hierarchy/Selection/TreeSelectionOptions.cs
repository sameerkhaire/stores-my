namespace StoreUI.Pages.Components.Hierarchy.Selection;

/// <summary>
/// Configuration options for tree selection behavior.
/// </summary>
public class TreeSelectionOptions<TItem, TKey> where TKey : notnull
{
    /// <summary>
    /// Function to extract the unique key from an item.
    /// </summary>
    public required Func<TItem, TKey> KeySelector { get; init; }

    /// <summary>
    /// Comparer for keys. Defaults to <see cref="EqualityComparer{TKey}.Default"/>.
    /// </summary>
    public IEqualityComparer<TKey> KeyComparer { get; init; } = EqualityComparer<TKey>.Default;

    /// <summary>
    /// Comparer for items. Defaults to <see cref="EqualityComparer{TItem}.Default"/>.
    /// </summary>
    public IEqualityComparer<TItem> ItemComparer { get; init; } = EqualityComparer<TItem>.Default;

    /// <summary>
    /// When true, selecting all children automatically selects the parent.
    /// </summary>
    public bool AutoSelectParent { get; init; } = true;

    /// <summary>
    /// When true, enables indeterminate state for partial selections.
    /// </summary>
    public bool TriState { get; init; } = true;

    /// <summary>
    /// When true, preserves selected items that are not present in the current tree (orphans).
    /// Orphans are retained across selection changes and tree rebuilds.
    /// </summary>
    /// <remarks>
    /// Primarily designed for multi-selection engines.
    /// Defaults to <c>true</c>.
    /// </remarks>
    public bool PreserveOrphans { get; init; } = true;
}