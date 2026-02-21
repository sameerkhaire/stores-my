using Microsoft.AspNetCore.Components;
using Microsoft.AspNetCore.Components.Web;
using MudBlazor;
using MudBlazor.Utilities;
using Nextended.Core.Extensions;
using StoresUI.Shared.Resources;
using StoreUI.Pages.Components.Hierarchy;
using StoreUI.Pages.Components.Hierarchy.Filter;
using StoreUI.Pages.Components.Hierarchy.Selection;
using StoreUI.Pages.Interfaces;

namespace StoreUI.Pages.Components.Common.StoreHierarchySelector;

/// <summary>
/// Controls how multi-selection results are returned to consumers via
/// <see cref="StoreHierarchySelector{TItem, TKey}.SelectedValuesChanged"/>.
/// </summary>
public enum MultiSelectionReturnMode
{
    /// <summary>
    /// Returns only the topmost selected ancestor when all its descendants are selected.
    /// </summary>
    /// <example>
    /// Given: Parent → Child1, Child2, Child3 (all selected)
    /// Returns: [Parent]
    /// </example>
    ParentsOnly = 0,

    /// <summary>
    /// Returns the fully expanded selection including all explicitly selected items
    /// and all descendants implied by parent selection.
    /// </summary>
    /// <example>
    /// Given: Parent → Child1, Child2, Child3 (all selected)
    /// Returns: [Parent, Child1, Child2, Child3]
    /// </example>
    Expanded = 1
}

public partial class StoreHierarchySelector<TItem, TKey> : ComponentBase where TKey : notnull
{
    #region Internal State

    /// <summary>
    /// Injected timer service used for debouncing search input.
    /// </summary>
    [Inject]
    private ITimerService TimerService { get; set; } = default!;

    /// <summary>
    /// Tracks the current debounce timer ID for cancellation.
    /// </summary>
    private Guid? _searchDebounceId;

    /// <summary>
    /// Reference to the search input field for programmatic focus and selection.
    /// </summary>
    private MudTextField<string>? _inputElementReference;

    /// <summary>
    /// Reference to the underlying MudTreeView for expand/collapse operations.
    /// </summary>
    private MudTreeView<TItem>? _treeView;

    /// <summary>
    /// Indicates whether the dropdown popover is currently open.
    /// </summary>
    private bool _open;

    /// <summary>
    /// The current search/filter text entered by the user.
    /// </summary>
    private string _searchText = string.Empty;

    /// <summary>
    /// Cached reference to the last Items collection to detect changes.
    /// </summary>
    private IReadOnlyCollection<TItem>? _lastItems;

    /// <summary>
    /// The tree manager that coordinates tree building, selection, and filtering engines.
    /// </summary>
    private ITreeManager<TItem, TKey>? _treeManager;

    /// <summary>
    /// Cached options used to create the current tree manager, for change detection.
    /// </summary>
    private TreeManagerOptions<TItem, TKey>? _lastManagerOptions;

    #endregion

    #region Computed Properties

    /// <summary>
    /// Gets the root nodes of the current tree structure.
    /// </summary>
    private IReadOnlyCollection<TreeNode<TItem, TKey>> Roots =>
        _treeManager?.Roots ?? [];

    /// <summary>
    /// Gets whether the tree should auto-expand nodes.
    /// Returns <c>true</c> when <see cref="AutoExpand"/> is enabled or when filtering is active.
    /// </summary>
    private bool AutoExpandFiltered =>
        AutoExpand || !string.IsNullOrWhiteSpace(_searchText);

    /// <summary>
    /// Gets whether the current filter has any matching results.
    /// </summary>
    private bool HasMatches =>
        _treeManager?.Filter.VisibleKeys is { Count: > 0 };

    /// <summary>
    /// Gets whether the popup should display content.
    /// Shows all items when no filter is active, or only matches when filtering.
    /// </summary>
    private bool HasPopupContent =>
        string.IsNullOrWhiteSpace(_searchText)
            ? Roots.Count > 0
            : HasMatches;

    /// <summary>
    /// Gets the chip items to display, limited by <see cref="MaxVisibleChips"/>.
    /// </summary>
    private IEnumerable<TItem> VisibleChipItems =>
        GetChipItems().Take(MaxVisibleChips);

