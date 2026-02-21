using StoreInterface.Models.Event;
using StoreInterface.Models.Location;

namespace StoreUI.Pages.MockServices;

public static class EventMockDataProvider
{
    public static EventModel CreateTestEventModel()
    {
        return new EventModel
        {
            EventId = "test-event-1",
            Active = true,
            Name = "Test Event",
            Description = "This is a test event for unit testing.",
            Tags = "Tag1,Tag2,Tag3,Tag4",
            Locations =
            [
                new LocationModel
                {
                    LocationId = "loc-1",
                    Name = "Test Location 1",
                    Description = "First test location",
                    Tags = "LocTag1,LocTag2,LocTag3,LocTag4",
                    Active = true
                },

                new LocationModel
                {
                    LocationId = "loc-2",
                    Name = "Test Location 2",
                    Description = "Second test location",
                    Tags = "LocTag3",
                    Active = true
                }
            ],
            StartDate = new DateTime(2024, 6, 1, 9, 0, 0),
            EndDate = new DateTime(2024, 6, 1, 17, 0, 0),
            StartTime = new TimeOnly(9, 0),
            EndTime = new TimeOnly(17, 0)
        };
    }
    
}