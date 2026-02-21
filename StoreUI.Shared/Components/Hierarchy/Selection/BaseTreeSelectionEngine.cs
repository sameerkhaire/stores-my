using StoreUI.Pages.Components.Common.StoreHierarchySelector;

namespace StoreUI.Pages.Components.Hierarchy.Selection;

/// <summary>
/// Base implementation of <see cref="ITreeSelectionEngine{TItem, TKey}"/> providing
/// shared infrastructure for selection management.
/// </summary>
internal abstract class BaseTreeSelectionEngine<TItem, TKey>(
    TreeSelectionOptions<TItem, TKey> options) : ITreeSelectionEngine<TItem, TKey>
    where TKey : notnull
{
    #region Fields

    protected readonly Func<TItem, TKey> _keySelector = options.KeySelector;
    protected readonly IEqualityComparer<TKey> _keyComparer = options.KeyComparer;
    protected readonly IEqualityComparer<TItem> _itemComparer = options.ItemComparer;
    protected readonly bool _autoSelectParent = options.AutoSelectParent;
    protected readonly bool _triState = options.TriState;
    protected readonly bool _preserveOrphans = options.PreserveOrphans;

    protected IReadOnlyCollection<TreeNode<TItem, TKey>> _roots = [];
    protected Dictionary<TKey, TreeNode<TItem, TKey>> _nodeLookup = [];
    protected HashSet<TKey> _selectedKeys;
    protected HashSet<TItem> _orphanItems;

    /// <summary>
    /// Currently visible keys from filter. Null means all keys are visible.
    /// </summary>
    protected IReadOnlySet<TKey>? _visibleKeys;

    #endregion

    #region Constructor Initialization

    protected BaseTreeSelectionEngine(TreeSelectionOptions<TItem, TKey> options, bool _) : this(options)
    {
        _selectedKeys = new HashSet<TKey>(_keyComparer);
        _orphanItems = new HashSet<TItem>(_itemComparer);
    }

    #endregion

    #region ITreeSelectionEngine - State

    public IReadOnlySet<TItem> SelectedItems =>
        _selectedKeys
            .Where(_nodeLookup.ContainsKey)
            .Select(k => _nodeLookup[k].Item)
            .ToHashSet(_itemComparer);

    public IReadOnlySet<TKey> SelectedKeys => _selectedKeys;

    public IReadOnlySet<TItem> OrphanItems => _orphanItems;

    #endregion

    #region ITreeSelectionEngine - Initialization

    public void SetTree(IReadOnlyCollection<TreeNode<TItem, TKey>> roots)
    {
        _roots = roots;
        BuildNodeLookup();
        ReconcileOrphans();
    }

    public void SetTree(IReadOnlyCollection<TreeNode<TItem, TKey>> roots, Dictionary<TKey, TreeNode<TItem, TKey>> nodeLookup)
    {
        _roots = roots;
        _nodeLookup = nodeLookup;
        ReconcileOrphans();
    }

    public abstract void SetSelection(IEnumerable<TItem>? items);

    #endregion

    #region ITreeSelectionEngine - Operations

    public abstract void Select(TKey key, bool includeDescendants = true);

    public abstract void Deselect(TKey key, bool includeDescendants = true);

    public abstract void Toggle(TKey key);

    public virtual void SelectAll()
    {
        _selectedKeys.Clear();
        foreach (var key in _nodeLookup.Keys)
            _selectedKeys.Add(key);
    }

    public virtual void DeselectAll()
    {
        _selectedKeys.Clear();
        _orphanItems.Clear();
    }

    #endregion

    #region ITreeSelectionEngine - Query

    public abstract SelectionState GetSelectionState(TKey key);

    public bool IsSelected(TKey key) => GetSelectionState(key) == SelectionState.Selected;

    public bool IsIndeterminate(TKey key) => GetSelectionState(key) == SelectionState.Indeterminate;

    public bool ExistsInTree(TItem item) => _nodeLookup.ContainsKey(_keySelector(item));

    #endregion

    #region ITreeSelectionEngine - Output

    public abstract IReadOnlyCollection<TItem> GetCollapsedSelection();

    public abstract IReadOnlyCollection<TItem> GetExpandedSelection();

    #endregion

    #region Protected Helpers

    protected void BuildNodeLookup()
    {
        _nodeLookup.Clear();

        void Walk(TreeNode<TItem, TKey> node)
        {
            _nodeLookup[node.Key] = node;
            foreach (var child in node.Children)
                Walk(child);
        }

        foreach (var root in _roots)
            Walk(root);
    }

    protected void ReconcileOrphans()
    {
        if (!_preserveOrphans)
        {
            _orphanItems.Clear();
            return;
        }

        // Move items back from orphan if they now exist in tree
        var toRemove = _orphanItems
            .Where(item => _nodeLookup.ContainsKey(_keySelector(item)))
            .ToList();

        foreach (var item in toRemove)
        {
            _orphanItems.Remove(item);
            _selectedKeys.Add(_keySelector(item));
        }
    }

    protected void CollectSubtreeKeys(TreeNode<TItem, TKey> node, HashSet<TKey> keys)
    {
        keys.Add(node.Key);
        foreach (var child in node.Children)
            CollectSubtreeKeys(child, keys);
    }

    protected bool IsSubtreeFullySelected(TreeNode<TItem, TKey> node)
    {
        if (!_selectedKeys.Contains(node.Key))
            return false;

        foreach (var child in node.Children)
        {
            if (!IsSubtreeFullySelected(child))
                return false;
        }

        return true;
    }

    #endregion

    public void SetVisibleKeys(IReadOnlySet<TKey>? visibleKeys)
    {
        _visibleKeys = visibleKeys;
    }
}