namespace Common.Utility.Barcode;

/// <summary>
/// Represents supported barcode formats.
/// </summary>
public enum BarcodeKind
{
    /// <summary>
    /// Unknown or unspecified barcode format.
    /// </summary>
    Unknown,
    /// <summary>
    /// UPC-A barcode format.
    /// </summary>
    UpcA,
    /// <summary>
    /// UPC-E barcode format.
    /// </summary>
    UpcE,
    /// <summary>
    /// EAN-13 barcode format.
    /// </summary>
    Ean13,
    /// <summary>
    /// QR Code format.
    /// </summary>
    QrCode
}