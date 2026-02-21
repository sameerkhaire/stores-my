namespace Common.Utility.Models.Drawer;

/// <summary>
/// Represents an entry for a specific denomination.
/// </summary>
public class DenominationEntry(Denominations denomination)
{
    /// <summary>
    /// The count of the denomination (number of coins or dollar).
    /// </summary>
    public int Count { get; set; }

    /// <summary>
    /// Calculates the total value based on the <see cref="DenominationEntry.Count"/> and <see cref="DenominationEntry.Denomination"/>.
    /// </summary>
    public decimal Total => (long)Count * Denomination.GetCentValue() / 100m;
    
    /// <summary>
    /// The denomination type associated with this entry.
    /// </summary>
    public Denominations Denomination { get; } = denomination;
}