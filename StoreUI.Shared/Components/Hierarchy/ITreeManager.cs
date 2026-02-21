using StoreUI.Pages.Components.Common.StoreHierarchySelector;
using StoreUI.Pages.Components.Hierarchy.Engine;
using StoreUI.Pages.Components.Hierarchy.Filter;
using StoreUI.Pages.Components.Hierarchy.Selection;

namespace StoreUI.Pages.Components.Hierarchy;

/// <summary>
/// Coordinates tree building, selection, and filtering engines.
/// Provides a unified interface for tree components while keeping engines independent.
/// </summary>
/// <typeparam name="TItem">Type of the payload stored in tree nodes.</typeparam>
/// <typeparam name="TKey">Type of the node key (must be non-nullable).</typeparam>
public interface ITreeManager<TItem, TKey> where TKey : notnull
{
    #region Tree State

    /// <summary>
    /// Gets the root nodes of the current tree.
    /// </summary>
    IReadOnlyCollection<TreeNode<TItem, TKey>> Roots { get; }

    /// <summary>
    /// Gets the flattened node lookup for efficient access.
    /// </summary>
    IReadOnlyDictionary<TKey, TreeNode<TItem, TKey>> NodeLookup { get; }

    /// <summary>
    /// Gets whether the tree has been built.
    /// </summary>
    bool IsTreeBuilt { get; }

    #endregion

    #region Engine Access

    /// <summary>
    /// Gets the selection engine for managing node selection.
    /// </summary>
    ITreeSelectionEngine<TItem, TKey> Selection { get; }

    /// <summary>
    /// Gets the filter engine for managing node visibility.
    /// </summary>
    ITreeFilterEngine<TItem, TKey> Filter { get; }

    #endregion

    #region Tree Operations

    /// <summary>
    /// Builds the tree from source items. Automatically propagates to all engines.
    /// </summary>
    /// <param name="items">Source items to build the tree from.</param>
    void BuildTree(IEnumerable<TItem> items);

    /// <summary>
    /// Clears the tree and resets all engines.
    /// </summary>
    void Clear();

    #endregion

    #region Convenience Methods

    /// <summary>
    /// Returns <c>true</c> if the node should be rendered (passes filter).
    /// </summary>
    bool IsNodeVisible(TKey key);

    /// <summary>
    /// Gets the selection state for UI rendering.
    /// </summary>
    SelectionState GetSelectionState(TKey key);

    /// <summary>
    /// Finds a node by key. Returns <c>null</c> if not found.
    /// </summary>
    TreeNode<TItem, TKey>? FindNode(TKey key);

    #endregion
}