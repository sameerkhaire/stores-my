using System.Text.RegularExpressions;
using Common.Utility.Extensions;

namespace Common.Utility.Barcode.Validator;

/// <summary>
/// Validates UPC-A barcodes.
/// </summary>
/// <param name="customCheck">
/// Optional custom validation function for additional checks.
/// </param>
public sealed class UpcAValidator(Func<string, bool>? customCheck = null) : IBarcodeValidator
{
    private static readonly Regex Digits12 = new(@"^\d{12}$", RegexOptions.Compiled);

    /// <summary>
    /// Checks if the input string is a valid UPC-A barcode.
    /// </summary>
    /// <param name="input">The barcode string to validate.</param>
    /// <returns>True if valid, otherwise false.</returns>
    public bool IsValid(string input)
    {
        if (!Digits12.IsMatch(input))
            return false;

        if(!BarcodeExtensions.IsValidUpcAChecksum(input))
            return false;
        
        return customCheck?.Invoke(input) ?? true;
    }
}