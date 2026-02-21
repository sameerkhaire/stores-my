using StoreInterface.Enums;
using System;

namespace Common.Utility.Models.Transactions
{
    public class TransactionFilter : IEquatable<TransactionFilter>
    {
        public DateTime? StartDate { get; set; }

        public DateTime? EndDate { get; set; }

        public bool IsSortByDescendingOrder { get; set; } = true;

        public string? MinimumPrice { get; set; }

        public string? MaximumPrice { get; set; }

        public string? SelectedMerchantKey { get; set; }

        public string? SelectedPaymentType { get; set; }

        public string? SelectedCardType { get; set; }

        public string? SelectedPaymentStatus { get; set; }

        public string? TransactionId { get; set; }

        public string? Last4Digits { get; set; }
        
        public string? LastName { get; set; }

        public bool VoidRefundOnly { get; set; } = false;

        public string? LocationIds { get; set; }

        public string? EventIds { get; set; }

        public string? TerminalId { get; set; }

        public string? UserId { get; set; }

        public bool Equals(TransactionFilter? other)
        {
            if (other is null)
                return false;

            if (ReferenceEquals(this, other))
                return true;

            return (string.Equals(MinimumPrice, other.MinimumPrice, StringComparison.Ordinal)|| string.Equals(MinimumPrice, string.Empty, StringComparison.Ordinal))
                && (string.Equals(MaximumPrice, other.MaximumPrice, StringComparison.Ordinal)|| string.Equals(MaximumPrice, string.Empty, StringComparison.Ordinal))
                && (string.Equals(SelectedMerchantKey, other.SelectedMerchantKey, StringComparison.Ordinal)|| string.Equals(SelectedMerchantKey, string.Empty, StringComparison.Ordinal))
                && (string.Equals(SelectedPaymentType, other.SelectedPaymentType, StringComparison.Ordinal)|| string.Equals(SelectedPaymentType, string.Empty, StringComparison.Ordinal))
                && (string.Equals(SelectedCardType, other.SelectedCardType, StringComparison.Ordinal) || string.Equals(SelectedCardType, string.Empty, StringComparison.Ordinal))
                && (string.Equals(SelectedPaymentStatus, other.SelectedPaymentStatus, StringComparison.Ordinal) || string.Equals(SelectedPaymentStatus, string.Empty, StringComparison.Ordinal))
                && (string.Equals(TransactionId, other.TransactionId, StringComparison.Ordinal) || string.Equals(TransactionId, string.Empty, StringComparison.Ordinal))
                && (string.Equals(Last4Digits, other.Last4Digits, StringComparison.Ordinal) || string.Equals(Last4Digits, string.Empty, StringComparison.Ordinal))
                && (string.Equals(LastName, other.LastName, StringComparison.Ordinal) || string.Equals(LastName, string.Empty, StringComparison.Ordinal))
                && (string.Equals(LocationIds, other.LocationIds, StringComparison.Ordinal) || string.Equals(LocationIds, string.Empty, StringComparison.Ordinal))
                && (string.Equals(EventIds, other.EventIds, StringComparison.Ordinal) || string.Equals(EventIds, string.Empty, StringComparison.Ordinal))
                && (string.Equals(TerminalId, other.TerminalId, StringComparison.Ordinal) || string.Equals(TerminalId, string.Empty, StringComparison.Ordinal))
                && (string.Equals(UserId, other.UserId, StringComparison.Ordinal) || string.Equals(UserId, string.Empty, StringComparison.Ordinal))
                && VoidRefundOnly == other.VoidRefundOnly;
        }
    }
}