    /// <summary>
    /// Gets the count of selected items not shown as chips.
    /// </summary>
    private int HiddenChipCount =>
        Math.Max(0, GetChipItems().Count() - MaxVisibleChips);

    /// <summary>
    /// Gets the computed CSS class for the outer field.
    /// </summary>
    private string InnerFieldClass =>
        new CssBuilder("cursor-pointer")
            .AddClass(Class, !string.IsNullOrEmpty(Class))
            .Build();

    /// <summary>
    /// Gets the computed CSS class for the label/input area.
    /// </summary>
    private string InnerInputClass =>
        new CssBuilder("hierarchy-text")
            .AddClass("no-padding")
            .AddClass("ma-0")
            .AddClass(InputClass)
            .Build();

    /// <summary>
    /// Gets the computed CSS class for tree view item text.
    /// </summary>
    private string InnerTreeViewTextClass =>
        new CssBuilder("hierarchy-text")
            .AddClass(TreeViewTextClass)
            .Build();

    /// <summary>
    /// Gets the computed CSS class for the tree view container.
    /// </summary>
    private string InnerTreeViewClass =>
        new CssBuilder()
            .AddClass(TreeViewClass)
            .Build();

    /// <summary>
    /// Gets the selected values for binding to <see cref="MudTreeView{T}.SelectedValues"/>.
    /// Only includes items that are currently visible (not filtered out).
    /// Hidden selections are tracked internally by the selection engine.
    /// </summary>
    private HashSet<TItem> TreeViewSelectedValues
    {
        get
        {
            if (_treeManager is null)
                return [];

            // Only return items that are both selected AND visible
            // Hidden items are managed internally, not passed to MudTreeView
            return _treeManager.Selection.SelectedItems
                .Where(item => _treeManager.Filter.IsVisible(KeySelector(item)))
                .ToHashSet(ItemComparer);
        }
    }

    /// <summary>
    /// Disables MudTreeView's AutoSelectParent when filtering is active.
    /// Our selection engine handles parent selection based on the actual tree structure.
    /// </summary>
    private bool EffectiveAutoSelectParent =>
        AutoSelectParent && !IsFilterActive;

    /// <summary>
    /// Disables MudTreeView's TriState when filtering is active to prevent
    /// incorrect indeterminate states based on filtered children.
    /// </summary>
    private bool EffectiveTriState =>
        TriState && !IsFilterActive;

    /// <summary>
    /// Indicates whether a search filter is currently active.
    /// </summary>
    private bool IsFilterActive =>
        _treeManager?.Filter.IsFiltered ?? false;

    /// <summary>
    /// Determines if a node should be expanded based on filter state.
    /// When filtering, expands ancestors of matching nodes.
    /// </summary>
    private bool ShouldNodeExpand(TKey key) =>
        _treeManager?.Filter.ShouldExpand(key) ?? false;

    #endregion

    #region Parameters

    /// <summary>
    /// Gets or sets the collection of items to be rendered in the hierarchy.
    /// </summary>
    [Parameter]
    public IReadOnlyList<TItem> Items { get; set; } = [];

    /// <summary>
    /// Gets or sets the function used to extract the unique key from an item.
    /// </summary>
    /// <remarks>
    /// This is required and must return a unique value for each item.
    /// </remarks>
    [Parameter, EditorRequired]
    public Func<TItem, TKey> KeySelector { get; set; } = default!;

    /// <summary>
    /// Gets or sets the selector that returns the parent key for flat-list tree building.
    /// </summary>
    /// <remarks>
    /// Return <c>null</c> to indicate a root node. Ignored when <see cref="ChildrenSelector"/> is provided.
    /// </remarks>
    [Parameter]
    public Func<TItem, TKey?>? ParentIdSelector { get; set; }

    /// <summary>
    /// Gets or sets the selector that returns child items for nested tree building.
    /// </summary>
    /// <remarks>
    /// When provided, takes precedence over <see cref="ParentIdSelector"/>.
    /// </remarks>
    [Parameter]
    public Func<TItem, IEnumerable<TItem>>? ChildrenSelector { get; set; }

