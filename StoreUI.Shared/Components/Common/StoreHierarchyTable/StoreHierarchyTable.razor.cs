using Microsoft.AspNetCore.Components;
using MudBlazor.Utilities;
using StoreUI.Pages.Components.Common.StoreHierarchySelector;
using StoreUI.Pages.Components.Hierarchy;
using StoreUI.Pages.Components.Hierarchy.Selection;

namespace StoreUI.Pages.Components.Common.StoreHierarchyTable;

/// <summary>
/// Displays a hierarchical table (tree grid) of <typeparamref name="TItem"/> instances where
/// each row can be expanded/collapsed and selected.
/// </summary>
/// <typeparam name="TItem">Type of the payload item stored in each tree node/row.</typeparam>
/// <typeparam name="TKey">Type of the unique key used to identify nodes. Must be non-nullable.</typeparam>
/// <remarks>
/// Uses <see cref="ITreeManager{TItem, TKey}"/> for tree building and selection management.
/// Expand/collapse state is managed via <see cref="TreeRow{TItem, TKey}"/> for table-specific rendering.
/// </remarks>
public partial class StoreHierarchyTable<TItem, TKey> : ComponentBase where TKey : notnull
{
    #region Parameters

    /// <summary>
    /// The fixed height of this table, as a CSS value.
    /// </summary>
    [Parameter]
    public string? Height { get; set; }

    /// <summary>
    /// Source items to display in the hierarchy.
    /// </summary>
    [Parameter]
    public IEnumerable<TItem> Items { get; set; } = [];

    /// <summary>
    /// Currently selected items.
    /// </summary>
    [Parameter]
    public HashSet<TItem> SelectedValues { get; set; } = [];

    /// <summary>
    /// Callback invoked when selection changes.
    /// </summary>
    [Parameter]
    public EventCallback<HashSet<TItem>> SelectedValuesChanged { get; set; }

    /// <summary>
    /// Comparer for item equality.
    /// </summary>
    [Parameter]
    public IEqualityComparer<TItem> ItemComparer { get; set; } = EqualityComparer<TItem>.Default;

    /// <summary>
    /// Comparer for key equality.
    /// </summary>
    [Parameter]
    public IEqualityComparer<TKey> KeyComparer { get; set; } = EqualityComparer<TKey>.Default;

    /// <summary>
    /// Function that returns the unique key for an item.
    /// </summary>
    [Parameter, EditorRequired]
    public Func<TItem, TKey> KeySelector { get; set; } = default!;

    /// <summary>
    /// Selector for parent key (flat list mode).
    /// </summary>
    [Parameter]
    public Func<TItem, TKey?>? ParentKeySelector { get; set; }

    /// <summary>
    /// Selector for child items (nested mode).
    /// </summary>
    [Parameter]
    public Func<TItem, IEnumerable<TItem>>? ChildrenSelector { get; set; }

    /// <summary>
    /// Function that returns the display name for an item.
    /// </summary>
    [Parameter]
    public Func<TItem, string> GetName { get; set; } = default!;

    /// <summary>
    /// Function that returns a description for an item.
    /// </summary>
    [Parameter]
    public Func<TItem, string> GetDescription { get; set; } = _ => string.Empty;

    /// <summary>
    /// When true, selecting all children auto-selects the parent.
    /// </summary>
    [Parameter]
    public bool AutoSelectParent { get; set; } = true;

    /// <summary>
    /// When true, enables indeterminate checkbox state.
    /// </summary>
    [Parameter]
    public bool TriState { get; set; } = true;

    /// <summary>
    /// When true, preserves expansion state when Items collection changes (e.g., on refresh).
    /// </summary>
    [Parameter]
    public bool PreserveExpansionOnRefresh { get; set; } = true;

    /// <summary>
    /// Template for additional header columns.
    /// </summary>
    [Parameter]
    public RenderFragment? HeaderTemplate { get; set; }

    /// <summary>
    /// Template for the tree column header.
    /// </summary>
    [Parameter]
    public RenderFragment? TreeHeaderTemplate { get; set; }

    /// <summary>
    /// Template for tree cell content.
    /// </summary>
    [Parameter]
    public RenderFragment<TreeRow<TItem, TKey>>? TreeCellTemplate { get; set; }

    /// <summary>
    /// Template for additional row columns.
    /// </summary>
    [Parameter]
    public RenderFragment<TreeRow<TItem, TKey>>? RowColumnsTemplate { get; set; }

    /// <summary>
    /// CSS class for tree column header.
    /// </summary>
    [Parameter]
    public string? TreeHeaderClass { get; set; }

    /// <summary>
    /// Colgroup template.
    /// </summary>
    [Parameter]
    public RenderFragment? ColGroup { get; set; }

    /// <summary>
    /// Toolbar content.
    /// </summary>
    [Parameter]
    public RenderFragment? ToolBarContent { get; set; }

