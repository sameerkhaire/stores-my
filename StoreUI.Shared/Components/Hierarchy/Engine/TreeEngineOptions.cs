namespace StoreUI.Pages.Components.Hierarchy.Engine;

internal sealed class TreeEngineOptions<TItem, TKey> where TKey : notnull
{

    public required Func<TItem, TKey> KeySelector { get; init; }

    public IEqualityComparer<TKey> KeyComparer { get; init; } = EqualityComparer<TKey>.Default;

    public IEqualityComparer<TItem> ItemComparer { get; init; } = EqualityComparer<TItem>.Default;

}
