using StoreInterface.Models.Location;

namespace Common.Utility.Comparers.Events;

public class LocationModelComparer : IEqualityComparer<LocationModel>
{
    public bool Equals(LocationModel? x, LocationModel? y)
    {
        if (ReferenceEquals(x, y)) return true;
        if (x is null || y is null) return false;

        return x.LocationId == y.LocationId
               && string.Equals(x.Name, y.Name, StringComparison.Ordinal)
               && string.Equals(x.Description, y.Description, StringComparison.Ordinal)
               && string.Equals(x.Tags, y.Tags, StringComparison.Ordinal)
               && x.Active == y.Active;
    }

    public int GetHashCode(LocationModel obj)
    {
        if (obj is null) return 0;

        unchecked
        {
            var hash = 17;
            hash = hash * 23 + (obj.LocationId?.GetHashCode() ?? 0);
            hash = hash * 23 + (obj.Name?.GetHashCode() ?? 0);
            hash = hash * 23 + (obj.Description?.GetHashCode() ?? 0);
            hash = hash * 23 + (obj.Tags?.GetHashCode() ?? 0);
            hash = hash * 23 + obj.Active.GetHashCode();
            return hash;
        }
    }
}