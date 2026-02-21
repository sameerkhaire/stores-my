using System.ComponentModel;
using Common.Utility.Comparers.Drawer;
using Common.Utility.Models.Drawer;
using StoreInterface.Enums;
using StoreInterface.Models.Drawer;
using StoreUI.Pages.Pages.Drawer.Denomination;

namespace StoreUI.Pages.Pages.Drawer.CloseDrawer;

public class CloseDrawerDataState : INotifyPropertyChanged
{
    private readonly DrawerPreCloseResponseComparer _preCloseResponseComparer = new();

    private readonly CloseDrawerRecordedDataComparer _closeDrawerRecordedDataComparer = new();

    private DrawerPreCloseResponse _salesCloseDrawerData = new();

    /// <summary>
    /// The current view mode of the calculator. <see cref="CalculatorViewMode"/>
    /// </summary>
    public CalculatorViewMode ViewMode { get; set; } = CalculatorViewMode.Simple;

    /// <summary>
    /// Gets or sets the sales data used in the close drawer process.
    /// </summary>
    public DrawerPreCloseResponse SalesCloseDrawerData
    {
        get => _salesCloseDrawerData;
        set
        {
            if (_preCloseResponseComparer.Equals(_salesCloseDrawerData, value))
                return;

            _salesCloseDrawerData = value;
            OnPropertyChanged(nameof(SalesCloseDrawerData));
        }
    }

    private CloseDrawerRecordedData _recordedCloseDrawerData = new();

    /// <summary>
    /// Gets or sets the recorded data captured during the close drawer process.
    /// </summary>
    public CloseDrawerRecordedData RecordedCloseDrawerData
    {
        get => _recordedCloseDrawerData;
        set
        {
            if (_recordedCloseDrawerData.Equals(value))
                return;

            _recordedCloseDrawerData = value;
            OnPropertyChanged(nameof(RecordedCloseDrawerData));
        }
    }

    /// <summary>
    /// Gets a value indicating whether the sales data includes cash payments.
    /// </summary>
    public bool HasSalesCash =>
        SalesCloseDrawerData.TotalAmounts.Any(x => x.PaymentMethod == PaymentMethodType.Cash);

    /// <summary>
    /// Gets a value indicating whether the recorded data includes cash payments.
    /// </summary>
    public bool HasRecordedCash =>
        RecordedCloseDrawerData.TotalAmounts.Any(x => x.PaymentMethod == PaymentMethodType.Cash);

    /// <summary>
    /// Gets a value indicating whether the sales data includes check payments.
    /// </summary>
    public bool HasSalesChecks =>
        SalesCloseDrawerData.TotalAmounts.Any(x => x.PaymentMethod == PaymentMethodType.Check);

    /// <summary>
    /// Gets a value indicating whether the recorded data includes check payments.
    /// </summary>
    public bool HasRecordedChecks =>
        RecordedCloseDrawerData.TotalAmounts.Any(x => x.PaymentMethod == PaymentMethodType.Check);

    /// <summary>
    /// Gets a value indicating whether the sales data includes card payments.
    /// </summary>
    public bool HasCards =>
        SalesCloseDrawerData.TotalAmounts.Any(x => x.PaymentMethod == PaymentMethodType.CreditCard);

    /// <summary>
    /// Gets a value indicating whether the sales data includes source account payments.
    /// </summary>
    public bool HasSourceAccounts =>
        SalesCloseDrawerData.TotalAmounts.Any(x => x.PaymentMethod == PaymentMethodType.SourceAccount);

    /// <summary>
    /// Gets the recorded cash total from the recorded close drawer data.
    /// </summary>
    public decimal RecordedCashTotal =>
        RecordedCloseDrawerData.TotalAmounts.FirstOrDefault(x => x.PaymentMethod == PaymentMethodType.Cash)?.Amount ??
        0.00m;

    /// <summary>
    /// Gets the sales cash total from the sales close drawer data.
    /// </summary>
    public decimal SalesCashTotal =>
        SalesCloseDrawerData.TotalAmounts.FirstOrDefault(x => x.PaymentMethod == PaymentMethodType.Cash)?.Amount ??
        0.00m;

    /// <summary>
    /// Gets the recorded checks total from the recorded close drawer data.
    /// </summary>
    public decimal RecordedChecksTotal =>
        RecordedCloseDrawerData.TotalAmounts.FirstOrDefault(x => x.PaymentMethod == PaymentMethodType.Check)?.Amount ??
        0.00m;

