using StoreUI.Pages.Components.Common.StoreHierarchySelector;

namespace StoreUI.Pages.Components.Hierarchy.Engine;

/// <summary>
/// Engine responsible for building tree structures from flat or nested data.
/// </summary>
/// <typeparam name="TItem">Type of the payload stored in tree nodes.</typeparam>
/// <typeparam name="TKey">Type of the node key (must be non-nullable).</typeparam>
internal interface ITreeEngine<TItem, TKey> where TKey : notnull
{
    /// <summary>
    /// Builds a tree from the provided items.
    /// </summary>
    /// <param name="items">Source items to build the tree from.</param>
    /// <returns>A result containing the root nodes and a flattened lookup.</returns>
    TreeBuildResult<TItem, TKey> BuildTree(IEnumerable<TItem> items);
}
