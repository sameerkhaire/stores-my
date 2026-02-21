using StoreInterface.Models.Drawer;

namespace Common.Utility.Comparers.Drawer;

public class DrawerModelComparer : IEqualityComparer<DrawerModel>
{
    private static readonly DrawerHistoryModelComparer HistoryComparer = new();

    public bool Equals(DrawerModel? x, DrawerModel? y)
    {
        if (ReferenceEquals(x, y)) return true;
        if (x is null || y is null) return false;

        // Top-level scalars
        if (!string.Equals(x.DrawerId, y.DrawerId, StringComparison.Ordinal)) return false;
        if (!x.DrawerDate.Equals(y.DrawerDate)) return false;
        if (!string.Equals(x.TerminalId, y.TerminalId, StringComparison.Ordinal)) return false;
        if (!string.Equals(x.UserId, y.UserId, StringComparison.Ordinal)) return false;
        if (!string.Equals(x.UserName, y.UserName, StringComparison.Ordinal)) return false;
        if (x.Open != y.Open) return false;
        if (x.OpenAmount != y.OpenAmount) return false;
        if (!Nullable.Equals(x.CloseAmount, y.CloseAmount)) return false;
        if (!Nullable.Equals(x.OverShort, y.OverShort)) return false;
        if (!x.OpenDate.Equals(y.OpenDate)) return false;
        if (!Nullable.Equals(x.CloseDate, y.CloseDate)) return false;
        if (!string.Equals(x.DepositNumber, y.DepositNumber, StringComparison.Ordinal)) return false;
        if (!string.Equals(x.LocationId, y.LocationId, StringComparison.Ordinal)) return false;
        if (!string.Equals(x.LocationName, y.LocationName, StringComparison.Ordinal)) return false;
        if (!string.Equals(x.EventId, y.EventId, StringComparison.Ordinal)) return false;
        if (!string.Equals(x.EventName, y.EventName, StringComparison.Ordinal)) return false;

        // History (order-dependent)
        if (x.History.Count != y.History.Count) return false;
        return !x.History.Where((t, i) => !HistoryComparer.Equals(t, y.History[i])).Any();
    }

    public int GetHashCode(DrawerModel obj)
    {
        var hash = new HashCode();

        // Top-level scalars
        hash.Add(obj.DrawerId, StringComparer.Ordinal);
        hash.Add(obj.DrawerDate);
        hash.Add(obj.TerminalId, StringComparer.Ordinal);
        hash.Add(obj.UserId, StringComparer.Ordinal);
        hash.Add(obj.UserName, StringComparer.Ordinal);
        hash.Add(obj.Open);
        hash.Add(obj.OpenAmount);
        hash.Add(obj.CloseAmount);
        hash.Add(obj.OverShort);
        hash.Add(obj.OpenDate);
        hash.Add(obj.CloseDate);
        hash.Add(obj.DepositNumber, StringComparer.Ordinal);
        hash.Add(obj.LocationId, StringComparer.Ordinal);
        hash.Add(obj.LocationName, StringComparer.Ordinal);
        hash.Add(obj.EventId, StringComparer.Ordinal);
        hash.Add(obj.EventName, StringComparer.Ordinal);

        // History (order-dependent)
        foreach (var h in obj.History)
            hash.Add(HistoryComparer.GetHashCode(h));

        return hash.ToHashCode();
    }
}