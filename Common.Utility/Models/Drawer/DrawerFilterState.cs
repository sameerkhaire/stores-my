namespace Common.Utility.Models.Drawer;

/// <summary>
/// Represents the currently applied filter state for drawer queries.
/// </summary>
public sealed class DrawerFilterState
{
    /// <summary>
    /// Filter for the drawer start date. If set, only drawers on or after this date are included.
    /// </summary>
    public DateOnly? DrawerStartDate { get; set; }

    /// <summary>
    /// Filter for the drawer end date. If set, only drawers on or before this date are included.
    /// </summary>
    public DateOnly? DrawerEndDate { get; set; }

    /// <summary>
    /// List of drawer statuses to include. If empty, no status filtering is applied.
    /// </summary>
    /// <remarks>
    /// Statuses can be <c>Open</c>, <c>Closed</c>, or both.
    /// </remarks>
    public List<DrawerStatus> Statuses { get; set; } = [];

    /// <summary>
    /// When <c>true</c>, drawers that contain no transactions or amounts are excluded from results.
    /// </summary>
    public bool HideEmptyDrawers { get; set; }

    /// <summary>
    /// When <c>true</c>, only drawers that were automatically closed are included.
    /// </summary>
    public bool AutoClosedDrawersOnly { get; set; }

    /// <summary>
    /// Terminal identifier filter. If not empty or whitespace, only drawers for this terminal are included.
    /// </summary>
    public string TerminalId { get; set; } = string.Empty;

    /// <summary>
    /// Location identifier filter. If not empty or whitespace, only drawers for this location are included.
    /// </summary>
    public string LocationId { get; set; } = string.Empty;

    /// <summary>
    /// Event identifier filter. If not empty or whitespace, only drawers related to this event are included.
    /// </summary>
    public string EventId { get; set; } = string.Empty;

    /// <summary>
    /// User identifier filter. If not empty or whitespace, only drawers associated with this user are included.
    /// </summary>
    public string UserId { get; set; } = string.Empty;

    /// <summary>
    /// Indicates whether any filter is currently applied to the drawer state.
    /// </summary>
    public bool HasFilters => DrawerStartDate.HasValue ||
                              DrawerEndDate.HasValue ||
                              Statuses.Count > 0 ||
                              HideEmptyDrawers ||
                              AutoClosedDrawersOnly ||
                              !string.IsNullOrWhiteSpace(TerminalId) ||
                              !string.IsNullOrWhiteSpace(LocationId) ||
                              !string.IsNullOrWhiteSpace(EventId) ||
                              !string.IsNullOrWhiteSpace(UserId);

    /// <summary>
    /// Resets all filter properties to their default (unset) values.
    /// After calling this method the instance will behave as if no filters are applied.
    /// </summary>
    public void Reset()
    {
        DrawerStartDate = null;
        DrawerEndDate = null;
        Statuses.Clear();
        HideEmptyDrawers = false;
        AutoClosedDrawersOnly = false;
        TerminalId = string.Empty;
        LocationId = string.Empty;
        EventId = string.Empty;
        UserId = string.Empty;
    }
}