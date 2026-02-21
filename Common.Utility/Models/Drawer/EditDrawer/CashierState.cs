namespace Common.Utility.Models.Drawer.EditDrawer;

/// <summary>
/// Represents the state of a cashier in the context of editing a drawer.
/// </summary>
public class CashierState
{
    /// <summary>
    /// Gets or sets the amount in the till.
    /// </summary>
    public decimal TillAmount { get; set; }

    /// <summary>
    /// Gets or sets the recorded check amount.
    /// </summary>
    public decimal? RecordedCheck { get; set; }

    /// <summary>
    /// Gets or sets the recorded cash amount.
    /// </summary>
    public decimal? RecordedCash { get; set; }

    /// <summary>
    /// Gets or sets a value indicating whether the cashier should be retained after completing a transaction.
    /// </summary>
    public bool RetainCashier { get; set; }

    /// <summary>
    /// Gets or sets the reason provided for the change.
    /// </summary>
    public string ReasonForChange { get; set; } = string.Empty;
}
