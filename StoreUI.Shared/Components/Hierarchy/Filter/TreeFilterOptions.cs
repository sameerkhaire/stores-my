namespace StoreUI.Pages.Components.Hierarchy.Filter;

/// <summary>
/// Configuration options for tree filtering behavior.
/// </summary>
/// <typeparam name="TItem">Type of the payload stored in tree nodes.</typeparam>
/// <typeparam name="TKey">Type of the node key (must be non-nullable).</typeparam>
public class TreeFilterOptions<TItem, TKey> where TKey : notnull
{
    /// <summary>
    /// Function to extract the unique key from an item.
    /// </summary>
    public required Func<TItem, TKey> KeySelector { get; init; }

    /// <summary>
    /// Comparer for keys. Defaults to <see cref="EqualityComparer{TKey}.Default"/>.
    /// </summary>
    public IEqualityComparer<TKey> KeyComparer { get; init; } = EqualityComparer<TKey>.Default;

    /// <summary>
    /// Function to extract display text from an item for default text-based filtering.
    /// If not provided, <c>ToString()</c> is used.
    /// </summary>
    public Func<TItem, string>? TextSelector { get; init; }

    /// <summary>
    /// Custom match function for text-based filtering. Signature: (item, searchTerm) -> bool.
    /// If not provided, a case-insensitive contains match on <see cref="TextSelector"/> is used.
    /// </summary>
    public Func<TItem, string, bool>? MatchFunc { get; init; }
}