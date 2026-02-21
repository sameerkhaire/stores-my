using System.Text.RegularExpressions;
using StoresUI.Shared.Resources;

namespace StoresUI.Shared.Validations;

/// <summary>
/// Validation rule to check if the provided string is a valid email address.
/// </summary>
public class MatchRegExRule : IValidationRule<string>
{
    public required string Pattern { get; set; }

    public string ValidationMessage { get; set; } = Strings.EmailNotValidMessage;

    public bool Check(string value)
    {
        return Regex.IsMatch(value.Trim(), Pattern);
    }
}