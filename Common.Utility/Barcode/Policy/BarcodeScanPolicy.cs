using Common.Utility.Barcode.Normalize;
using Common.Utility.Barcode.Validator;

namespace Common.Utility.Barcode.Policy;

/// <summary>
/// Represents a policy for scanning and validating barcodes.
/// </summary>
public sealed class BarcodeScanPolicy
{
    /// <summary>
    /// Gets a value indicating whether all barcode formats are accepted.
    /// </summary>
    public bool DecodeAllFormats { get; private set; }

    /// <summary>
    /// Gets the set of accepted barcode kinds.
    /// </summary>
    public ISet<BarcodeKind> AcceptedKinds { get; private set; } = new HashSet<BarcodeKind>();

    /// <summary>
    /// Gets the list of normalization rules to apply.
    /// </summary>
    public IList<IBarcodeNormalizationRule> Normalizers { get; private set; } = new List<IBarcodeNormalizationRule>();

    /// <summary>
    /// Gets the dictionary of validators for specific barcode kinds.
    /// </summary>
    public IDictionary<BarcodeKind, IBarcodeValidator> Validators { get; private set; } =
        new Dictionary<BarcodeKind, IBarcodeValidator>();

    /// <summary>
    /// Controls how validators are aggregated.
    /// </summary>
    public ValidationMode ValidationMode { get; private set; } = ValidationMode.All;


    /// <summary>
    /// Gets the error message to display when validation fails.
    /// </summary>
    public string ErrorMessage { get; private set; } = "Barcode is not valid. Please try again.";

    /// <summary>
    /// Allows all barcode formats.
    /// </summary>
    /// <returns>The current <see cref="BarcodeScanPolicy"/> instance.</returns>
    public BarcodeScanPolicy AllowAllFormats()
    {
        DecodeAllFormats = true;
        return this;
    }

    /// <summary>
    /// Allows specific barcode kinds.
    /// </summary>
    /// <param name="kinds">The barcode kinds to allow.</param>
    /// <returns>The current <see cref="BarcodeScanPolicy"/> instance.</returns>
    public BarcodeScanPolicy Allow(params BarcodeKind[] kinds)
    {
        foreach (var kind in kinds)
            AcceptedKinds.Add(kind);

        return this;
    }

    /// <summary>
    /// Adds a normalization rule.
    /// </summary>
    /// <param name="rule">The normalization rule to add.</param>
    /// <returns>The current <see cref="BarcodeScanPolicy"/> instance.</returns>
    public BarcodeScanPolicy AddNormalizer(IBarcodeNormalizationRule rule)
    {
        Normalizers.Add(rule);
        return this;
    }

    /// <summary>
    /// Adds a validator for a specific barcode kind.
    /// </summary>
    /// <param name="kind">The barcode kind.</param>
    /// <param name="validator">The validator to add.</param>
    /// <returns>The current <see cref="BarcodeScanPolicy"/> instance.</returns>
    public BarcodeScanPolicy AddValidator(BarcodeKind kind, IBarcodeValidator validator)
    {
        Validators[kind] = validator;
        return this;
    }

    /// <summary>
    /// Sets the validation mode for barcode validation.
    /// </summary>
    /// <param name="mode">The <see cref="ValidationMode"/> to use for validation.</param>
    /// <returns>The current <see cref="BarcodeScanPolicy"/> instance.</returns>
    public BarcodeScanPolicy WithValidationMode(ValidationMode mode)
    {
        ValidationMode = mode;
        return this;
    }

    /// <summary>
    /// Sets a custom error message.
    /// </summary>
    /// <param name="message">The error message.</param>
    /// <returns>The current <see cref="BarcodeScanPolicy"/> instance.</returns>
    public BarcodeScanPolicy WithMessage(string message)
    {
        ErrorMessage = message;
        return this;
    }

    /// <summary>
    /// Attempts to process and validate a raw barcode string.
    /// </summary>
    /// <param name="raw">The raw barcode string.</param>
    /// <param name="normalized">The normalized barcode string if successful; otherwise, the original input.</param>
    /// <param name="error">The error message if validation fails; otherwise, null.</param>
    /// <returns>True if processing and validation succeeded; otherwise, false.</returns>
    public bool TryProcess(string raw, out string normalized, out string? error)
    {
        normalized = raw ?? string.Empty;
        error = null;

        //Normalize
        var changed = true;
        while (changed)
        {
            changed = false;
            foreach (var n in Normalizers)
            {
                if (!n.TryNormalize(normalized, out var next))
                    continue;

                if (string.Equals(next, normalized))
                    continue;

                normalized = next;
                changed = true;
            }
        }

        // Nothing configured -> accept everything
        if (AcceptedKinds.Count == 0 && Validators.Count == 0)
            return true;

        switch (ValidationMode)
        {
            case ValidationMode.Any:
            {
                foreach (var kind in AcceptedKinds)
                {
                    if (Validators.TryGetValue(kind, out var validator) && validator.IsValid(normalized))
                        return true;
                }

                break;
            }

            case ValidationMode.All:
            default:
            {
                var allKindsPassed = true;
                
                //TODO:: how to handle the case where no validators are defined for a kind?
                foreach (var kind in AcceptedKinds)
                {
                    if (!Validators.TryGetValue(kind, out var validator) || !validator.IsValid(normalized))
                    {
                        allKindsPassed = false;
                        break;
                    }
                }

                if (allKindsPassed)
                    return true;

                break;
            }
        }

        error = ErrorMessage;
        return false;
    }
}