    /// <summary>
    /// Gets the sales checks total from the sales close drawer data.
    /// </summary>
    public decimal SalesChecksTotal =>
        SalesCloseDrawerData.TotalAmounts.FirstOrDefault(x => x.PaymentMethod == PaymentMethodType.Check)?.Amount ??
        0.00m;

    /// <summary>
    /// Gets the sales credit card total from the sales close drawer data.
    /// </summary>
    public decimal SalesCardsTotal =>
        SalesCloseDrawerData.TotalAmounts.FirstOrDefault(x => x.PaymentMethod == PaymentMethodType.CreditCard)
            ?.Amount ??
        0.00m;

    /// <summary>
    /// Gets the sales source account total from the sales close drawer data.
    /// </summary>
    public decimal SalesSourceAccountTotal =>
        SalesCloseDrawerData.TotalAmounts.FirstOrDefault(x => x.PaymentMethod == PaymentMethodType.SourceAccount)
            ?.Amount ??
        0.00m;

    /// <summary>
    /// Gets the total sales amount calculated as the sum of all sales amounts.
    /// </summary>
    public decimal SalesTotal =>
        SalesCloseDrawerData.TotalAmounts.Sum(x => x.Amount);

    /// <summary>
    /// Gets the total recorded amount calculated as the sum of all recorded amounts.
    /// </summary>
    public decimal RecordedTotal =>
        RecordedCloseDrawerData.TotalAmounts.Sum(x => x.Amount);

    /// <summary>
    /// Gets the difference between recorded and sales totals.
    /// A positive value indicates an overage and a negative value indicates a shortage.
    /// </summary>
    public decimal OverShort => RecordedTotal - SalesTotal;

    /// <summary>
    /// Gets a value indicating whether there is a shortage (i.e., the recorded total is less than the sales total).
    /// </summary>
    public bool IsShortage => OverShort < 0;

    /// <summary>
    /// Gets a value indicating whether there is an overage (i.e., the recorded total is greater than the sales total).
    /// </summary>
    public bool IsOverage => OverShort > 0;

    /// <summary>
    /// Gets the total amount recorded for cash and checks combined.
    /// </summary>
    public decimal CashCheckRecordedTotal => RecordedCashTotal + RecordedChecksTotal;

    public bool PrintCloseDrawerReport { get; set; }

    /// <summary>
    /// Updates the recorded close drawer data by applying the given action on a clone of the current data.
    /// After updating, it assigns the modified clone back to trigger property change notifications.
    /// </summary>
    /// <param name="action">The action that modifies the cloned recorded data.</param>
    public void UpdateRecordedData(Action<CloseDrawerRecordedData> action)
    {
        var oldData = RecordedCloseDrawerData.Clone();
        action(oldData);
        RecordedCloseDrawerData = oldData;
    }

    /// <summary>
    /// Occurs when a property value changes.
    /// </summary>
    public event PropertyChangedEventHandler? PropertyChanged;


    /// <summary>
    /// Raises the PropertyChanged event for the specified property.
    /// </summary>
    /// <param name="propertyName">The name of the property that changed.</param>
    private void OnPropertyChanged(string propertyName) =>
        PropertyChanged?.Invoke(this, new PropertyChangedEventArgs(propertyName));

    /// <summary>
    /// Determines whether the specified object is equal to the current state.
    /// </summary>
    /// <param name="other">The other CloseDrawerDataState instance to compare with.</param>
    /// <returns>true if the specified state is equal; otherwise, false.</returns>
    public bool Equals(CloseDrawerDataState? other)
    {
        if (other is null)
            return false;

        if (ReferenceEquals(this, other))
            return true;

        var recorded = _closeDrawerRecordedDataComparer.Equals(RecordedCloseDrawerData, other.RecordedCloseDrawerData);
        var sales = _preCloseResponseComparer.Equals(SalesCloseDrawerData, other.SalesCloseDrawerData);
        return recorded && sales;
    }

    public override bool Equals(object? obj) =>
        Equals(obj as CloseDrawerDataState);

    public override int GetHashCode()
    {
        unchecked
        {
            var hash = 17;
            hash = hash * 23 + (SalesCloseDrawerData?.GetHashCode() ?? 0);
            hash = hash * 23 + (RecordedCloseDrawerData?.GetHashCode() ?? 0);
            return hash;
        }
    }
}