    /// <summary>
    /// Gets or sets the function that returns the display text for an item.
    /// </summary>
    /// <remarks>
    /// Also used for default text-based search when <see cref="SearchFunc"/> is not provided.
    /// Falls back to <c>ToString()</c> if not specified.
    /// </remarks>
    [Parameter]
    public Func<TItem, string>? TextSelector { get; set; }

    /// <summary>
    /// Gets or sets the custom search predicate for filtering items.
    /// </summary>
    /// <remarks>
    /// Signature: (item, searchTerm) → bool. If not provided, performs case-insensitive
    /// substring match on the value from <see cref="TextSelector"/>.
    /// </remarks>
    [Parameter]
    public Func<TItem, string, bool>? SearchFunc { get; set; }

    /// <summary>
    /// Gets or sets the debounce delay in milliseconds for search input.
    /// </summary>
    /// <remarks>Defaults to 200ms.</remarks>
    [Parameter]
    public int SearchDebounceMilliseconds { get; set; } = 200;

    /// <summary>
    /// Gets or sets whether selection is cleared when the search input becomes empty.
    /// </summary>
    /// <remarks>Only applies to <see cref="SelectionMode.SingleSelection"/>. Defaults to <c>true</c>.</remarks>
    [Parameter]
    public bool ResetSelectionOnEmptySearch { get; set; } = true;

    /// <summary>
    /// Gets or sets the template displayed when there are no items or no search matches.
    /// </summary>
    [Parameter]
    public RenderFragment? NoItemsTemplate { get; set; }

    /// <summary>
    /// Gets or sets the CSS class(es) applied to the root component.
    /// </summary>
    [Parameter]
    public string? Class { get; set; }

    /// <summary>
    /// Gets or sets the inline CSS styles applied to the root component.
    /// </summary>
    [Parameter]
    public string? Style { get; set; }

    /// <summary>
    /// Gets or sets the CSS class(es) applied to the input area.
    /// </summary>
    [Parameter]
    public string? InputClass { get; set; }

    /// <summary>
    /// Gets or sets the inline CSS styles applied to the label/input area.
    /// </summary>
    [Parameter]
    public string? LabelStyle { get; set; }

    /// <summary>
    /// Gets or sets the CSS class(es) applied to tree view item text.
    /// </summary>
    [Parameter]
    public string? TreeViewTextClass { get; set; }

    /// <summary>
    /// Gets or sets the CSS class(es) applied to the tree view container.
    /// </summary>
    [Parameter]
    public string? TreeViewClass { get; set; }

    /// <summary>
    /// Gets or sets the inline CSS styles applied to the tree view container.
    /// </summary>
    [Parameter]
    public string? TreeViewStyle { get; set; }

    /// <summary>
    /// Gets or sets whether to display the field in an error state.
    /// </summary>
    [Parameter]
    public bool Error { get; set; }

    /// <summary>
    /// Gets or sets the error message displayed when <see cref="Error"/> is <c>true</c>.
    /// </summary>
    [Parameter]
    public string? ErrorText { get; set; }

    /// <summary>
    /// Gets or sets the helper text displayed below the field.
    /// </summary>
    [Parameter]
    public string? HelperText { get; set; }

    /// <summary>
    /// Gets or sets the placeholder text displayed when the input is empty.
    /// </summary>
    [Parameter]
    public string? Placeholder { get; set; }

    /// <summary>
    /// Gets or sets whether the field spans the full width of its container.
    /// </summary>
    [Parameter]
    public bool FullWidth { get; set; }

    /// <summary>
    /// Gets or sets the visual variant of the field.
    /// </summary>
    /// <remarks>Defaults to <see cref="Variant.Outlined"/>.</remarks>
    [Parameter]
    public Variant Variant { get; set; } = Variant.Outlined;

    /// <summary>
    /// Gets or sets whether the field is disabled.
    /// </summary>
    [Parameter]
    public bool Disabled { get; set; }

    /// <summary>
    /// Gets or sets the adornment icon displayed at the field edge.
    /// </summary>
    [Parameter]
    public string? AdornmentIcon { get; set; } = AppIcons.Outlined.ChevronDown;

