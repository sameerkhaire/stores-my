using StoreInterface.Models.Drawer;

namespace Common.Utility.Comparers.Drawer;

public class DrawerPreCloseResponseComparer : IEqualityComparer<DrawerPreCloseResponse>
{
    private readonly CheckDrawerModelComparer _checkComparer = new();

    public bool Equals(DrawerPreCloseResponse? x, DrawerPreCloseResponse? y)
    {
        if (ReferenceEquals(x, y))
            return true;

        if (x is null || y is null)
            return false;

        if (x.DrawerId != y.DrawerId)
            return false;

        if (x.OpenAmount != y.OpenAmount)
            return false;

        // Compare TotalAmounts dictionaries
        // Compare TotalAmounts lists (order-independent)
        if (x.TotalAmounts == null ^ y.TotalAmounts == null)
            return false;

        if (x.TotalAmounts != null && y.TotalAmounts != null)
        {
            if (x.TotalAmounts.Count != y.TotalAmounts.Count)
                return false;

            var xSorted = x.TotalAmounts.OrderBy(t => t.PaymentMethod).ToList();
            var ySorted = y.TotalAmounts.OrderBy(t => t.PaymentMethod).ToList();

            for (var i = 0; i < xSorted.Count; i++)
            {
                var totalX = xSorted[i];
                var totalY = ySorted[i];
                if (totalX.PaymentMethod != totalY.PaymentMethod ||
                    totalX.Count != totalY.Count ||
                    totalX.Amount != totalY.Amount)
                {
                    return false;
                }
            }
        }

        // Compare Checks lists
        if (x.Checks == null ^ y.Checks == null)
            return false;

        if (x.Checks != null && y.Checks != null)
        {
            if (x.Checks.Count != y.Checks.Count)
                return false;

            return !x.Checks.Where((t, i) => !_checkComparer.Equals(t, y.Checks[i])).Any();
        }

        return true;
    }

    public int GetHashCode(DrawerPreCloseResponse obj)
    {
        if (obj == null)
            return 0;


        var hash = new HashCode();
        hash.Add(obj.DrawerId);
        hash.Add(obj.OpenAmount);

        if (obj.TotalAmounts != null)
        {
            // Order by PaymentMethod to ensure hash is consistent regardless of list order
            foreach (var total in obj.TotalAmounts.OrderBy(t => t.PaymentMethod))
            {
                hash.Add(total.PaymentMethod);
                hash.Add(total.Count);
                hash.Add(total.Amount);
            }
        }

        if (obj.Checks != null)
        {
            foreach (var check in obj.Checks)
            {
                // Use the comparer's GetHashCode for consistency with Equals
                hash.Add(check, _checkComparer);
            }
        }

        return hash.ToHashCode();
    }
}