using StoreUI.Pages.Components.Common.StoreHierarchySelector;

namespace StoreUI.Pages.Components.Hierarchy.Engine;

/// <summary>
/// Base class for tree engines providing shared infrastructure.
/// </summary>
internal abstract class BaseTreeEngine<TItem, TKey>(
    TreeEngineOptions<TItem, TKey> options) : ITreeEngine<TItem, TKey>
    where TKey : notnull
{
    protected readonly Func<TItem, TKey> _keySelector = options.KeySelector;
    protected readonly IEqualityComparer<TKey> _keyComparer = options.KeyComparer;
    protected readonly IEqualityComparer<TItem> _itemComparer = options.ItemComparer;

    public abstract TreeBuildResult<TItem, TKey> BuildTree(IEnumerable<TItem> items);

    /// <summary>
    /// Builds a flattened lookup of all nodes by their keys.
    /// </summary>
    protected Dictionary<TKey, TreeNode<TItem, TKey>> BuildNodeLookup(
        IReadOnlyCollection<TreeNode<TItem, TKey>> roots)
    {
        var lookup = new Dictionary<TKey, TreeNode<TItem, TKey>>(_keyComparer);

        void Walk(TreeNode<TItem, TKey> node)
        {
            lookup[node.Key] = node;
            foreach (var child in node.Children)
                Walk(child);
        }

        foreach (var root in roots)
            Walk(root);

        return lookup;
    }

    /// <summary>
    /// Creates a <see cref="TreeBuildResult{TItem, TKey}"/> from roots.
    /// </summary>
    protected TreeBuildResult<TItem, TKey> CreateResult(
        IReadOnlyCollection<TreeNode<TItem, TKey>> roots)
    {
        return new TreeBuildResult<TItem, TKey>
        {
            Roots = roots,
            NodeLookup = BuildNodeLookup(roots)
        };
    }
}
