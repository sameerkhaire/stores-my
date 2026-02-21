using StoreUI.Pages.Components.Common.StoreHierarchySelector;

namespace StoreUI.Pages.Components.Hierarchy.Selection;

/// <summary>
/// Selection engine for single-select scenarios.
/// </summary>
internal sealed class SingleTreeSelectionEngine<TItem, TKey>(
    TreeSelectionOptions<TItem, TKey> options)
    : BaseTreeSelectionEngine<TItem, TKey>(options, default)
    where TKey : notnull
{
    private TKey? _selectedKey;

    public TItem? SelectedItem =>
        _selectedKey is not null && _nodeLookup.TryGetValue(_selectedKey, out var node)
            ? node.Item
            : default;

    public override void SetSelection(IEnumerable<TItem>? items)
    {
        _selectedKeys.Clear();
        _selectedKey = default;

        if (items is null)
            return;

        var item = items.FirstOrDefault();
        if (item is null)
            return;

        var key = _keySelector(item);

        if (_nodeLookup.ContainsKey(key))
        {
            _selectedKey = key;
            _selectedKeys.Add(key);
        }
    }

    public void SetSelection(TItem? item)
    {
        _selectedKeys.Clear();
        _selectedKey = default;

        if (item is null)
            return;

        var key = _keySelector(item);

        if (_nodeLookup.ContainsKey(key))
        {
            _selectedKey = key;
            _selectedKeys.Add(key);
        }
    }

    public override void Select(TKey key, bool includeDescendants = true)
    {
        if (!_nodeLookup.ContainsKey(key))
            return;

        _selectedKeys.Clear();
        _selectedKey = key;
        _selectedKeys.Add(key);
    }

    public override void Deselect(TKey key, bool includeDescendants = true)
    {
        if (_keyComparer.Equals(_selectedKey, key))
        {
            _selectedKey = default;
            _selectedKeys.Clear();
        }
    }

    public override void Toggle(TKey key)
    {
        if (_keyComparer.Equals(_selectedKey, key))
            Deselect(key);
        else
            Select(key);
    }

    public override void SelectAll() { /* No-op for single selection */ }

    public override SelectionState GetSelectionState(TKey key) =>
        _keyComparer.Equals(_selectedKey, key)
            ? SelectionState.Selected
            : SelectionState.Unselected;

    public override IReadOnlyCollection<TItem> GetCollapsedSelection() =>
        SelectedItem is not null ? [SelectedItem] : [];

    public override IReadOnlyCollection<TItem> GetExpandedSelection() =>
        GetCollapsedSelection();
}