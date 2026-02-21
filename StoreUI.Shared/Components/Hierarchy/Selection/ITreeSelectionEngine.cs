using StoreUI.Pages.Components.Common.StoreHierarchySelector;

namespace StoreUI.Pages.Components.Hierarchy.Selection;

/// <summary>
/// Engine responsible for managing selection state in a tree structure.
/// </summary>
/// <typeparam name="TItem">Type of the payload stored in tree nodes.</typeparam>
/// <typeparam name="TKey">Type of the node key (must be non-nullable).</typeparam>
public interface ITreeSelectionEngine<TItem, TKey> where TKey : notnull
{
    #region State

    /// <summary>
    /// Gets the currently selected items.
    /// </summary>
    IReadOnlySet<TItem> SelectedItems { get; }

    /// <summary>
    /// Gets the currently selected keys.
    /// </summary>
    IReadOnlySet<TKey> SelectedKeys { get; }

    /// <summary>
    /// Gets items that are selected but not present in the tree (orphans).
    /// </summary>
    IReadOnlySet<TItem> OrphanItems { get; }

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

    /// <summary>
    /// Sets the currently visible keys for filtered selection preservation.
    /// When set, <see cref="SetSelection"/> preserves existing selections for keys not in this set.
    /// </summary>
    /// <param name="visibleKeys">The set of visible keys, or <c>null</c> if all keys are visible (no filter active).</param>
    void SetVisibleKeys(IReadOnlySet<TKey>? visibleKeys);

    /// <summary>
    /// Sets the current selection from an external source.
    /// </summary>
    void SetSelection(IEnumerable<TItem>? items);

    #endregion

    #region Selection Operations

    /// <summary>
    /// Selects a node and optionally its descendants.
    /// </summary>
    void Select(TKey key, bool includeDescendants = true);

    /// <summary>
    /// Deselects a node and optionally its descendants.
    /// </summary>
    void Deselect(TKey key, bool includeDescendants = true);

    /// <summary>
    /// Toggles the selection state of a node.
    /// </summary>
    void Toggle(TKey key);

    /// <summary>
    /// Selects all nodes in the tree.
    /// </summary>
    void SelectAll();

    /// <summary>
    /// Deselects all nodes in the tree.
    /// </summary>
    void DeselectAll();

    #endregion

    #region Query Methods

    /// <summary>
    /// Gets the selection state for a specific node.
    /// </summary>
    SelectionState GetSelectionState(TKey key);

    /// <summary>
    /// Returns true if the node is fully selected.
    /// </summary>
    bool IsSelected(TKey key);

    /// <summary>
    /// Returns true if the node is in an indeterminate state.
    /// </summary>
    bool IsIndeterminate(TKey key);

    /// <summary>
    /// Returns true if an item exists in the current tree.
    /// </summary>
    bool ExistsInTree(TItem item);

    #endregion

    #region Output Methods

    /// <summary>
    /// Gets the collapsed selection (parents only when all children are selected).
    /// </summary>
    /// <remarks>
    /// It does not include orphan items. Use this for UI display: <c>GetCollapsedSelection().Concat(OrphanItems)</c> 
    /// </remarks>
    IReadOnlyCollection<TItem> GetCollapsedSelection();

    /// <summary>
    /// Gets the expanded selection (all selected items including implied children + orphans).
    /// </summary>
    IReadOnlyCollection<TItem> GetExpandedSelection();

    #endregion
}
