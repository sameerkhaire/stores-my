using StoreInterface.Models.Event;

namespace Common.Utility.Comparers.Events;

public class EventModelComparer : IEqualityComparer<EventModel>
{
    private static readonly LocationModelComparer LocationComparer = new();

    public bool Equals(EventModel? x, EventModel? y)
    {
        if (ReferenceEquals(x, y)) return true;
        if (x is null || y is null) return false;

        var locationsEqual = (x.Locations == null && y.Locations == null) ||
                             (x.Locations != null && y.Locations != null &&
                              x.Locations.SequenceEqual(y.Locations, LocationComparer));

        return x.EventId == y.EventId &&
               x.Name == y.Name &&
               x.Active == y.Active &&
               x.Description == y.Description &&
               x.Tags == y.Tags &&
               Nullable.Equals(x.StartDate, y.StartDate) &&
               Nullable.Equals(x.EndDate, y.EndDate) &&
               Nullable.Equals(x.StartTime, y.StartTime) &&
               Nullable.Equals(x.EndTime, y.EndTime) &&
               locationsEqual;
    }

    public int GetHashCode(EventModel obj)
    {
        if (obj is null) return 0;

        unchecked
        {
            var hash = 17;
            hash = hash * 23 + (obj.EventId?.GetHashCode() ?? 0);
            hash = hash * 23 + (obj.Name?.GetHashCode() ?? 0);
            hash = hash * 23 + obj.Active.GetHashCode();
            hash = hash * 23 + (obj.Description?.GetHashCode() ?? 0);
            hash = hash * 23 + (obj.Tags?.GetHashCode() ?? 0);
            hash = hash * 23 + (obj.StartDate?.GetHashCode() ?? 0);
            hash = hash * 23 + (obj.EndDate?.GetHashCode() ?? 0);
            hash = hash * 23 + (obj.StartTime?.GetHashCode() ?? 0);
            hash = hash * 23 + (obj.EndTime?.GetHashCode() ?? 0);

            return obj.Locations == null
                ? hash
                : obj.Locations.Aggregate(hash, (current, loc) => current * 23 + (loc.LocationId?.GetHashCode() ?? 0));
        }
    }
}