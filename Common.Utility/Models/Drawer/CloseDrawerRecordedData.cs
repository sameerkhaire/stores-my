using StoreInterface.Models.Drawer;

namespace Common.Utility.Models.Drawer;

public class CloseDrawerRecordedData
{
    public List<TotalAmountModel> TotalAmounts { get; set; } = [];

    public List<CheckDrawerModel> Checks { get; set; } = [];

    public IReadOnlyDictionary<Denominations, DenominationEntry> Cash { get; set; } =
        new Dictionary<Denominations, DenominationEntry>();

    // Custom clone method to create a deep copy.
    public CloseDrawerRecordedData Clone()
    {
        var clone = new CloseDrawerRecordedData
        {
            TotalAmounts = [..TotalAmounts],
            Checks = [..Checks],
            Cash = new Dictionary<Denominations, DenominationEntry>(Cash)
        };
        return clone;
    }
}