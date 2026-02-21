namespace Common.Utility.Barcode.Normalize;

/// <summary>
/// Defines a rule for normalizing barcode strings.
/// </summary>
public interface IBarcodeNormalizationRule
{
    /// <summary>
    /// Attempts to normalize the input barcode string.
    /// </summary>
    /// <param name="input">The input barcode string.</param>
    /// <param name="normalized">The normalized barcode string if successful; otherwise, the original input.</param>
    /// <returns>True if normalization succeeded; otherwise, false.</returns>
    bool TryNormalize(string input, out string normalized);
}