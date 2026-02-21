using Common.Utility.Models.Drawer;
using StoreInterface.Models.Drawer;

namespace Common.Utility.Comparers.Drawer;

public class CloseDrawerRecordedDataComparer : IEqualityComparer<CloseDrawerRecordedData>
{
    private readonly CheckDrawerModelComparer _checkComparer = new();

    public bool Equals(CloseDrawerRecordedData? x, CloseDrawerRecordedData? y)
    {
        if (ReferenceEquals(x, y)) return true;
        if (x is null || y is null) return false;

        // Compare TotalAmounts (order-independent)
        if (x.TotalAmounts.Count != y.TotalAmounts.Count) return false;

        var xTotalAmounts = x.TotalAmounts.OrderBy(t => t.PaymentMethod);
        var yTotalAmounts = y.TotalAmounts.OrderBy(t => t.PaymentMethod);

        if (!xTotalAmounts.SequenceEqual(yTotalAmounts, new TotalAmountModelComparer()))
        {
            return false;
        }

        // Compare Checks (order-dependent)
        if (x.Checks.Count != y.Checks.Count) return false;
        if (!x.Checks.SequenceEqual(y.Checks, _checkComparer)) return false;

        // Compare Cash (order-independent)
        if (x.Cash.Count != y.Cash.Count) return false;
        foreach (var kvp in x.Cash)
        {
            if (!y.Cash.TryGetValue(kvp.Key, out var otherValue) || !kvp.Value.Equals(otherValue))
            {
                return false;
            }
        }

        return true;
    }

    public int GetHashCode(CloseDrawerRecordedData obj)
    {
        var hash = new HashCode();

        // Hash TotalAmounts (order-independent)
        foreach (var amount in obj.TotalAmounts.OrderBy(t => t.PaymentMethod))
        {
            hash.Add(amount.PaymentMethod);
            hash.Add(amount.Amount);
            hash.Add(amount.Count);
        }

        // Hash Checks (order-dependent)
        foreach (var check in obj.Checks)
        {
            hash.Add(_checkComparer.GetHashCode(check));
        }

        // Hash Cash (order-independent)
        foreach (var kvp in obj.Cash.OrderBy(c => c.Key))
        {
            hash.Add(kvp.Key);
            hash.Add(kvp.Value);
        }

        return hash.ToHashCode();
    }

    private class TotalAmountModelComparer : IEqualityComparer<TotalAmountModel>
    {
        public bool Equals(TotalAmountModel? x, TotalAmountModel? y)
        {
            if (ReferenceEquals(x, y)) return true;
            if (x is null || y is null) return false;

            return x.PaymentMethod == y.PaymentMethod &&
                   x.Count == y.Count &&
                   x.Amount == y.Amount;
        }

        public int GetHashCode(TotalAmountModel obj)
        {
            return HashCode.Combine(obj.PaymentMethod, obj.Count, obj.Amount);
        }
    }
}