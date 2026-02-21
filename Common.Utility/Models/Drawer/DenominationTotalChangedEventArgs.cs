namespace Common.Utility.Models.Drawer;

/// <summary>
/// Event arguments for when the total count of a specific denomination changes.
/// </summary>
public class DenominationTotalChangedEventArgs(Denominations denomination, int count)
{
    public Denominations Denomination { get; set; } = denomination;

    public int Count { get; set; } = count;
}