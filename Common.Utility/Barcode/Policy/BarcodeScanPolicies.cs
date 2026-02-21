using Common.Utility.Barcode.Normalize;
using Common.Utility.Barcode.Validator;

namespace Common.Utility.Barcode.Policy;

/// <summary>
/// Provides predefined barcode scan policies.
/// </summary>
public static class BarcodeScanPolicies
{
    /// <summary>
    /// Policy for scanning UPC-A barcodes, allowing EAN-13 normalization.
    /// </summary>
    /// <param name="upcAValidator">Optional custom validator for UPC-A barcodes.</param>
    /// <returns>A configured <see cref="BarcodeScanPolicy"/>.</returns>
    public static BarcodeScanPolicy UpcAWithEan13Normalization(Func<string, bool>? upcAValidator = null)
        => new BarcodeScanPolicy()
            .Allow(BarcodeKind.UpcA)
            .AddNormalizer(new Ean13LeadingZeroToUpcANormalizer())
            .AddValidator(BarcodeKind.UpcA, new UpcAValidator());

    /// <summary>
    /// Policy for decoding all supported barcode formats.
    /// </summary>
    /// <returns>A configured <see cref="BarcodeScanPolicy"/>.</returns>
    public static BarcodeScanPolicy DecodeAll()
        => new BarcodeScanPolicy().AllowAllFormats();
}