using StoreUI.Pages.Components.Common.StoreHierarchySelector;

namespace StoreUI.Pages.Components.Hierarchy.Filter;

/// <summary>
/// Default implementation of <see cref="ITreeFilterEngine{TItem, TKey}"/>.
/// </summary>
internal sealed class TreeFilterEngine<TItem, TKey> : ITreeFilterEngine<TItem, TKey>
    where TKey : notnull
{
    private readonly Func<TItem, TKey> _keySelector;
    private readonly IEqualityComparer<TKey> _keyComparer;
    private readonly Func<TItem, string>? _textSelector;
    private readonly Func<TItem, string, bool>? _matchFunc;

    private IReadOnlyCollection<TreeNode<TItem, TKey>> _roots = [];
    private Dictionary<TKey, TreeNode<TItem, TKey>> _nodeLookup = new();

    private HashSet<TKey>? _visibleKeys;
    private HashSet<TKey>? _matchingKeys;
    private HashSet<TKey> _expandedKeys;
    private string? _filterTerm;

    public TreeFilterEngine(TreeFilterOptions<TItem, TKey> options)
    {
        _keySelector = options.KeySelector;
        _keyComparer = options.KeyComparer;
        _textSelector = options.TextSelector;
        _matchFunc = options.MatchFunc;
        _expandedKeys = new HashSet<TKey>(_keyComparer);
    }

    #region ITreeFilterEngine - State

    public string? FilterTerm => _filterTerm;

    public bool IsFiltered => _visibleKeys is not null;

    public IReadOnlySet<TKey>? VisibleKeys => _visibleKeys;

    public int MatchCount => _matchingKeys?.Count ?? 0;

    public IReadOnlySet<TKey> ExpandedKeys => _expandedKeys;

    #endregion

    #region ITreeFilterEngine - Initialization

    public void SetTree(IReadOnlyCollection<TreeNode<TItem, TKey>> roots)
    {
        _roots = roots;
        BuildNodeLookup();
        ReapplyCurrentFilter();
    }

    public void SetTree(
        IReadOnlyCollection<TreeNode<TItem, TKey>> roots,
        Dictionary<TKey, TreeNode<TItem, TKey>> nodeLookup)
    {
        _roots = roots;
        _nodeLookup = nodeLookup;
        ReapplyCurrentFilter();
    }

    #endregion

    #region ITreeFilterEngine - Operations

    public void ApplyFilter(string? term)
    {
        _filterTerm = term;

        if (string.IsNullOrWhiteSpace(term))
        {
            ClearFilter();
            return;
        }

        var trimmedTerm = term.Trim();
        ApplyFilter(item => MatchesText(item, trimmedTerm));
    }

    public void ApplyFilter(Func<TItem, bool>? predicate)
    {
        if (predicate is null)
        {
            ClearFilter();
            return;
        }

        // Reset all tracking sets for new filter
        _visibleKeys = new HashSet<TKey>(_keyComparer);
        _matchingKeys = new HashSet<TKey>(_keyComparer);
        _expandedKeys = new HashSet<TKey>(_keyComparer);

        foreach (var root in _roots)
            Visit(root, [], predicate);
    }

    public void ClearFilter()
    {
        _visibleKeys = null;
        _matchingKeys = null;
        _expandedKeys = new HashSet<TKey>(_keyComparer);
        _filterTerm = null;
    }

    #endregion

    #region ITreeFilterEngine - Query

    public bool IsVisible(TKey key) =>
        _visibleKeys is null || _visibleKeys.Contains(key);

    public bool IsMatch(TKey key) =>
        _matchingKeys is not null && _matchingKeys.Contains(key);

    public bool ShouldExpand(TKey key) =>
        IsFiltered && _expandedKeys.Contains(key);

    public IReadOnlyCollection<TItem> GetMatchingItems()
    {
        if (_matchingKeys is null || _matchingKeys.Count == 0)
            return [];

        return _matchingKeys
            .Where(_nodeLookup.ContainsKey)
            .Select(k => _nodeLookup[k].Item)
            .ToList();
    }

    #endregion

    #region Private Helpers

    private void BuildNodeLookup()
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

    private void ReapplyCurrentFilter()
    {
        if (_filterTerm is not null)
            ApplyFilter(_filterTerm);
        else
            ClearFilter();
    }

    private void Visit(
        TreeNode<TItem, TKey> node,
        List<TKey> ancestors,
        Func<TItem, bool> predicate)
    {
        ancestors.Add(node.Key);

        if (predicate(node.Item))
        {
            _matchingKeys!.Add(node.Key);

            // Add all ancestors to visible set AND expanded set
            for (int i = 0; i < ancestors.Count; i++)
            {
                var ancestorKey = ancestors[i];
                _visibleKeys!.Add(ancestorKey);

                // All ancestors except the matching node itself should be expanded
                if (i < ancestors.Count - 1)
                    _expandedKeys.Add(ancestorKey);
            }
        }

        foreach (var child in node.Children)
            Visit(child, ancestors, predicate);

        ancestors.RemoveAt(ancestors.Count - 1);
    }

    private bool MatchesText(TItem item, string term)
    {
        if (_matchFunc is not null)
            return _matchFunc(item, term);

        var text = _textSelector?.Invoke(item) ?? item?.ToString() ?? string.Empty;
        return text.Contains(term, StringComparison.OrdinalIgnoreCase);
    }

    #endregion
}