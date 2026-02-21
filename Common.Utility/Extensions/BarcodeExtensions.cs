namespace Common.Utility.Extensions;

public static class BarcodeExtensions
{
    /// <summary>
    /// Converts an EAN-13 code to UPC-A if possible.
    /// If the EAN-13 starts with '0' (GS1 prefix 000–019), the leading zero is removed.
    /// Otherwise, the original code is returned unchanged.
    /// </summary>
    /// <param name="ean13">13-digit EAN code</param>
    /// <returns>12-digit UPC-A if convertible, otherwise the original EAN-13</returns>
    public static string ToUpcA(string ean13)
    {
        if (string.IsNullOrWhiteSpace(ean13))
            throw new ArgumentException("EAN-13 code cannot be null or empty.", nameof(ean13));

        // Normalize input
        ean13 = ean13.Trim();

        if (ean13.Length != 13 || !ean13.All(char.IsDigit))
            throw new ArgumentException("EAN-13 code must be 13 digits.", nameof(ean13));

        // Only EAN-13 codes starting with '0' (North America) can map to UPC-A
        if (ean13.StartsWith("0"))
        {
            return ean13[1..]; // Drop leading zero → UPC-A (12 digits)
        }

        // Otherwise, return unchanged (not convertible to UPC-A)
        return ean13;
    }

    /// <summary>
    /// Tries to convert an EAN-13 code to UPC-A if possible.
    /// If the EAN-13 starts with '0' (GS1 prefix 000–019), the leading zero is removed.
    /// </summary>
    /// <param name="ean13">The input EAN-13 code (13 digits).</param>
    /// <param name="upcA">The output UPC-A code (12 digits) if conversion is possible.</param>
    /// <returns>True if successfully converted, otherwise false.</returns>
    public static bool TryConvertToUpcA(in string ean13, out string upcA)
    {
        upcA = string.Empty;

        if (string.IsNullOrWhiteSpace(ean13))
            return false;

        var trimmed = ean13.Trim();

        if (trimmed.Length != 13 || !trimmed.All(char.IsDigit))
            return false;

        if (!trimmed.StartsWith("0"))
            return false;

        upcA = trimmed[1..];
        return true;
    }

    /// <summary>
    /// Detects whether an EAN-13 is convertible to UPC-A (i.e., starts with 0).
    /// </summary>
    public static bool IsConvertibleToUpcA(string ean13)
    {
        return !string.IsNullOrWhiteSpace(ean13)
               && ean13.Length == 13
               && ean13.All(char.IsDigit)
               && ean13.StartsWith("0");
    }

    /// <summary>
    /// Validates the checksum of a 12-digit UPC-A barcode.
    /// </summary>
    /// <param name="barcode">The 12-digit UPC-A barcode string.</param>
    public static bool IsValidUpcAChecksum(string barcode)
    {
        var sum = 0;

        for (var i = 0; i < 12; i++)
        {
            var digit = barcode[i] - '0';
            sum += (i % 2 == 0) ? digit * 3 : digit; // Multiply odd-positioned digits by 3
        }

        return sum % 10 == 0; // Valid if divisible by 10
    }
}