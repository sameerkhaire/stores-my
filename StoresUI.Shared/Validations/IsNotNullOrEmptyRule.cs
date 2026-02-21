using StoresUI.Shared.Resources;

namespace StoresUI.Shared.Validations;

/// <summary>
/// Validation rule that checks if a string is not null, empty, or whitespace.
/// </summary>
public class IsNotNullOrEmptyRule : IValidationRule<string>
{
    public string ValidationMessage { get; set; } = Strings.FieldRequiredValidationMessage;

    public bool Check(string value)
    {
        return value is { } str &&
               !string.IsNullOrWhiteSpace(str);
    }
}