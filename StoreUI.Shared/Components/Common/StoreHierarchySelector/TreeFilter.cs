namespace StoreUI.Pages.Components.Common.StoreHierarchySelector;

/// <summary>
/// Utilities for filtering and collecting keys from tree structures.
/// </summary>
public static class TreeFilter
{
    private static TreeNode<TItem, TKey>? FilterNode<TItem, TKey>(
        TreeNode<TItem, TKey> node,
        Func<TItem, bool> predicate)
        where TKey : notnull
    {
        var matched = predicate(node.Item);

        var keptChildren = new List<TreeNode<TItem, TKey>>();
        foreach (var child in node.Children)
        {
            var filteredChild = FilterNode(child, predicate);
            if (filteredChild is not null)
                keptChildren.Add(filteredChild);
        }

        if (!matched && keptChildren.Count == 0)
            return null;

        var clone = new TreeNode<TItem, TKey>
        {
            Key = node.Key,
            Item = node.Item,
            ParentKey = node.ParentKey,
            HasLoadedChildren = node.HasLoadedChildren
        };

        foreach (var c in keptChildren)
            clone.Children.Add(c);

        return clone;
    }

    /// <summary>
    /// Builds a set of keys that should be visible when filtering: all matching nodes plus their
    /// ancestors. This method does not clone nodes and only returns the keys that must remain
    /// visible to preserve context in the UI (for example, when showing filtered results in a tree).
    /// </summary>
    /// <typeparam name="TItem">Item type.</typeparam>
    /// <typeparam name="TKey">Key type (must be non-nullable).</typeparam>
    /// <param name="roots">Root nodes to search.</param>
    /// <param name="predicate">Predicate used to determine whether a node matches the filter.</param>
    /// <returns>A set of keys that should be visible (matching nodes and their ancestors).</returns>
    public static HashSet<TKey> BuildVisibleKeySetKeepingAncestors<TItem, TKey>(
        IReadOnlyList<TreeNode<TItem, TKey>> roots,
        Func<TItem, bool> predicate)
        where TKey : notnull
    {
        var visible = new HashSet<TKey>();

        foreach (var root in roots)
            Visit(root, []);

        return visible;

        void Visit(TreeNode<TItem, TKey> node, List<TKey> ancestors)
        {
            ancestors.Add(node.Key);

            if (predicate(node.Item))
            {
                foreach (var a in ancestors)
                    visible.Add(a);
            }

            foreach (var child in node.Children)
                Visit(child, ancestors);

            ancestors.RemoveAt(ancestors.Count - 1);
        }
    }

    /// <summary>
    /// Collects all keys in the subtree starting from <paramref name="rootKey"/> and adds them to
    /// the provided <paramref name="destination"/> set. Returns <c>false</c> if <paramref name="rootKey"/>
    /// cannot be found among the provided roots.
    /// </summary>
    /// <typeparam name="TItem">Item type.</typeparam>
    /// <typeparam name="TKey">Key type (must be non-nullable).</typeparam>
    /// <param name="roots">Root nodes to search.</param>
    /// <param name="rootKey">Key of the subtree root to collect.</param>
    /// <param name="destination">Destination set to which keys will be added.</param>
    /// <returns><c>true</c> when the key was found and its subtree collected; otherwise <c>false</c>.</returns>
    public static bool CollectSubtreeKeys<TItem, TKey>(
        IReadOnlyList<TreeNode<TItem, TKey>> roots,
        TKey rootKey,
        HashSet<TKey> destination)
        where TKey : notnull
    {
        foreach (var root in roots)
        {
            if (TryFindNode(root, rootKey, out var node))
            {
                Collect(node, destination);
                return true;
            }
        }

        return false;

        static void Collect(TreeNode<TItem, TKey> node, HashSet<TKey> ids)
        {
            ids.Add(node.Key);
            foreach (var child in node.Children)
                Collect(child, ids);
        }

        static bool TryFindNode(TreeNode<TItem, TKey> node, TKey id, out TreeNode<TItem, TKey> found)
        {
            if (EqualityComparer<TKey>.Default.Equals(node.Key, id))
            {
                found = node;
                return true;
            }

            foreach (var child in node.Children)
            {
                if (TryFindNode(child, id, out found))
                    return true;
            }

            found = null!;
            return false;
        }
    }
}
