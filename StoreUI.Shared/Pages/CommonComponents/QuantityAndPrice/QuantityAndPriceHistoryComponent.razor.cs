using Common.Utility.Models.Inventory.ManageQuantityAndPrice;
using Microsoft.AspNetCore.Components;
using MudBlazor.Utilities;
using StoreApi;

namespace StoreUI.Pages.Pages.CommonComponents.QuantityAndPrice
{
    public partial class QuantityAndPriceHistoryComponent : ComponentBase
    {
        #region Parameters

        /// <summary>
        /// The item whose historical events are displayed.
        /// </summary>
        [Parameter, EditorRequired] public List<QuantityAndPriceChangeLogEntry> QuantityAndPriceChangeLogModel { get; set; }

        #endregion

        /// <summary>
        /// Builds the CSS class list for the outer step item element.
        /// Adds connector styling unless this is the oldest (last) history entry.
        /// </summary>
        private string StepItemClass(QuantityAndPriceChangeLogEntry history) =>
            new CssBuilder("step-item")
                .AddClass("with-connector", !IsOldestHistory(history))
                .AddClass("last", IsOldestHistory(history))
                .ToString();

        /// <summary>
        /// Builds the CSS class list for the pencil icon representing the event state.
        /// Highlights the most recent event.
        /// </summary>
        private string InnerPencilClass(QuantityAndPriceChangeLogEntry history) =>
            new CssBuilder("inner-pencil")
                .AddClass("active", IsLastestHistory(history))
                .ToString();

        /// <summary>
        /// Builds the CSS class list for an icon container associated with the history step.
        /// </summary>
        private string StepIconClass(QuantityAndPriceChangeLogEntry history) =>
            new CssBuilder("step-icon")
                .AddClass("active", IsLastestHistory(history))
                .ToString();

        /// <summary>
        /// Determines whether the provided history entry is the newest (latest) event.
        /// </summary>
        private bool IsLastestHistory(QuantityAndPriceChangeLogEntry history) =>
            QuantityAndPriceChangeLogModel.IndexOf(history) == 0;

        /// <summary>
        /// Determines whether the provided history entry is the oldest (last) event.
        /// </summary>
        private bool IsOldestHistory(QuantityAndPriceChangeLogEntry history) =>
            QuantityAndPriceChangeLogModel.IndexOf(history) == QuantityAndPriceChangeLogModel.Count - 1;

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

    }
}
