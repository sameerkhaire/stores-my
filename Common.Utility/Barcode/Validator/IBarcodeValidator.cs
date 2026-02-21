namespace Common.Utility.Barcode.Validator;

/// <summary>
/// Defines a validator for barcode strings.
/// </summary>
public interface IBarcodeValidator
{
    /// <summary>
    /// Determines whether the specified barcode string is valid.
    /// </summary>
    /// <param name="input">The barcode string to validate.</param>
    /// <returns>True if the barcode is valid; otherwise, false.</returns>
    bool IsValid(string input);
}