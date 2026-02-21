namespace StoreUI.Pages.Services.Drawer;

/// <summary>
/// Represents the reason for a drawer state change.
/// </summary>
public enum DrawerStateChangeReason
{
    /// <summary>
    /// State changed due to server synchronization.
    /// </summary>
    ServerSync = 0,

    /// <summary>
    /// State changed because the session ended.
    /// </summary>
    SessionEnd = 1,

    /// <summary>
    /// State changed manually by the user.
    /// </summary>
    Manual = 2
}