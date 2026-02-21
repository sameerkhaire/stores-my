using StoreUI.Pages.Components.Common.StoreHierarchySelector;

namespace StoreUI.Pages.Components.Hierarchy.Engine;

/// <summary>
/// Result of building a tree, containing both the root nodes and a flattened lookup.
/// </summary>
/// <typeparam name="TItem">Type of the payload stored in tree nodes.</typeparam>
/// <typeparam name="TKey">Type of the node key (must be non-nullable).</typeparam>
public sealed class TreeBuildResult<TItem, TKey> where TKey : notnull
{
    /// <summary>
    /// Gets the root nodes of the tree.
    /// </summary>
    public required IReadOnlyCollection<TreeNode<TItem, TKey>> Roots { get; init; }

    /// <summary>
    /// Gets the flattened lookup of all nodes by key.
    /// </summary>
    public required IReadOnlyDictionary<TKey, TreeNode<TItem, TKey>> NodeLookup { get; init; }

    /// <summary>
    /// Gets the total number of nodes in the tree.
    /// </summary>
    public int TotalNodeCount => NodeLookup.Count;
}