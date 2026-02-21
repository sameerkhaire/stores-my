using StoreUI.Pages.Components.Common.StoreHierarchySelector;
using StoreUI.Pages.Components.Hierarchy.Engine;
using StoreUI.Pages.Components.Hierarchy.Filter;
using StoreUI.Pages.Components.Hierarchy.Selection;

namespace StoreUI.Pages.Components.Hierarchy;

/// <summary>
/// Default implementation of <see cref="ITreeManager{TItem, TKey}"/>.
/// Coordinates tree building, selection, and filtering while keeping engines independent.
/// </summary>
internal sealed class TreeManager<TItem, TKey> : ITreeManager<TItem, TKey>
    where TKey : notnull
{
    private readonly TreeManagerOptions<TItem, TKey> _options;
    private readonly ITreeEngine<TItem, TKey> _treeEngine;

    private IReadOnlyCollection<TreeNode<TItem, TKey>> _roots = [];
    private Dictionary<TKey, TreeNode<TItem, TKey>> _nodeLookup = new();

    public TreeManager(TreeManagerOptions<TItem, TKey> options)
    {
        _options = options;

        _treeEngine = CreateTreeEngine();

        // Resolution order: Injected instance > Factory > Default
        Selection = ResolveEngine(
            options.SelectionEngine,
            options.SelectionEngineFactory,
            DefaultSelectionEngineFactory);

        Filter = ResolveEngine(
            options.FilterEngine,
            options.FilterEngineFactory,
            DefaultFilterEngineFactory);
    }

    #region ITreeManager - State

    public IReadOnlyCollection<TreeNode<TItem, TKey>> Roots => _roots;

    public IReadOnlyDictionary<TKey, TreeNode<TItem, TKey>> NodeLookup => _nodeLookup;

    public bool IsTreeBuilt => _roots.Count > 0;

    #endregion

    #region ITreeManager - Engines

    public ITreeSelectionEngine<TItem, TKey> Selection { get; }

    public ITreeFilterEngine<TItem, TKey> Filter { get; }

    #endregion

    #region ITreeManager - Operations

    public void BuildTree(IEnumerable<TItem> items)
    {
        var result = _treeEngine.BuildTree(items);

        _roots = result.Roots;
        _nodeLookup = new Dictionary<TKey, TreeNode<TItem, TKey>>(result.NodeLookup);

        Selection.SetTree(_roots, _nodeLookup);
        Filter.SetTree(_roots, _nodeLookup);
    }

    public void Clear()
    {
        _roots = [];
        _nodeLookup.Clear();

        Selection.DeselectAll();
        Filter.ClearFilter();
    }

    #endregion

    #region ITreeManager - Convenience

    public bool IsNodeVisible(TKey key) => Filter.IsVisible(key);

    public SelectionState GetSelectionState(TKey key) => Selection.GetSelectionState(key);

    public TreeNode<TItem, TKey>? FindNode(TKey key) =>
        _nodeLookup.TryGetValue(key, out var node) ? node : null;

    #endregion

    #region Engine Resolution

    /// <summary>
    /// Resolves an engine using priority: instance > factory > default.
    /// </summary>
    private TEngine ResolveEngine<TEngine>(
        TEngine? instance,
        Func<TreeManagerOptions<TItem, TKey>, TEngine>? factory,
        Func<TreeManagerOptions<TItem, TKey>, TEngine> defaultFactory)
        where TEngine : class
    {
        return instance
            ?? factory?.Invoke(_options)
            ?? defaultFactory(_options);
    }

    #endregion

    #region Default Factories

    private static ITreeSelectionEngine<TItem, TKey> DefaultSelectionEngineFactory(
        TreeManagerOptions<TItem, TKey> options)
    {
        var selectionOptions = new TreeSelectionOptions<TItem, TKey>
        {
            KeySelector = options.KeySelector,
            KeyComparer = options.KeyComparer,
            ItemComparer = options.ItemComparer
        };

        return new MultiTreeSelectionEngine<TItem, TKey>(selectionOptions);
    }

    private static ITreeFilterEngine<TItem, TKey> DefaultFilterEngineFactory(
        TreeManagerOptions<TItem, TKey> options)
    {
        var filterOptions = new TreeFilterOptions<TItem, TKey>
        {
            KeySelector = options.KeySelector,
            KeyComparer = options.KeyComparer
        };

        return new TreeFilterEngine<TItem, TKey>(filterOptions);
    }

    #endregion

    #region Tree Engine

    private ITreeEngine<TItem, TKey> CreateTreeEngine()
    {
        var engineOptions = new TreeEngineOptions<TItem, TKey>
        {
            KeySelector = _options.KeySelector,
            KeyComparer = _options.KeyComparer,
            ItemComparer = _options.ItemComparer
        };

        if (_options.ChildrenSelector is not null)
            return new ChildrenTreeEngine<TItem, TKey>(engineOptions, _options.ChildrenSelector);

        if (_options.ParentKeySelector is not null)
            return new ParentIdTreeEngine<TItem, TKey>(engineOptions, _options.ParentKeySelector);

        throw new InvalidOperationException(
            "Either ChildrenSelector or ParentKeySelector must be provided.");
    }

    #endregion
}