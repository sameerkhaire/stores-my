namespace Common.Utility.Barcode.Validator;

/// <summary>
/// Specifies the validation mode for barcode validation.
/// </summary>
public enum ValidationMode
{
    /// <summary>
    /// Validation passes if any condition is met.
    /// </summary>
    Any,

    /// <summary>
    /// Validation passes only if all conditions are met.
    /// </summary>
    All
}