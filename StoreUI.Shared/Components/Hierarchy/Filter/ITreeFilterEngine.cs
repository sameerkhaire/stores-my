using StoreUI.Pages.Components.Common.StoreHierarchySelector;

namespace StoreUI.Pages.Components.Hierarchy.Filter;

/// <summary>
/// Engine responsible for managing filter/search state in a tree structure.
/// Determines which nodes should be visible based on a filter predicate while
/// preserving ancestor visibility for context.
/// </summary>
/// <typeparam name="TItem">Type of the payload stored in tree nodes.</typeparam>
/// <typeparam name="TKey">Type of the node key (must be non-nullable).</typeparam>
public interface ITreeFilterEngine<TItem, TKey> where TKey : notnull
{
    #region State

    /// <summary>
    /// Gets the current filter term (if using text-based filtering).
    /// </summary>
    string? FilterTerm { get; }

    /// <summary>
    /// Gets whether a filter is currently active.
    /// </summary>
    bool IsFiltered { get; }

    /// <summary>
    /// Gets the set of keys that are currently visible (matching nodes + ancestors).
    /// Returns <c>null</c> when no filter is active (all nodes visible).
    /// </summary>
    IReadOnlySet<TKey>? VisibleKeys { get; }

    /// <summary>
    /// Gets the count of nodes that match the current filter (excluding ancestors kept for context).
    /// </summary>
    int MatchCount { get; }

    /// <summary>
    /// Gets the keys of nodes that should be expanded to reveal matching items.
    /// These are ancestors of matching nodes. Returns empty when no filter is active.
    /// </summary>
    IReadOnlySet<TKey> ExpandedKeys { get; }

    #endregion

    #region Initialization

    /// <summary>
    /// Initializes or updates the engine with the current tree structure.
    /// </summary>
    /// <param name="roots">The root nodes of the tree.</param>
    void SetTree(IReadOnlyCollection<TreeNode<TItem, TKey>> roots);

    /// <summary>
    /// Initializes or updates the engine with the current tree structure and a lookup for efficient access.
    /// </summary>
    /// <param name="roots">The root nodes of the tree.</param>
    /// <param name="nodeLookup">A lookup dictionary for efficient node access.</param>
    void SetTree(IReadOnlyCollection<TreeNode<TItem, TKey>> roots, Dictionary<TKey, TreeNode<TItem, TKey>> nodeLookup);

    #endregion

    #region Filter Operations

    /// <summary>
    /// Applies a text-based filter using the configured text selector and match function.
    /// </summary>
    /// <param name="term">The search term. Passing <c>null</c> or empty clears the filter.</param>
    void ApplyFilter(string? term);

    /// <summary>
    /// Applies a custom predicate filter. Ancestors of matching nodes are automatically included.
    /// </summary>
    /// <param name="predicate">Predicate to determine if a node matches. Passing <c>null</c> clears the filter.</param>
    void ApplyFilter(Func<TItem, bool>? predicate);

    /// <summary>
    /// Clears the current filter, making all nodes visible.
    /// </summary>
    void ClearFilter();

    #endregion

    #region Query Methods

    /// <summary>
    /// Returns <c>true</c> if the node with the given key should be visible.
    /// When no filter is active, all nodes are visible.
    /// </summary>
    bool IsVisible(TKey key);

    /// <summary>
    /// Returns <c>true</c> if the node with the given key directly matches the filter
    /// (not just visible as an ancestor of a match).
    /// </summary>
    bool IsMatch(TKey key);

    /// <summary>
    /// Returns true if the node should be expanded (is an ancestor of a matching node).
    /// </summary>
    bool ShouldExpand(TKey key);

    /// <summary>
    /// Gets all items that directly match the current filter.
    /// </summary>
    IReadOnlyCollection<TItem> GetMatchingItems();

    #endregion
}