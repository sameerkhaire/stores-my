using StoreInterface.Models.Trans;

namespace Common.Utility.Comparers.Transactions;

public class TransactionItemOptionModelComparer : IEqualityComparer<TransactionItemOptionModel>
{
    public bool Equals(TransactionItemOptionModel? x, TransactionItemOptionModel? y)
    {
        if (ReferenceEquals(x, y)) return true;
        if (x is null || y is null) return false;

        return x.ModifierGroupId == y.ModifierGroupId &&
               x.ModifierGroupName == y.ModifierGroupName &&
               x.ModifierId == y.ModifierId &&
               x.ModifierName == y.ModifierName &&
               x.OptionId == y.OptionId &&
               x.OptionName == y.OptionName &&
               x.Price == y.Price &&
               x.TextValue == y.TextValue;
    }

    public int GetHashCode(TransactionItemOptionModel obj)
    {
        if (obj is null) return 0;

        unchecked
        {
            var hash = 17;
            hash = hash * 23 + (obj.ModifierGroupId?.GetHashCode() ?? 0);
            hash = hash * 23 + (obj.ModifierGroupName?.GetHashCode() ?? 0);
            hash = hash * 23 + (obj.ModifierId?.GetHashCode() ?? 0);
            hash = hash * 23 + (obj.ModifierName?.GetHashCode() ?? 0);
            hash = hash * 23 + (obj.OptionId?.GetHashCode() ?? 0);
            hash = hash * 23 + (obj.OptionName?.GetHashCode() ?? 0);
            hash = hash * 23 + obj.Price.GetHashCode();
            hash = hash * 23 + (obj.TextValue?.GetHashCode() ?? 0);
            return hash;
        }
    }
}