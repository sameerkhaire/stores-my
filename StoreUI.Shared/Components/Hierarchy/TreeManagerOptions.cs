using StoreUI.Pages.Components.Hierarchy.Filter;
using StoreUI.Pages.Components.Hierarchy.Selection;

namespace StoreUI.Pages.Components.Hierarchy;

/// <summary>
/// Configuration options for <see cref="TreeManager{TItem, TKey}"/>.
/// </summary>
public class TreeManagerOptions<TItem, TKey> where TKey : notnull
{
    /// <summary>
    /// Function to extract the unique key from an item.
    /// </summary>
    public required Func<TItem, TKey> KeySelector { get; init; }

    /// <summary>
    /// Selector for parent key (flat list mode). Mutually exclusive with <see cref="ChildrenSelector"/>.
    /// </summary>
    public Func<TItem, TKey?>? ParentKeySelector { get; init; }

    /// <summary>
    /// Selector for children (nested mode). Takes precedence over <see cref="ParentKeySelector"/>.
    /// </summary>
    public Func<TItem, IEnumerable<TItem>>? ChildrenSelector { get; init; }

    /// <summary>
    /// Comparer for keys. Defaults to <see cref="EqualityComparer{TKey}.Default"/>.
    /// </summary>
    public IEqualityComparer<TKey> KeyComparer { get; init; } = EqualityComparer<TKey>.Default;

    /// <summary>
    /// Comparer for items. Defaults to <see cref="EqualityComparer{TItem}.Default"/>.
    /// </summary>
    public IEqualityComparer<TItem> ItemComparer { get; init; } = EqualityComparer<TItem>.Default;

    #region Engine Injection / Factories

    /// <summary>
    /// Pre-created selection engine instance. Takes precedence over <see cref="SelectionEngineFactory"/>.
    /// </summary>
    public ITreeSelectionEngine<TItem, TKey>? SelectionEngine { get; init; }

    /// <summary>
    /// Factory function to create the selection engine. Used when <see cref="SelectionEngine"/> is null.
    /// Receives <see cref="TreeManagerOptions{TItem, TKey}"/> to access shared configuration.
    /// </summary>
    public Func<TreeManagerOptions<TItem, TKey>, ITreeSelectionEngine<TItem, TKey>>? SelectionEngineFactory { get; init; }

    /// <summary>
    /// Pre-created filter engine instance. Takes precedence over <see cref="FilterEngineFactory"/>.
    /// </summary>
    public ITreeFilterEngine<TItem, TKey>? FilterEngine { get; init; }

    /// <summary>
    /// Factory function to create the filter engine. Used when <see cref="FilterEngine"/> is null.
    /// Receives <see cref="TreeManagerOptions{TItem, TKey}"/> to access shared configuration.
    /// </summary>
    public Func<TreeManagerOptions<TItem, TKey>, ITreeFilterEngine<TItem, TKey>>? FilterEngineFactory { get; init; }

    #endregion
}