    /// <summary>
    /// Gets or sets the adornment text displayed at the field edge.
    /// </summary>
    [Parameter]
    public string? AdornmentText { get; set; }

    /// <summary>
    /// Gets or sets the position of the adornment.
    /// </summary>
    /// <remarks>Defaults to <see cref="Adornment.End"/>.</remarks>
    [Parameter]
    public Adornment Adornment { get; set; } = Adornment.End;

    /// <summary>
    /// Gets or sets the color of the adornment.
    /// </summary>
    [Parameter]
    public Color AdornmentColor { get; set; } = Color.Secondary;

    /// <summary>
    /// The <c>aria-label</c> for the adornment.
    /// </summary>
    /// <remarks>
    /// Defaults to <c>null</c>.
    /// </remarks>
    [Parameter]
    public string? AdornmentAriaLabel { get; set; }

    /// <summary>
    /// Gets or sets the size of the adornment icon.
    /// </summary>
    [Parameter]
    public Size IconSize { get; set; } = Size.Medium;

    /// <summary>
    /// Callback invoked when the adornment is clicked.
    /// </summary>
    [Parameter]
    public EventCallback<MouseEventArgs> OnAdornmentClick { get; set; }

    /// <summary>
    /// Gets or sets whether to display inner padding in the field.
    /// </summary>
    [Parameter]
    public bool InnerPadding { get; set; } = true;

    /// <summary>
    /// Gets or sets whether to display an underline on the field.
    /// </summary>
    [Parameter]
    public bool Underline { get; set; } = true;

    /// <summary>
    /// Gets or sets the margin around the field.
    /// </summary>
    [Parameter]
    public Margin Margin { get; set; } = Margin.Dense;

    /// <summary>
    /// Gets or sets the selection mode (single or multi-selection).
    /// </summary>
    /// <remarks>Defaults to <see cref="SelectionMode.SingleSelection"/>.</remarks>
    [Parameter]
    public SelectionMode SelectionMode { get; set; } = SelectionMode.SingleSelection;

    /// <summary>
    /// Gets or sets the currently selected item in single-selection mode.
    /// </summary>
    [Parameter]
    public TItem? SelectedValue { get; set; }

    /// <summary>
    /// Callback invoked when <see cref="SelectedValue"/> changes.
    /// </summary>
    [Parameter]
    public EventCallback<TItem?> SelectedValueChanged { get; set; }

    /// <summary>
    /// Gets or sets the currently selected items in multi-selection mode.
    /// </summary>
    [Parameter]
    public IReadOnlyCollection<TItem>? SelectedValues { get; set; }

    /// <summary>
    /// Gets or sets how multi-selection results are returned.
    /// </summary>
    /// <remarks>Defaults to <see cref="MultiSelectionReturnMode.Expanded"/>.</remarks>
    [Parameter]
    public MultiSelectionReturnMode MultiSelectionValueMode { get; set; } = MultiSelectionReturnMode.Expanded;

    /// <summary>
    /// Callback invoked when <see cref="SelectedValues"/> changes.
    /// </summary>
    [Parameter]
    public EventCallback<IReadOnlyCollection<TItem>?> SelectedValuesChanged { get; set; }

    /// <summary>
    /// Gets or sets the fixed height of the tree view popup.
    /// </summary>
    /// <remarks>Accepts CSS values like "500px" or "50%".</remarks>
    [Parameter]
    public string? HierarchyHeight { get; set; }

    /// <summary>
    /// Gets or sets the maximum height of the tree view popup.
    /// </summary>
    /// <remarks>Defaults to "300px".</remarks>
    [Parameter]
    public string? HierarchyMaxHeight { get; set; } = "300px";

    /// <summary>
    /// Gets or sets whether clicking a node expands/collapses it.
    /// </summary>
    [Parameter]
    public bool ExpandOnClick { get; set; }

    /// <summary>
    /// Gets or sets whether double-clicking a node expands/collapses it.
    /// </summary>
    [Parameter]
    public bool ExpandOnDoubleClick { get; set; }

    /// <summary>
    /// Gets or sets whether the tree auto-expands to reveal selected items.
    /// </summary>
    [Parameter]
    public bool AutoExpand { get; set; }

