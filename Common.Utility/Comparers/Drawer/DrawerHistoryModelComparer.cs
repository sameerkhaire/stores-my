using StoreInterface.Models.Drawer;

namespace Common.Utility.Comparers.Drawer;

public class DrawerHistoryModelComparer : IEqualityComparer<DrawerHistoryModel>
{
    public bool Equals(DrawerHistoryModel? x, DrawerHistoryModel? y)
    {
        if (ReferenceEquals(x, y)) return true;
        if (x is null || y is null) return false;

        // Scalars
        if (!string.Equals(x.UserId, y.UserId, StringComparison.Ordinal)) return false;
        if (!string.Equals(x.UserName, y.UserName, StringComparison.Ordinal)) return false;
        if (x.Open != y.Open) return false;
        if (!Nullable.Equals(x.OpenAmount, y.OpenAmount)) return false;
        if (!Nullable.Equals(x.CloseAmount, y.CloseAmount)) return false;
        if (!Nullable.Equals(x.OverShort, y.OverShort)) return false;
        if (!x.StatusDate.Equals(y.StatusDate)) return false;
        if (!string.Equals(x.DepositNumber, y.DepositNumber, StringComparison.Ordinal)) return false;
        if (!string.Equals(x.Note, y.Note, StringComparison.Ordinal)) return false;

        // TotalAmounts (order-independent)
        if (!TotalsEqual(x.TotalAmounts, y.TotalAmounts)) return false;

        // Cash (order-independent)
        if (!CashEqual(x.Cash, y.Cash)) return false;

        return true;
    }

    public int GetHashCode(DrawerHistoryModel obj)
    {
        var hash = new HashCode();

        // Scalars
        hash.Add(obj.UserId, StringComparer.Ordinal);
        hash.Add(obj.UserName, StringComparer.Ordinal);
        hash.Add(obj.Open);
        hash.Add(obj.OpenAmount);
        hash.Add(obj.CloseAmount);
        hash.Add(obj.OverShort);
        hash.Add(obj.StatusDate);
        hash.Add(obj.DepositNumber, StringComparer.Ordinal);
        hash.Add(obj.Note, StringComparer.Ordinal);

        // TotalAmounts (order-independent)
        if (obj.TotalAmounts is not null)
        {
            foreach (var t in obj.TotalAmounts.OrderBy(t => t.PaymentMethod))
            {
                hash.Add(t.PaymentMethod);
                hash.Add(t.Count);
                hash.Add(t.Amount);
            }
        }

        // Cash (order-independent)
        if (obj.Cash is not null)
        {
            foreach (var kv in obj.Cash.OrderBy(k => k.Key, StringComparer.Ordinal))
            {
                hash.Add(kv.Key, StringComparer.Ordinal);
                hash.Add(kv.Value);
            }
        }

        return hash.ToHashCode();
    }

    private static bool TotalsEqual(List<TotalAmountModel>? a, List<TotalAmountModel>? b)
    {
        if (ReferenceEquals(a, b)) return true;
        if (a is null || b is null) return false;
        if (a.Count != b.Count) return false;

        var aa = a.OrderBy(t => t.PaymentMethod).ToArray();
        var bb = b.OrderBy(t => t.PaymentMethod).ToArray();

        for (var i = 0; i < aa.Length; i++)
        {
            if (aa[i].PaymentMethod != bb[i].PaymentMethod) return false;
            if (aa[i].Count != bb[i].Count) return false;
            if (aa[i].Amount != bb[i].Amount) return false;
        }

        return true;
    }

    private static bool CashEqual(Dictionary<string, int>? a, Dictionary<string, int>? b)
    {
        if (ReferenceEquals(a, b)) return true;
        if (a is null || b is null) return false;
        if (a.Count != b.Count) return false;

        foreach (var kv in a)
        {
            if (!b.TryGetValue(kv.Key, out var v) || v != kv.Value)
                return false;
        }

        return true;
    }
}