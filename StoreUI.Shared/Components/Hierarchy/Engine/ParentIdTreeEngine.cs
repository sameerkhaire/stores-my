using StoreUI.Pages.Components.Common.StoreHierarchySelector;

namespace StoreUI.Pages.Components.Hierarchy.Engine;

/// <summary>
/// Tree engine that builds from flat data with parent ID references.
/// </summary>
internal sealed class ParentIdTreeEngine<TItem, TKey>(
    TreeEngineOptions<TItem, TKey> options,
    Func<TItem, TKey?> parentKeySelector) : BaseTreeEngine<TItem, TKey>(options)
    where TKey : notnull
{
    private readonly Func<TItem, TKey?> _parentKeySelector = parentKeySelector
        ?? throw new ArgumentNullException(nameof(parentKeySelector));

    public override TreeBuildResult<TItem, TKey> BuildTree(IEnumerable<TItem> items)
    {
        var roots = BuildRoots(items);
        return CreateResult(roots);
    }

    private List<TreeNode<TItem, TKey>> BuildRoots(IEnumerable<TItem> items)
    {
        var nodesById = new Dictionary<TKey, TreeNode<TItem, TKey>>(_keyComparer);
        var roots = new List<TreeNode<TItem, TKey>>();

        // 1) Create all nodes
        foreach (var item in items)
        {
            var key = _keySelector(item);
            var parentKey = NormalizeParentKey(_parentKeySelector(item));

            var node = new TreeNode<TItem, TKey>
            {
                Key = key,
                Item = item,
                ParentKey = parentKey
            };

            if (!nodesById.TryAdd(key, node))
                throw new InvalidOperationException($"Duplicate key '{key}'. Keys must be unique.");
        }

        // 2) Wire parent/child relationships
        foreach (var node in nodesById.Values)
        {
            if (node.ParentKey is null || !nodesById.TryGetValue(node.ParentKey, out var parent))
            {
                roots.Add(node);
                continue;
            }

            parent.Children.Add(node);
        }

        return roots;
    }

    private static TKey? NormalizeParentKey(TKey? parentKey)
    {
        // Normalize empty string parent ids to null for string-based keys
        if (parentKey is string s && string.IsNullOrWhiteSpace(s))
            return default;

        return parentKey;
    }
}