    /// <summary>
    /// Gets or sets whether selecting all children automatically selects the parent.
    /// </summary>
    /// <remarks>Only applies to multi-selection mode. Defaults to <c>true</c>.</remarks>
    [Parameter]
    public bool AutoSelectParent { get; set; } = true;

    /// <summary>
    /// Gets or sets whether checkboxes show indeterminate state for partial selection.
    /// </summary>
    /// <remarks>Only applies to multi-selection mode. Defaults to <c>true</c>.</remarks>
    [Parameter]
    public bool TriState { get; set; } = true;

    /// <summary>
    /// Gets or sets whether to show only parent items.
    /// </summary>
    /// <remarks>Currently not implemented.</remarks>
    [Parameter]
    public bool ShowParentOnly { get; set; }

    /// <summary>
    /// Gets or sets whether scrolling is locked when the popup is open.
    /// </summary>
    [Parameter]
    public bool LockScroll { get; set; }

    /// <summary>
    /// Gets or sets the equality comparer used for item comparisons.
    /// </summary>
    [Parameter]
    public IEqualityComparer<TItem> ItemComparer { get; set; } = EqualityComparer<TItem>.Default;

    /// <summary>
    /// Gets or sets the equality comparer used for key comparisons.
    /// </summary>
    [Parameter]
    public IEqualityComparer<TKey> KeyComparer { get; set; } = EqualityComparer<TKey>.Default;

    /// <summary>
    /// Gets or sets the maximum number of selection chips to display.
    /// </summary>
    /// <remarks>Additional selections show as "+N more". Defaults to 3.</remarks>
    [Parameter]
    public int MaxVisibleChips { get; set; } = 3;

    /// <summary>
    /// Typography for the input text.
    /// </summary>
    [Parameter]
    public Typo Typo { get; set; } = Typo.input;

    #endregion

    #region Lifecycle

    /// <summary>
    /// Called when component parameters are set. Ensures the tree manager is initialized,
    /// rebuilds the tree if needed, and synchronizes selection state.
    /// </summary>
    protected override void OnParametersSet()
    {
        EnsureTreeManager();
        BuildTreeIfNeeded();
        SyncSelection();
    }

    #endregion

    #region Tree Manager Setup

    /// <summary>
    /// Ensures the tree manager is created and up-to-date with current parameters.
    /// Recreates the manager if structural options have changed.
    /// </summary>
    private void EnsureTreeManager()
    {
        var currentOptions = CreateManagerOptions();

        if (_treeManager is null || !OptionsAreEquivalent(_lastManagerOptions, currentOptions))
        {
            _treeManager = new TreeManager<TItem, TKey>(currentOptions);
            _lastManagerOptions = currentOptions;
            _lastItems = null; // Force tree rebuild
        }
    }

    /// <summary>
    /// Creates the configuration options for the tree manager based on current parameters.
    /// </summary>
    /// <returns>A new <see cref="TreeManagerOptions{TItem, TKey}"/> instance.</returns>
    private TreeManagerOptions<TItem, TKey> CreateManagerOptions()
    {
        return new TreeManagerOptions<TItem, TKey>
        {
            KeySelector = KeySelector,
            ParentKeySelector = ParentIdSelector,
            ChildrenSelector = ChildrenSelector,
            KeyComparer = KeyComparer,
            ItemComparer = ItemComparer,
            SelectionEngineFactory = CreateSelectionEngine,
            FilterEngineFactory = CreateFilterEngine
        };
    }

    /// <summary>
    /// Factory method that creates the appropriate selection engine based on <see cref="SelectionMode"/>.
    /// </summary>
    /// <param name="opts">The tree manager options.</param>
    /// <returns>A single or multi-selection engine instance.</returns>
    private ITreeSelectionEngine<TItem, TKey> CreateSelectionEngine(TreeManagerOptions<TItem, TKey> opts)
    {
        var selectionOptions = new TreeSelectionOptions<TItem, TKey>
        {
            KeySelector = opts.KeySelector,
            KeyComparer = opts.KeyComparer,
            ItemComparer = opts.ItemComparer,
            AutoSelectParent = AutoSelectParent,
            TriState = TriState
        };

        return SelectionMode == SelectionMode.SingleSelection
            ? new SingleTreeSelectionEngine<TItem, TKey>(selectionOptions)
            : new MultiTreeSelectionEngine<TItem, TKey>(selectionOptions);
    }

