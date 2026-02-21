using StoreUI.Pages.Components.Common.StoreHierarchySelector;

namespace StoreUI.Pages.Components.Hierarchy.Selection;

/// <summary>
/// Selection engine for multi-select scenarios with tri-state and auto-parent support.
/// </summary>
internal sealed class MultiTreeSelectionEngine<TItem, TKey>(
    TreeSelectionOptions<TItem, TKey> options)
    : BaseTreeSelectionEngine<TItem, TKey>(options, default)
    where TKey : notnull
{
    public override void SetSelection(IEnumerable<TItem>? items)
    {
        // Preserve existing orphans before clearing (if enabled)
        var previousOrphans = _preserveOrphans
            ? new HashSet<TItem>(_orphanItems, _itemComparer)
            : null;

        // Preserve selections for items that exist in tree but are NOT visible (filtered out)
        var hiddenSelections = _visibleKeys is not null
            ? _selectedKeys.Where(k => _nodeLookup.ContainsKey(k) && !_visibleKeys.Contains(k)).ToHashSet(_keyComparer)
            : null;

        _selectedKeys.Clear();
        _orphanItems.Clear();

        if (items is null)
            return;

        foreach (var item in items)
        {
            var key = _keySelector(item);

            if (_nodeLookup.ContainsKey(key))
                _selectedKeys.Add(key);
            else if (_preserveOrphans)
                _orphanItems.Add(item);
        }

        // Re-add previous orphans that are still not in the tree
        if (_preserveOrphans && previousOrphans is not null)
        {
            foreach (var orphan in previousOrphans)
            {
                var key = _keySelector(orphan);
                if (!_nodeLookup.ContainsKey(key) && !_orphanItems.Contains(orphan))
                    _orphanItems.Add(orphan);
            }
        }

        // Re-add hidden selections (items in tree but filtered out)
        if (hiddenSelections is not null)
        {
            foreach (var key in hiddenSelections)
                _selectedKeys.Add(key);
        }

        if (_autoSelectParent)
        {
            ExpandParentSelections();
            PropagateChildSelectionsToParents();
        }
    }

    public override void Select(TKey key, bool includeDescendants = true)
    {
        if (!_nodeLookup.TryGetValue(key, out var node))
            return;

        if (includeDescendants)
        {
            var keys = new HashSet<TKey>(_keyComparer);
            CollectSubtreeKeys(node, keys);
            foreach (var k in keys)
                _selectedKeys.Add(k);
        }
        else
        {
            _selectedKeys.Add(key);
        }

        if (_autoSelectParent)
            PropagateToAncestors(node);
    }

    public override void Deselect(TKey key, bool includeDescendants = true)
    {
        if (!_nodeLookup.TryGetValue(key, out var node))
            return;

        if (includeDescendants)
        {
            var keys = new HashSet<TKey>(_keyComparer);
            CollectSubtreeKeys(node, keys);
            foreach (var k in keys)
                _selectedKeys.Remove(k);
        }
        else
        {
            _selectedKeys.Remove(key);
        }

        // Deselecting a child should deselect ancestors
        if (_autoSelectParent)
            DeselectAncestors(node);
    }

    public override void Toggle(TKey key)
    {
        if (IsSelected(key))
            Deselect(key);
        else
            Select(key);
    }

    public override SelectionState GetSelectionState(TKey key)
    {
        if (!_nodeLookup.TryGetValue(key, out var node))
            return SelectionState.Unselected;

        if (IsSubtreeFullySelected(node))
            return SelectionState.Selected;

        if (_triState && HasAnySelectedDescendant(node))
            return SelectionState.Indeterminate;

        return SelectionState.Unselected;
    }

    public override IReadOnlyCollection<TItem> GetCollapsedSelection()
    {
        var result = new HashSet<TItem>(_itemComparer);

        foreach (var root in _roots)
            VisitForCollapse(root, result);

        return result;
    }

    public override IReadOnlyCollection<TItem> GetExpandedSelection()
    {
        return _selectedKeys
            .Where(_nodeLookup.ContainsKey)
            .Select(k => _nodeLookup[k].Item)
            .Union(_orphanItems, _itemComparer)
            .ToList();
    }

    #region Private Helpers

    /// <summary>
    /// Expands parent selections to include all their children.
    /// Called when a parent is explicitly selected.
    /// </summary>
    private void ExpandParentSelections()
    {
        var keysToAdd = new HashSet<TKey>(_keyComparer);

        foreach (var key in _selectedKeys.ToList())
        {
            if (!_nodeLookup.TryGetValue(key, out var node))
                continue;

            // If this is an explicit parent selection (no ancestor selected), expand its subtree
            if (IsExplicitParentSelection(node))
                CollectSubtreeKeys(node, keysToAdd);
        }

        foreach (var k in keysToAdd)
            _selectedKeys.Add(k);
    }

    /// <summary>
    /// Propagates child selections upward to parents when ALL actual children are selected.
    /// This handles the case where filtering shows only some children but the user selects
    /// items that complete a full sibling set.
    /// </summary>
    private void PropagateChildSelectionsToParents()
    {
        bool changed;
        do
        {
            changed = false;
            foreach (var node in _nodeLookup.Values)
            {
                // Skip if already selected or has no children
                if (_selectedKeys.Contains(node.Key) || node.Children.Count == 0)
                    continue;

                // If ALL actual children are selected, select this parent
                if (node.Children.All(c => _selectedKeys.Contains(c.Key)))
                {
                    _selectedKeys.Add(node.Key);
                    changed = true;
                }
            }
        } while (changed); // Repeat until stable (propagates up multiple levels)
    }

    private bool IsExplicitParentSelection(TreeNode<TItem, TKey> node)
    {
        if (!_selectedKeys.Contains(node.Key))
            return false;

        // Check if any ancestor is selected
        var parentKey = node.ParentKey;
        while (parentKey is not null && _nodeLookup.TryGetValue(parentKey, out var parent))
        {
            if (_selectedKeys.Contains(parentKey))
                return false;
            parentKey = parent.ParentKey;
        }

        return true;
    }

    private void PropagateToAncestors(TreeNode<TItem, TKey> node)
    {
        var parentKey = node.ParentKey;

        while (parentKey is not null && _nodeLookup.TryGetValue(parentKey, out var parent))
        {
            // If all children of parent are selected, select parent too
            if (parent.Children.All(c => _selectedKeys.Contains(c.Key)))
                _selectedKeys.Add(parentKey);
            else
                break;

            parentKey = parent.ParentKey;
        }
    }

    /// <summary>
    /// Deselects ancestors when a child is deselected.
    /// </summary>
    private void DeselectAncestors(TreeNode<TItem, TKey> node)
    {
        var parentKey = node.ParentKey;

        while (parentKey is not null && _nodeLookup.TryGetValue(parentKey, out var parent))
        {
            _selectedKeys.Remove(parentKey);
            parentKey = parent.ParentKey;
        }
    }

    private bool HasAnySelectedDescendant(TreeNode<TItem, TKey> node)
    {
        if (_selectedKeys.Contains(node.Key))
            return true;

        foreach (var child in node.Children)
        {
            if (HasAnySelectedDescendant(child))
                return true;
        }

        return false;
    }

    private void VisitForCollapse(TreeNode<TItem, TKey> node, HashSet<TItem> result)
    {
        if (IsSubtreeFullySelected(node))
        {
            result.Add(node.Item);
            return;
        }

        foreach (var child in node.Children)
            VisitForCollapse(child, result);
    }

    #endregion
}