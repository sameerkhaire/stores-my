using System.Collections.ObjectModel;

namespace StoreUI.Pages.Components.Common.StoreHierarchySelector;

/// <summary>
/// Represents a single node in a hierarchical tree structure.
/// </summary>
/// <typeparam name="TItem">Type of the payload stored in the node.</typeparam>
/// <typeparam name="TKey">Type of the node key (must be non-nullable).</typeparam>
public sealed class TreeNode<TItem, TKey> where TKey : notnull
{
    /// <summary>
    /// Gets the unique key for this node.
    /// </summary>
    public required TKey Key { get; init; }

    /// <summary>
    /// Gets the item payload for this node (e.g. a model instance such as a location).
    /// </summary>
    public required TItem Item { get; init; }

    /// <summary>
    /// Gets the parent's key or <c>null</c> if this node is a root.
    /// This value is used when building a tree from a flat list using parent id references.
    /// </summary>
    public TKey? ParentKey { get; init; }

    /// <summary>
    /// Child nodes of the current node. Empty collection if the node has no children.
    /// </summary>
    public Collection<TreeNode<TItem, TKey>> Children { get; } = [];

    /// <summary>
    /// True when children were loaded (useful for future lazy loading scenarios).
    /// </summary>
    public bool HasLoadedChildren { get; set; } = true;

    /// <summary>
    /// Returns a readable representation of the node including the item type and key.
    /// </summary>
    /// <returns>A string like "TypeName(key)".</returns>
    public override string ToString() => $"{typeof(TItem).Name}({Key})";
}