    /// <summary>
    /// Factory method that creates the filter engine with current search configuration.
    /// </summary>
    /// <param name="opts">The tree manager options.</param>
    /// <returns>A new filter engine instance.</returns>
    private ITreeFilterEngine<TItem, TKey> CreateFilterEngine(TreeManagerOptions<TItem, TKey> opts)
    {
        return new TreeFilterEngine<TItem, TKey>(new TreeFilterOptions<TItem, TKey>
        {
            KeySelector = opts.KeySelector,
            KeyComparer = opts.KeyComparer,
            TextSelector = TextSelector,
            MatchFunc = SearchFunc
        });
    }

    /// <summary>
    /// Compares two option instances to determine if they are structurally equivalent.
    /// Only compares options that would require manager recreation if changed.
    /// </summary>
    /// <param name="a">First options instance.</param>
    /// <param name="b">Second options instance.</param>
    /// <returns><c>true</c> if the options are equivalent; otherwise <c>false</c>.</returns>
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

    #region Tree Build

    /// <summary>
    /// Builds the tree structure if the <see cref="Items"/> collection has changed.
    /// Also reapplies the current filter after rebuilding.
    /// </summary>
    private void BuildTreeIfNeeded()
    {
        if (ReferenceEquals(_lastItems, Items))
            return;

        _treeManager!.BuildTree(Items);
        _lastItems = Items;

        ApplyFilter();
    }

    #endregion

    #region Selection

    /// <summary>
    /// Synchronizes the internal selection engine state with the bound selection parameters.
    /// </summary>
    private void SyncSelection()
    {
        if (SelectionMode == SelectionMode.SingleSelection)
            SyncSingleSelection();
        else
            SyncMultiSelection();
    }

    /// <summary>
    /// Synchronizes single-selection mode state and updates display text.
    /// </summary>
    private void SyncSingleSelection()
    {
        if (SelectedValue is not null)
        {
            _treeManager!.Selection.SetSelection([SelectedValue]);
        }
        else
        {
            _treeManager!.Selection.DeselectAll();
        }

        if (string.IsNullOrWhiteSpace(_searchText))
            _searchText = GetNodeText(SelectedValue);
    }

    /// <summary>
    /// Synchronizes multi-selection mode state from the bound collection.
    /// </summary>
    private void SyncMultiSelection()
    {
        _treeManager!.Selection.SetSelection(SelectedValues);
    }

    /// <summary>
    /// Handles selection changes from the tree view in single-selection mode.
    /// </summary>
    /// <param name="item">The newly selected item.</param>
    private async Task OnSelectedValueChanged(TItem item)
    {
        SelectedValue = item;
        _searchText = GetNodeText(item);
        _open = false;

        _treeManager!.Selection.SetSelection([item]);

        if (SelectedValueChanged.HasDelegate)
            await SelectedValueChanged.InvokeAsync(item);

        ApplyFilter();
    }

    /// <summary>
    /// Handles selection changes from the tree view in multi-selection mode.
    /// Transforms the selection based on <see cref="MultiSelectionValueMode"/>.
    /// </summary>
    /// <param name="items">The new selection from the tree view.</param>
    private async Task OnSelectedValuesChanged(IReadOnlyCollection<TItem>? items)
    {
        _treeManager!.Selection.SetSelection(items);

        var result = MultiSelectionValueMode switch
        {
            MultiSelectionReturnMode.ParentsOnly => _treeManager.Selection.GetCollapsedSelection(),
            MultiSelectionReturnMode.Expanded => _treeManager.Selection.GetExpandedSelection(),
            _ => _treeManager.Selection.GetCollapsedSelection()
        };

        if (SelectedValuesChanged.HasDelegate)
            await SelectedValuesChanged.InvokeAsync(result);
    }

