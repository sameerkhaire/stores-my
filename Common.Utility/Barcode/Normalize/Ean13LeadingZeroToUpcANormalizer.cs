namespace Common.Utility.Barcode.Normalize;

/// <summary>
/// Normalizes EAN-13 barcodes with a leading zero to UPC-A format.
/// </summary>
public sealed class Ean13LeadingZeroToUpcANormalizer : IBarcodeNormalizationRule
{
    /// <summary>
    /// Attempts to normalize an EAN-13 barcode with a leading zero to UPC-A.
    /// </summary>
    /// <param name="input">The input barcode string.</param>
    /// <param name="normalized">The normalized barcode string if successful; otherwise, the original input.</param>
    /// <returns>True if normalization succeeded; otherwise, false.</returns>
    public bool TryNormalize(string input, out string normalized)
    {
        normalized = input;
        
        if (string.IsNullOrWhiteSpace(input))
            return false;

        var trimmed = input.Trim();

        if (trimmed.Length != 13 || !trimmed.All(char.IsDigit))
            return false;

        if (!trimmed.StartsWith("0")) 
            return false;
        
        normalized = trimmed[1..];
        return true;
    }
}