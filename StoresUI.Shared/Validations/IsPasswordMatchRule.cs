using StoresUI.Shared.Resources;

namespace StoresUI.Shared.Validations;

/// <summary>
/// Validation rule to check if the provided password matches the original password.
/// </summary>
public class IsPasswordMatchRule(Func<string> getPassword) : IValidationRule<string>
{
    public string ValidationMessage { get; set; } = Strings.PasswordDoesNotMatch;

    public bool Check(string value) => value == getPassword();
}