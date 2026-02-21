using StoreInterface.Models.Item;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace Common.Utility.Models.Inventory.ManageQuantityAndPrice
{
    /// <summary>
    /// Represents the type of change log entry.
    /// </summary>
    public enum ItemChangeLogType
    {
        /// <summary>
        /// Price change entry (kept first for tie-break sorting).
        /// </summary>
        Price = 0,

        /// <summary>
        /// Quantity change entry.
        /// </summary>
        Quantity = 1
    }

    /// <summary>
    /// Unified change log model for item quantity and price history.
    /// </summary>
    public sealed class QuantityAndPriceChangeLogEntry
    {
        /// <summary>
        /// Indicates whether this entry represents a price or quantity change.
        /// </summary>
        public ItemChangeLogType ChangeType { get; init; }

        /// <summary>
        /// Item identifier associated with this change.
        /// </summary>
        public string ItemId { get; init; } = "";

        /// <summary>
        /// User identifier who made the change.
        /// </summary>
        public string UserId { get; init; } = "";

        /// <summary>
        /// User display name who made the change.
        /// </summary>
        public string UserName { get; init; } = "";

        /// <summary>
        /// Reason or note for the change.
        /// </summary>
        public string Note { get; init; } = "";

        /// <summary>
        /// Timestamp of the change (UTC as received from API).
        /// </summary>
        public DateTime TimeStamp { get; init; }

        /// <summary>
        /// Quantity adjustment value (only for quantity entries).
        /// </summary>
        public int? QuantityAdjustment { get; init; }

        /// <summary>
        /// Updated price value (only for price entries).
        /// </summary>
        public decimal? Price { get; init; }

        /// <summary>
        /// True if this entry is a price change.
        /// </summary>
        public bool IsPriceChange => ChangeType == ItemChangeLogType.Price;

        /// <summary>
        /// True if this entry is a quantity change.
        /// </summary>
        public bool IsQuantityChange => ChangeType == ItemChangeLogType.Quantity;

        /// <summary>
        /// Title label used in the UI.
        /// </summary>
        public string ChangeTitle =>
            IsPriceChange ? "Price" : "Qty Changes";

        /// <summary>
        /// Formatted summary text used in the UI.
        /// </summary>
        public string ChangeSummary
        {
            get
            {
                if (IsQuantityChange)
                {
                    var adj = QuantityAdjustment ?? 0;
                    var sign = adj >= 0 ? "+" : "";
                    return $"Qty Changes : {sign}{adj}";
                }

                return Price.HasValue
                    ? $"Price : ${Price.Value:0.00}"
                    : "Price";
            }
        }

        /// <summary>
        /// Creates a unified entry from a quantity history record.
        /// </summary>
        public static QuantityAndPriceChangeLogEntry FromQuantity(ItemQuantityInfo q) => new()
        {
            ChangeType = ItemChangeLogType.Quantity,
            ItemId = q.ItemId,
            UserId = q.UserId,
            UserName = q.UserName,
            Note = q.Note,
            TimeStamp = q.TimeStamp,
            QuantityAdjustment = q.Adjustment
        };

        /// <summary>
        /// Creates a unified entry from a price history record.
        /// </summary>
        public static QuantityAndPriceChangeLogEntry FromPrice(ItemPriceInfo p) => new()
        {
            ChangeType = ItemChangeLogType.Price,
            ItemId = p.ItemId,
            UserId = p.UserId,
            UserName = p.UserName,
            Note = p.Note,
            TimeStamp = p.TimeStamp,
            Price = p.Price
        };
    }
}

