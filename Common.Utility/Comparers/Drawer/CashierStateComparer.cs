using Common.Utility.Models.Drawer.EditDrawer;
using System.Diagnostics.CodeAnalysis;

namespace Common.Utility.Comparers.Drawer;

/// <summary>
/// Equality comparer for <see cref="CashierState"/> used to detect meaningful changes
/// in cashier-related drawer edit state (e.g. for dirty checking).
/// </summary>
public class CashierStateComparer : IEqualityComparer<CashierState>
{
    // <summary>
    /// Determines equality by comparing all scalar properties of <see cref="CashierState"/>.
    /// String comparison is ordinal and trimmed; null and empty are treated the same.
    /// </summary>
    public bool Equals(CashierState? x, CashierState? y)
    {
        if (ReferenceEquals(x, y))
            return true;
        if (x is null || y is null)
            return false;

        return x.TillAmount == y.TillAmount &&
               Nullable.Equals(x.RecordedCheck, y.RecordedCheck) &&
               Nullable.Equals(x.RecordedCash, y.RecordedCash) &&
               x.RetainCashier == y.RetainCashier &&
               Normalize(x.ReasonForChange) == Normalize(y.ReasonForChange);
    }

    /// <summary>
    /// Generates a hash code combining all compared properties.
    /// </summary>
    public int GetHashCode([DisallowNull] CashierState obj)
    {
        unchecked
        {
            var hash = 17;
            hash = hash * 23 + obj.TillAmount.GetHashCode();
            hash = hash * 23 + (obj.RecordedCheck?.GetHashCode() ?? 0);
            hash = hash * 23 + (obj.RecordedCash?.GetHashCode() ?? 0);
            hash = hash * 23 + obj.RetainCashier.GetHashCode();
            hash = hash * 23 + Normalize(obj.ReasonForChange).GetHashCode();
            return hash;
        }
    }

    private static string Normalize(string? value) =>
        string.IsNullOrWhiteSpace(value) ? string.Empty : value.Trim();
}