    /// <summary>
    /// Removes an item from the selection when its chip close button is clicked.
    /// Handles both tree items and orphan items.
    /// </summary>
    /// <param name="item">The item to remove from selection.</param>
    private async Task RemoveSelected(TItem item)
    {
        var key = KeySelector(item);

        if (_treeManager!.Selection.OrphanItems.Contains(item))
        {
            // Remove orphan by rebuilding selection without it
            var currentSelection = _treeManager.Selection.SelectedItems
                .Union(_treeManager.Selection.OrphanItems)
                .Where(x => !ItemComparer.Equals(x, item));

            _treeManager.Selection.SetSelection(currentSelection);
        }
        else
        {
            // Deselect from tree (includes all descendants)
            _treeManager.Selection.Deselect(key, includeDescendants: true);
        }

        await NotifySelectionChanged();
    }

    /// <summary>
    /// Notifies the consumer of selection changes via the appropriate callback.
    /// </summary>
    private async Task NotifySelectionChanged()
    {
        var result = MultiSelectionValueMode switch
        {
            MultiSelectionReturnMode.ParentsOnly => _treeManager!.Selection.GetCollapsedSelection(),
            MultiSelectionReturnMode.Expanded => _treeManager!.Selection.GetExpandedSelection(),
            _ => _treeManager!.Selection.GetCollapsedSelection()
        };

        if (SelectedValuesChanged.HasDelegate)
            await SelectedValuesChanged.InvokeAsync(result);
    }

    /// <summary>
    /// Clears all selection and notifies the consumer.
    /// </summary>
    private async Task ResetSelectionAsync()
    {
        _treeManager!.Selection.DeselectAll();

        if (SelectionMode == SelectionMode.SingleSelection)
        {
            SelectedValue = default;
            if (SelectedValueChanged.HasDelegate)
                await SelectedValueChanged.InvokeAsync(SelectedValue);
        }
        else
        {
            if (SelectedValuesChanged.HasDelegate)
                await SelectedValuesChanged.InvokeAsync([]);
        }
    }

    #endregion

    #region Filtering

    /// <summary>
    /// Applies the current search text to the filter engine and syncs visible keys to selection engine.
    /// </summary>
    private void ApplyFilter()
    {
        _treeManager!.Filter.ApplyFilter(_searchText);
        _treeManager.Selection.SetVisibleKeys(_treeManager.Filter.VisibleKeys);
    }

    /// <summary>
    /// Handles search input changes. Opens the menu and schedules debounced filtering.
    /// </summary>
    /// <param name="value">The new search text.</param>
    private async Task OnSearchChanged(string value)
    {   
        _searchText = value ?? string.Empty;

        if (ResetSelectionOnEmptySearch
            && SelectionMode == SelectionMode.SingleSelection
            && string.IsNullOrWhiteSpace(_searchText))
        {
            await ResetSelectionAsync();
        }

        OpenMenu();

        if (string.IsNullOrWhiteSpace(_searchText))
        {
            CancelDebounce();
            ApplyFilter();
            StateHasChanged();
        }
        else
        {
            DebounceFilter();
        }   
    }

    /// <summary>
    /// Schedules a debounced filter operation to avoid excessive processing during typing.
    /// </summary>
    private void DebounceFilter()
    {
        CancelDebounce();

        _searchDebounceId = TimerService.ScheduleOneShot(
            TimeSpan.FromMilliseconds(SearchDebounceMilliseconds),
            async () =>
            {
                ApplyFilter();
                await InvokeAsync(StateHasChanged);
            });
    }

    /// <summary>
    /// Cancels any pending debounce timer.
    /// </summary>
    private void CancelDebounce()
    {
        if (_searchDebounceId is Guid id)
        {
            TimerService.Unsubscribe(id);
            _searchDebounceId = null;
        }
    }

    #endregion

    #region UI Helpers

    /// <summary>
    /// Gets the display text for an item using <see cref="TextSelector"/> or <c>ToString()</c>.
    /// </summary>
    /// <param name="item">The item to get text for, or <c>null</c>.</param>
    /// <returns>The display text, or empty string if item is null.</returns>
    private string GetNodeText(TItem? item) =>
        item is not null
            ? TextSelector?.Invoke(item) ?? item.ToString() ?? string.Empty
            : string.Empty;

