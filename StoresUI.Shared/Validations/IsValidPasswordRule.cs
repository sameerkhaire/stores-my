using System.Text.RegularExpressions;
using StoresUI.Shared.Resources;

namespace StoresUI.Shared.Validations;

/// <summary>
/// Validation rule to check if the provided string meets password requirements.
/// </summary>
/// <remarks>
/// Checks whether the specified password meets the defined requirements:
/// <list type="bullet">
/// <item><description>Length between 12 and 128 characters.</description></item>
/// <item><description>Does not contain three identical characters in a row.</description></item>
/// <item><description>Meets at least three of the following: contains uppercase, lowercase, digit, special character.</description></item>
/// </list>
/// </remarks>
public class IsValidPasswordRule : IValidationRule<string>
{
    public string ValidationMessage { get; set; } = Strings.PasswordValidationMsg;

    public bool Check(string value)
    {
        var password = value.Trim();
        if (string.IsNullOrEmpty(password))
            return false;

        var hasUppercase = Regex.IsMatch(password, AppStrings.ContainsAtLeastOneUppercase);
        var hasLowercase = Regex.IsMatch(password, AppStrings.ContainsAtLeastOneLowercase);
        var hasDigit = Regex.IsMatch(password, AppStrings.ContainsAtLeastOneDigit);
        var hasSpecialCharacter = Regex.IsMatch(password, AppStrings.ContainsAtLeastOneSpecialCharacter);

        var numberOfConditionsMeet = Convert.ToInt32(hasUppercase) +
                                     Convert.ToInt32(hasLowercase) +
                                     Convert.ToInt32(hasDigit) +
                                     Convert.ToInt32(hasSpecialCharacter);

        return password.Length >= 12 && password.Length <= 128
                                     && Regex.IsMatch(password, AppStrings.NotAllowedThreeIdenticalCharactersInRow)
                                     && numberOfConditionsMeet >= 3;
    }
}