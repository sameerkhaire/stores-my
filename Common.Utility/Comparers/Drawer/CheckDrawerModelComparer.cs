using StoreInterface.Models.Drawer;

namespace Common.Utility.Comparers.Drawer;

public class CheckDrawerModelComparer : IEqualityComparer<CheckDrawerModel>
{
    public bool Equals(CheckDrawerModel? x, CheckDrawerModel? y)
    {
        if (ReferenceEquals(x, y))
            return true;
        if (x is null || y is null)
            return false;
            
        return x.TransactionId == y.TransactionId &&
               x.CheckNumber == y.CheckNumber &&
               x.Amount == y.Amount;
    }

    public int GetHashCode(CheckDrawerModel obj)
    {
        unchecked
        {
            var hash = 17;
            hash = hash * 23 + (obj.TransactionId?.GetHashCode() ?? 0);
            hash = hash * 23 + (obj.CheckNumber?.GetHashCode() ?? 0);
            hash = hash * 23 + obj.Amount.GetHashCode();
            return hash;
        }
    }
}