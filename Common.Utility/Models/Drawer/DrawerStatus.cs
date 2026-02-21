using StoreInterface.Models.Drawer;

namespace Common.Utility.Models.Drawer;

/// <summary>
/// Represents the current status of a drawer.
/// </summary>
public enum DrawerStatus
{
    /// <summary>
    /// No drawer information (default/unknown).
    /// </summary>
    None,

    /// <summary>
    /// Drawer is currently open.
    /// </summary>
    Open,

    /// <summary>
    /// Drawer has been closed.
    /// </summary>
    Closed
}

/// <summary>
/// Extension methods for working with <see cref="DrawerStatus"/> and <see cref="DrawerModel"/> instances.
/// </summary>
public static class DrawerStatusExtensions
{
    /// <summary>
    /// Converts a <see cref="DrawerModel"/> into a <see cref="DrawerStatus"/>.
    /// </summary>
    /// <param name="drawerModel">The drawer model to evaluate.</param>
    /// <returns>
    /// <see cref="DrawerStatus.Open"/> if the drawer is open;
    /// <see cref="DrawerStatus.Closed"/> if the drawer is closed;
    /// <see cref="DrawerStatus.None"/> when the model indicates no drawer info or cannot be determined.
    /// </returns>
    public static DrawerStatus ToDrawerStatus(this DrawerModel drawerModel)
    {
        return drawerModel switch
        {
            { Open: false, CloseDate: null, CloseAmount: null } => DrawerStatus.None,
            { Open: true, CloseDate: null, CloseAmount: null } => DrawerStatus.Open,
            { Open: false, CloseDate: not null, CloseAmount: not null } => DrawerStatus.Closed,
        };
    }

    /// <summary>
    /// Determines whether the specified <paramref name="drawerModel"/> can be re-opened.
    /// </summary>
    /// <param name="drawerModel">The drawer model to check.</param>
    /// <returns><c>true</c> if the drawer can be re-opened; otherwise, <c>false</c>.</returns>
    public static bool CanReOpen(this DrawerModel drawerModel)
    {
        return drawerModel.ToDrawerStatus() == DrawerStatus.Closed;
    }

    /// <summary>
    /// Determines whether the specified <paramref name="drawerModel"/> can be closed.
    /// </summary>
    /// <param name="drawerModel">The drawer model to check.</param>
    /// <returns><c>true</c> if the drawer can be closed; otherwise, <c>false</c>.</returns>
    public static bool CanClose(this DrawerModel drawerModel)
    {
        return drawerModel.ToDrawerStatus() == DrawerStatus.Open;
    }

    /// <summary>
    /// Converts a list of <see cref="DrawerStatus"/> values into a filter string used by the API.
    /// </summary>
    /// <param name="statuses">The list of statuses to convert into a filter.</param>
    /// <returns>
    /// "open" if only <see cref="DrawerStatus.Open"/> is requested; "closed" if only <see cref="DrawerStatus.Closed"/> is requested;
    /// otherwise an empty string.
    /// </returns>
    public static string ToFilterApi(this List<DrawerStatus> statuses)
    {
        if (statuses.Count == 0)
            return string.Empty;

        var hasOpen = statuses.Contains(DrawerStatus.Open);
        var hasClosed = statuses.Contains(DrawerStatus.Closed);

        if (hasOpen && !hasClosed)
            return "open";

        if (hasClosed && !hasOpen)
            return "closed";

        return string.Empty;
    }
}