    /// <summary>
    /// Determines whether a tree node has any children.
    /// </summary>
    /// <param name="node">The node to check.</param>
    /// <returns><c>true</c> if the node has children; otherwise <c>false</c>.</returns>
    private static bool HasChildren(TreeNode<TItem, TKey> node) =>
        !node.Children.IsNullOrEmpty();

    /// <summary>
    /// Determines whether a node should be visible based on the current filter.
    /// </summary>
    /// <param name="key">The key of the node to check.</param>
    /// <returns><c>true</c> if the node is visible; otherwise <c>false</c>.</returns>
    private bool IsNodeVisible(TKey key) =>
        _treeManager!.Filter.IsVisible(key);

    /// <summary>
    /// Determines whether an item is an orphan (selected but not in the current tree).
    /// </summary>
    /// <param name="item">The item to check.</param>
    /// <returns><c>true</c> if the item is an orphan; otherwise <c>false</c>.</returns>
    private bool IsOrphan(TItem item) =>
        _treeManager!.Selection.OrphanItems.Any(x => ItemComparer.Equals(x, item));

    /// <summary>
    /// Gets the items to display as selection chips.
    /// Returns collapsed selection (parents only when all children selected) plus orphans.
    /// </summary>
    /// <returns>Enumerable of items for chip display.</returns>
    private IEnumerable<TItem> GetChipItems()
    {
        if (SelectionMode != SelectionMode.MultiSelection)
            return [];

        return _treeManager!.Selection.GetCollapsedSelection()
            .Concat(_treeManager.Selection.OrphanItems);
    }

    /// <summary>
    /// Expands all tree nodes recursively.
    /// </summary>
    public async Task ExpandAllAsync()
    {
        if (_treeView is not null)
            await _treeView.ExpandAllAsync();
    }

    /// <summary>
    /// Collapses all tree nodes recursively.
    /// </summary>
    public async Task CollapseAllAsync()
    {
        if (_treeView is not null)
            await _treeView.CollapseAllAsync();
    }

    #endregion

    #region Popover Management

    /// <summary>
    /// Handles focus events on the input field. Opens the menu and selects all text.
    /// </summary>
    /// <param name="args">Focus event arguments.</param>
    private async Task OnFocusAsync(FocusEventArgs args)
    {
        if (Disabled)
            return;

        OpenMenu();

        if (!string.IsNullOrEmpty(_searchText))
            await SelectRangeAsync(0, _searchText.Length);
    }

    /// <summary>
    /// Handles click events on the MudField. Opens the menu and focuses the input.
    /// </summary>
    /// <param name="args">Mouse event arguments.</param>
    private void OnFieldClick(MouseEventArgs args)
    {
        if (Disabled)
            return;

        // Always focus the input when field is clicked
        if (_inputElementReference is not null)
            _ = _inputElementReference.FocusAsync();
    }

    /// <summary>
    /// Handles keyboard events. Closes the menu on Escape key.
    /// </summary>
    /// <param name="args">Keyboard event arguments.</param>
    private async Task OnKeyDownAsync(KeyboardEventArgs args)
    {
        if (args.Key is "Escape")
            CloseMenu();
    }

    /// <summary>
    /// Programmatically selects a range of text in the input field.
    /// </summary>
    /// <param name="start">The start position of the selection.</param>
    /// <param name="end">The end position of the selection.</param>
    private async Task SelectRangeAsync(int start, int end)
    {
        if (_inputElementReference is not null && !string.IsNullOrEmpty(_searchText))
            await _inputElementReference.SelectRangeAsync(start, end);
    }

    /// <summary>
    /// Opens the dropdown popover if not already open and not disabled.
    /// Includes a minimal delay to allow the browser to paint before heavy operations.
    /// </summary>
    private void OpenMenu()
    {
        if (Disabled || _open)
            return;

        _open = true;
        StateHasChanged();
    }

    /// <summary>
    /// Closes the dropdown popover and restores display text based on selection mode.
    /// </summary>
    private void CloseMenu()
    {
        if (!_open)
            return;

        _open = false;

        _searchText = SelectionMode == SelectionMode.SingleSelection
            ? GetNodeText(SelectedValue)
            : string.Empty;

        ApplyFilter();
    }

    #endregion
}
