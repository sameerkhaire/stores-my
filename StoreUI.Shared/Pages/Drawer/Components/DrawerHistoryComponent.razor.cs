using Microsoft.AspNetCore.Components;
using MudBlazor.Utilities;
using StoreApi;
using StoreInterface.Models.Drawer;
using StoresUI.Shared.Utils;

namespace StoreUI.Pages.Pages.Drawer.Components;

/// <summary>
/// Displays a vertical timeline (history) of state changes for a drawer, including open,
/// close, reopen events and amount adjustments. Provides contextual formatting (Today/Yesterday)
/// and visual emphasis on the latest event.
/// </summary>
public partial class DrawerHistoryComponent : ComponentBase
{
    #region Parameters

    /// <summary>
    /// The drawer whose historical events are displayed.
    /// </summary>
    [Parameter, EditorRequired] public DrawerModel Drawer { get; set; }

    #endregion

    /// <summary>
    /// Builds the CSS class list for the outer step item element.
    /// Adds connector styling unless this is the oldest (last) history entry.
    /// </summary>
    private string StepItemClass(DrawerHistoryModel history) =>
        new CssBuilder("step-item")
            .AddClass("with-connector", !IsOldestHistory(history))
            .AddClass("last", IsOldestHistory(history))
            .ToString();

    /// <summary>
    /// Builds the CSS class list for the inner dot representing the event state.
    /// Highlights the most recent event.
    /// </summary>
    private string InnerDotClass(DrawerHistoryModel history) =>
        new CssBuilder("inner-dot")
            .AddClass("active", IsLastestHistory(history))
            .ToString();

    /// <summary>
    /// Builds the CSS class list for an icon container associated with the history step.
    /// </summary>
    private string StepIconClass(DrawerHistoryModel history) =>
        new CssBuilder("step-icon")
            .AddClass("active", IsLastestHistory(history))
            .ToString();

    /// <summary>
    /// Determines whether the provided history entry is the newest (latest) event.
    /// </summary>
    private bool IsLastestHistory(DrawerHistoryModel history) =>
        Drawer.History.IndexOf(history) == 0;

    /// <summary>
    /// Determines whether the provided history entry is the oldest (last) event.
    /// </summary>
    private bool IsOldestHistory(DrawerHistoryModel history) =>
        Drawer.History.IndexOf(history) == Drawer.History.Count - 1;

    /// <summary>
    /// Formats a UTC timestamp into tenant-local time and returns a human-friendly label
    /// (Today / Yesterday / M/d/yy) with a time component.
    /// </summary>
    private static string FormatDateTime(DateTime dateTime)
    {
        var historyDate = TerminalData.DataApi.StoreUser.TimeUtcToUser(dateTime);

        var tenantNow = TenantNow();
        var today = tenantNow.Date;

        // If the date is today, show "Today at [time]"
        if (historyDate.Date == today)
            return $"Today at {historyDate:h:mm tt}";

        // If the date is yesterday, show "Yesterday at [time]"
        if (historyDate.Date == today.AddDays(-1))
            return $"Yesterday at {historyDate:h:mm tt}";

        // Otherwise, show the date in M/d/yy format
        return $"{historyDate:M/d/yy} at {historyDate:h:mm tt}";
    }

    /// <summary>
    /// Returns the current tenant-local time.
    /// </summary>
    private static DateTime TenantNow()
    {
        var utc = DateTime.UtcNow;
        return TerminalData.DataApi.StoreUser.TimeUtcToUser(utc);
    }

    /// <summary>
    /// Produces a descriptive timeline message describing the change represented by the given
    /// history entry (initial open, close, reopen, or amount adjustments).
    /// </summary>
    private string FormatTimelineMessage(DrawerHistoryModel history)
    {
        var index = Drawer.History.IndexOf(history);
        var previous = index + 1 < Drawer.History.Count ? Drawer.History[index + 1] : null;

        // open (first record with no previous) or single close record
        if (previous == null && IsOldestHistory(history))
        {
            return history.Open
                ? $"Opened Drawer with {history.OpenAmount.FormatCurrency()} Till Amount"
                : $"Closed Drawer with {history.CloseAmount.FormatCurrency()} Closing Amount";
        }

        if (previous == null)
            return string.Empty;

        // closed
        if (previous.Open && !history.Open)
            return $"Closed Drawer with {history.CloseAmount.FormatCurrency()} Closing Amount";

        // Re-opened
        if (!previous.Open && history is { Open: true, Note: "Re-opened" })
            return $"Reopened Drawer with {previous.CloseAmount.FormatCurrency()} Closing Amount";

        var changes = new List<string>();

        // Till Amount
        if (previous.OpenAmount != history.OpenAmount)
            changes.Add($"Till Amount {previous.OpenAmount.FormatCurrency()} → {history.OpenAmount.FormatCurrency()}");

        // Recorded Check
        if (previous.CloseCheck != history.CloseCheck)
            changes.Add($"Recorded Check  {previous.CloseCheck.FormatCurrency()} → {history.CloseCheck.FormatCurrency()}");

        // Recorded Cash
        if (previous.CloseCash != history.CloseCash)
            changes.Add($"Recorded Cash {previous.CloseCash.FormatCurrency()} → {history.CloseCash.FormatCurrency()}");

        // Close Amount
        if (previous.CloseAmount != history.CloseAmount)
            changes.Add($"Closing Amount {previous.CloseAmount.FormatCurrency()} → {history.CloseAmount.FormatCurrency()}");

        return changes.Count > 0 ? string.Join(" and ", changes) : "No change";
    }

}