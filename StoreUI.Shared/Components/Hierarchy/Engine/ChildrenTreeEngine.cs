using StoreUI.Pages.Components.Common.StoreHierarchySelector;

namespace StoreUI.Pages.Components.Hierarchy.Engine;

/// <summary>
/// Tree engine that builds from nested child collections.
/// </summary>
internal sealed class ChildrenTreeEngine<TItem, TKey>(
    TreeEngineOptions<TItem, TKey> options,
    Func<TItem, IEnumerable<TItem>> childrenSelector) : BaseTreeEngine<TItem, TKey>(options)
    where TKey : notnull
{
    private readonly Func<TItem, IEnumerable<TItem>> _childrenSelector = childrenSelector
        ?? throw new ArgumentNullException(nameof(childrenSelector));

    public override TreeBuildResult<TItem, TKey> BuildTree(IEnumerable<TItem> items)
    {
        var roots = BuildRoots(items);
        return CreateResult(roots);
    }

    private List<TreeNode<TItem, TKey>> BuildRoots(IEnumerable<TItem> items)
    {
        var seenKeys = new HashSet<TKey>(_keyComparer);
        var roots = new List<TreeNode<TItem, TKey>>();

        foreach (var rootItem in items)
            roots.Add(BuildNode(rootItem, parentKey: default, seenKeys));

        return roots;
    }

    private TreeNode<TItem, TKey> BuildNode(TItem item, TKey? parentKey, HashSet<TKey> seenKeys)
    {
        var key = _keySelector(item);

        if (!seenKeys.Add(key))
            throw new InvalidOperationException($"Duplicate key '{key}'. Keys must be unique.");

        var node = new TreeNode<TItem, TKey>
        {
            Key = key,
            Item = item,
            ParentKey = parentKey
        };

        var children = _childrenSelector(item) ?? [];
        foreach (var childItem in children)
            node.Children.Add(BuildNode(childItem, key, seenKeys));

        return node;
    }
}