    /// <summary>
    /// Pager content.
    /// </summary>
    [Parameter]
    public RenderFragment? PagerContent { get; set; }

    #endregion

    #region Internal State

    /// <summary>
    /// Tree manager for building and selection.
    /// </summary>
    private ITreeManager<TItem, TKey>? _treeManager;

    /// <summary>
    /// Cached options for change detection.
    /// </summary>
    private TreeManagerOptions<TItem, TKey>? _lastManagerOptions;

    /// <summary>
    /// Reference to last Items for change detection.
    /// </summary>
    private IEnumerable<TItem>? _lastItemsRef;

    /// <summary>
    /// Flattened rows for table rendering.
    /// </summary>
    private List<TreeRow<TItem, TKey>> _allRows = [];

    /// <summary>
    /// Row lookup by key.
    /// </summary>
    private Dictionary<TKey, TreeRow<TItem, TKey>> _rowLookup = [];

    /// <summary>
    /// Tracks expanded keys to preserve state across refreshes.
    /// </summary>
    private HashSet<TKey> _expandedKeys = [];

    /// <summary>
    /// Visible rows (filtered by expansion state).
    /// </summary>
    private List<TreeRow<TItem, TKey>> _visibleRows =>
        [.. _allRows.Where(x => x.IsVisible)];

    /// <summary>
    /// True when all rows are selected.
    /// </summary>
    private bool IsAllSelected =>
        _allRows.Count > 0 && _allRows.All(r => r.IsSelected);

    /// <summary>
    /// True when selection is indeterminate.
    /// </summary>
    private bool IsHeaderIndeterminate =>
        _allRows.Any(r => r.IsSelected || r.IsIndeterminate) && !IsAllSelected;

    /// <summary>
    /// Combined CSS class for tree header.
    /// </summary>
    private string InnerTreeHeaderClass =>
        new CssBuilder("tree-col")
            .AddClass(TreeHeaderClass)
            .Build();

    #endregion

    #region Lifecycle

    protected override void OnParametersSet()
    {
        EnsureTreeManager();
        BuildTreeIfNeeded();
        SyncSelectionFromParameter();
    }

    #endregion

    #region Tree Manager Setup

    private void EnsureTreeManager()
    {
        var currentOptions = CreateManagerOptions();

        if (_treeManager is null || !OptionsAreEquivalent(_lastManagerOptions, currentOptions))
        {
            _treeManager = new TreeManager<TItem, TKey>(currentOptions);
            _lastManagerOptions = currentOptions;
            _lastItemsRef = null; // Force rebuild
        }
    }

    private TreeManagerOptions<TItem, TKey> CreateManagerOptions()
    {
        return new TreeManagerOptions<TItem, TKey>
        {
            KeySelector = KeySelector,
            ParentKeySelector = ParentKeySelector,
            ChildrenSelector = ChildrenSelector,
            KeyComparer = KeyComparer,
            ItemComparer = ItemComparer,
            SelectionEngineFactory = CreateSelectionEngine,
            FilterEngineFactory = null // Table doesn't use filtering
        };
    }

    private ITreeSelectionEngine<TItem, TKey> CreateSelectionEngine(TreeManagerOptions<TItem, TKey> opts)
    {
        return new MultiTreeSelectionEngine<TItem, TKey>(new TreeSelectionOptions<TItem, TKey>
        {
            KeySelector = opts.KeySelector,
            KeyComparer = opts.KeyComparer,
            ItemComparer = opts.ItemComparer,
            AutoSelectParent = AutoSelectParent,
            TriState = TriState
        });
    }

    private static bool OptionsAreEquivalent(
        TreeManagerOptions<TItem, TKey>? a,
        TreeManagerOptions<TItem, TKey>? b)
    {
        if (a is null || b is null)
            return false;

        return ReferenceEquals(a.KeySelector, b.KeySelector)
            && ReferenceEquals(a.ParentKeySelector, b.ParentKeySelector)
            && ReferenceEquals(a.ChildrenSelector, b.ChildrenSelector);
    }

    #endregion

    #region Tree Building

    private void BuildTreeIfNeeded()
    {
        if (Items is null)
        {
            _allRows = [];
            _rowLookup = [];
            return;
        }

        if (ReferenceEquals(_lastItemsRef, Items))
            return;

        // Save current expanded state before rebuild
        SaveExpandedState();

        // Build tree via manager
        _treeManager!.BuildTree(Items);

        // Convert to TreeRows for table rendering
        BuildRows();

        // Restore expansion state or initialize defaults
        RestoreOrInitializeExpansionState();

        _lastItemsRef = Items;
    }

    private void BuildRows()
    {
        _allRows = [];
        _rowLookup = new Dictionary<TKey, TreeRow<TItem, TKey>>(KeyComparer);

        foreach (var root in _treeManager!.Roots)
            BuildRowRecursive(root, level: 0);
    }

