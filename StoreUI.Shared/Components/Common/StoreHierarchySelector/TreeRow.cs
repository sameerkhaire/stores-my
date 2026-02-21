namespace StoreUI.Pages.Components.Common.StoreHierarchySelector;

/// <summary>
/// Represents a flattened row of a tree node used for UI rendering such as tree grids or lists.
/// This structure keeps track of visual state (expanded/visible/selected) for each node.
/// </summary>
/// <typeparam name="TItem">Type of the payload stored in the node.</typeparam>
/// <typeparam name="TKey">Type of the node key (must be non-nullable).</typeparam>
public class TreeRow<TItem, TKey> where TKey : notnull
{
    /// <summary>
    /// Gets the underlying tree node represented by this row.
    /// </summary>
    public required TreeNode<TItem, TKey> Node { get; init; }

    /// <summary>
    /// Gets the depth / level of the node in the tree (root = 0).
    /// </summary>
    public required int Level { get; init; }

    /// <summary>
    /// Gets or sets whether the row is expanded in the UI.
    /// </summary>
    public bool IsExpanded { get; set; }

    /// <summary>
    /// Gets or sets whether the row is currently visible. Visibility is typically determined
    /// by parent expansion state and filtering.
    /// </summary>
    public bool IsVisible { get; set; } = true;

    /// <summary>
    /// Gets or sets whether the row is selected.
    /// </summary>
    public bool IsSelected { get; set; }

    /// <summary>
    /// Gets or sets whether the row is in an indeterminate state (used for tri-state checkboxes
    /// when only some children are selected).
    /// </summary>
    public bool IsIndeterminate { get; set; }

    /// <summary>
    /// Gets the key of the underlying node.
    /// </summary>
    public TKey Key => Node.Key;

    /// <summary>
    /// Gets the payload item of the underlying node.
    /// </summary>
    public TItem Item => Node.Item;

    /// <summary>
    /// Gets the parent key of the underlying node (or <c>null</c> for root nodes).
    /// </summary>
    public TKey? ParentKey => Node.ParentKey;

    /// <summary>
    /// Gets the children of the underlying node.
    /// </summary>
    public IReadOnlyCollection<TreeNode<TItem, TKey>>? Children => Node.Children;
}
