namespace StoreUI.Pages.Components.Common.StoreHierarchySelector;

/// <summary>
/// Utility class responsible for building tree structures from different input shapes.
/// </summary>
public static class TreeBuilder
{
    /// <summary>
    /// Builds a tree from a flat sequence of items that contain an identifier and a parent identifier.
    /// Items whose parent id is <c>null</c> or missing are considered roots. Duplicate keys will
    /// cause an <see cref="InvalidOperationException"/>.
    /// </summary>
    /// <typeparam name="TItem">Item type.</typeparam>
    /// <typeparam name="TKey">Key type (must be non-nullable).</typeparam>
    /// <param name="items">Sequence of items to build the tree from.</param>
    /// <param name="idSelector">Function to obtain the item's key.</param>
    /// <param name="parentIdSelector">Function to obtain the item's parent key (nullable for roots).</param>
    /// <param name="comparer">Optional equality comparer for keys.</param>
    /// <returns>List of root nodes representing the constructed tree.</returns>
    /// <exception cref="InvalidOperationException">Thrown when duplicate keys are detected.</exception>
    public static IReadOnlyList<TreeNode<TItem, TKey>> Build<TItem, TKey>(
        IEnumerable<TItem> items,
        Func<TItem, TKey> idSelector,
        Func<TItem, TKey?> parentIdSelector,
        IEqualityComparer<TKey>? comparer = null)
        where TKey : notnull
    {
        ArgumentNullException.ThrowIfNull(items);
        ArgumentNullException.ThrowIfNull(idSelector);
        ArgumentNullException.ThrowIfNull(parentIdSelector);

        comparer ??= EqualityComparer<TKey>.Default;

        var nodesById = new Dictionary<TKey, TreeNode<TItem, TKey>>(comparer);
        var roots = new List<TreeNode<TItem, TKey>>();

        // 1) Create nodes
        foreach (var item in items)
        {
            var key = idSelector(item);
            var parentKey = parentIdSelector(item);

            // Normalize empty string parent ids to null for string-based keys
            if (parentKey is string s && string.IsNullOrWhiteSpace(s))
                parentKey = default;

            if (!nodesById.TryAdd(key, new TreeNode<TItem, TKey>
            {
                Key = key,
                Item = item,
                ParentKey = parentKey
            }))
            {
                throw new InvalidOperationException($"Duplicate key '{key}'. Keys must be unique.");
            }
        }

        // 2) Wire parent/child relationships
        foreach (var node in nodesById.Values)
        {
            if (node.ParentKey is null || !nodesById.TryGetValue(node.ParentKey, out var parent))
            {
                // Parent missing or null => treat as root (robust for partial datasets)
                roots.Add(node);
                continue;
            }

            parent.Children.Add(node);
        }

        return roots;
    }

    /// <summary>
    /// Builds a tree from a nested children selector. This is useful when the source data
    /// already contains nested child collections rather than parent id references.
    /// </summary>
    /// <typeparam name="TItem">Item type.</typeparam>
    /// <typeparam name="TKey">Key type (must be non-nullable).</typeparam>
    /// <param name="items">Top-level items to treat as roots.</param>
    /// <param name="idSelector">Function to obtain the item's key.</param>
    /// <param name="childrenSelector">Function to obtain the item's children.
    /// If it returns <c>null</c> it is treated as an empty collection.</param>
    /// <param name="comparer">Optional equality comparer for keys.</param>
    /// <returns>List of root nodes representing the constructed tree.</returns>
    /// <exception cref="InvalidOperationException">Thrown when duplicate keys are detected.</exception>
    public static IReadOnlyList<TreeNode<TItem, TKey>> Build<TItem, TKey>(
        IEnumerable<TItem> items,
        Func<TItem, TKey> idSelector,
        Func<TItem, IEnumerable<TItem>> childrenSelector,
        IEqualityComparer<TKey>? comparer = null)
        where TKey : notnull
    {
        ArgumentNullException.ThrowIfNull(items);
        ArgumentNullException.ThrowIfNull(idSelector);
        ArgumentNullException.ThrowIfNull(childrenSelector);

        comparer ??= EqualityComparer<TKey>.Default;

        var nodesById = new Dictionary<TKey, TreeNode<TItem, TKey>>(comparer);
        var roots = new List<TreeNode<TItem, TKey>>();

        TreeNode<TItem, TKey> BuildNode(TItem item, TKey? parentKey)
        {
            var key = idSelector(item);

            if (nodesById.ContainsKey(key))
                throw new InvalidOperationException($"Duplicate key '{key}'. Keys must be unique.");

            var node = new TreeNode<TItem, TKey>
            {
                Key = key,
                Item = item,
                ParentKey = parentKey
            };

            nodesById.Add(key, node);

            var children = childrenSelector(item) ?? [];
            foreach (var childItem in children)
            {
                var childNode = BuildNode(childItem, key);
                node.Children.Add(childNode);
            }

            return node;
        }

        foreach (var rootItem in items)
            roots.Add(BuildNode(rootItem, parentKey: default));

        return roots;
    }

    /// <summary>
    /// Flattens the tree into a list of <see cref="TreeRow{TItem, TKey}"/> objects and
    /// creates a lookup by key for quick access. The resulting rows are in pre-order traversal.
    /// </summary>
    /// <typeparam name="TItem">Item type.</typeparam>
    /// <typeparam name="TKey">Key type (must be non-nullable).</typeparam>
    /// <param name="roots">Root nodes to traverse.</param>
    /// <returns>A tuple containing the list of rows and a key → row lookup dictionary.</returns>
    public static (List<TreeRow<TItem, TKey>> rows,
                   Dictionary<TKey, TreeRow<TItem, TKey>> lookup)
        BuildRows<TItem, TKey>(IReadOnlyList<TreeNode<TItem, TKey>> roots) where TKey : notnull
    {
        var rows = new List<TreeRow<TItem, TKey>>();
        var lookup = new Dictionary<TKey, TreeRow<TItem, TKey>>();

        void Traverse(TreeNode<TItem, TKey> node, int level)
        {
            var row = new TreeRow<TItem, TKey>
            {
                Node = node,
                Level = level,
                IsVisible = level == 0
            };

            rows.Add(row);
            lookup[node.Key] = row;

            foreach (var child in node.Children)
                Traverse(child, level + 1);
        }

        foreach (var root in roots)
            Traverse(root, 0);

        return (rows, lookup);
    }
}