    private void BuildRowRecursive(TreeNode<TItem, TKey> node, int level)
    {
        var row = new TreeRow<TItem, TKey>
        {
            Node = node,
            Level = level
        };

        _allRows.Add(row);
        _rowLookup[node.Key] = row;

        foreach (var child in node.Children)
            BuildRowRecursive(child, level + 1);
    }

    /// <summary>
    /// Saves the current expanded keys for restoration after rebuild.
    /// </summary>
    private void SaveExpandedState()
    {
        if (!PreserveExpansionOnRefresh)
            return;

        // Only save if we have existing rows (not first load)
        if (_allRows.Count > 0)
        {
            _expandedKeys = _allRows
                .Where(r => r.IsExpanded)
                .Select(r => r.Key)
                .ToHashSet(KeyComparer);
        }
    }

    /// <summary>
    /// Restores expansion state from saved keys, or initializes defaults for new items.
    /// </summary>
    private void RestoreOrInitializeExpansionState()
    {
        foreach (var row in _allRows)
        {
            // Check if this key was previously expanded
            var wasExpanded = PreserveExpansionOnRefresh && _expandedKeys.Contains(row.Key);

            row.IsExpanded = wasExpanded;
            row.IsSelected = false;
            row.IsIndeterminate = false;

            // Visibility logic: visible if root OR if all ancestors are expanded
            row.IsVisible = ShouldBeVisible(row);
        }
    }

    /// <summary>
    /// Determines if a row should be visible based on ancestor expansion state.
    /// </summary>
    private bool ShouldBeVisible(TreeRow<TItem, TKey> row)
    {
        // Roots are always visible
        if (row.ParentKey is null)
            return true;

        // Check if parent exists and is expanded
        if (!_rowLookup.TryGetValue(row.ParentKey, out var parent))
            return true; // Parent not found, treat as root

        // Visible only if parent is expanded AND parent is visible
        return parent.IsExpanded && ShouldBeVisible(parent);
    }

    #endregion

    #region Expand/Collapse (UI-specific, not in engine)

    private void Toggle(TreeRow<TItem, TKey> row)
    {
        row.IsExpanded = !row.IsExpanded;

        foreach (var child in row.Children ?? [])
            SetVisibility(child.Key, row.IsExpanded);
    }

    private void SetVisibility(TKey key, bool visible)
    {
        if (!_rowLookup.TryGetValue(key, out var row))
            return;

        row.IsVisible = visible;

        if (!visible)
        {
            row.IsExpanded = false;
            foreach (var child in row.Children ?? [])
                SetVisibility(child.Key, false);
        }
    }

    /// <summary>
    /// Expands all rows.
    /// </summary>
    public void ExpandAll()
    {
        foreach (var row in _allRows)
        {
            row.IsExpanded = true;
            row.IsVisible = true;
            _expandedKeys.Add(row.Key);
        }
    }

    /// <summary>
    /// Collapses all rows to show only roots.
    /// </summary>
    public void CollapseAll()
    {
        _expandedKeys.Clear();

        foreach (var row in _allRows)
        {
            row.IsExpanded = false;
            row.IsVisible = row.ParentKey is null;
        }
    }

    /// <summary>
    /// Clears the preserved expansion state. Call this when you want a fresh start.
    /// </summary>
    public void ClearExpansionState()
    {
        _expandedKeys.Clear();
    }

    #endregion

    #region Selection (via TreeManager)

    private void SyncSelectionFromParameter()
    {
        _treeManager!.Selection.SetSelection(SelectedValues);
        SyncRowSelectionState();
    }

    private void SyncRowSelectionState()
    {
        foreach (var row in _allRows)
        {
            var state = _treeManager!.Selection.GetSelectionState(row.Key);
            row.IsSelected = state == SelectionState.Selected;
            row.IsIndeterminate = state == SelectionState.Indeterminate;
        }
    }

    private async Task ToggleSelection(TreeRow<TItem, TKey> row, bool value)
    {
        if (value)
            _treeManager!.Selection.Select(row.Key, includeDescendants: true);
        else
            _treeManager!.Selection.Deselect(row.Key, includeDescendants: true);

        SyncRowSelectionState();
        await NotifySelectionChanged();
    }

    private async Task ToggleSelectAll(bool value)
    {
        if (value)
            _treeManager!.Selection.SelectAll();
        else
            _treeManager!.Selection.DeselectAll();

        SyncRowSelectionState();
        await NotifySelectionChanged();
    }

    private async Task NotifySelectionChanged()
    {
        var selectedItems = _treeManager!.Selection.SelectedItems
            .ToHashSet(ItemComparer);

        if (SelectedValuesChanged.HasDelegate)
            await SelectedValuesChanged.InvokeAsync(selectedItems);
    }

    #endregion
}
