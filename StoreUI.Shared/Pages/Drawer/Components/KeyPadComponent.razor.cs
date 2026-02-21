using System.Globalization;
using Microsoft.AspNetCore.Components;

namespace StoreUI.Pages.Pages.Drawer.Components;

/// <summary>
/// Represents a numeric keypad component for inputting numbers.
/// </summary>
public partial class KeyPadComponent : ComponentBase
{
    #region Fields

    /// <summary>
    /// Represents the backspace key identifier.
    /// </summary>
    public static readonly string BackSpace = "#";

    #endregion

    #region Properties

    /// <summary>
    /// Indicates whether the keypad allows decimal input.
    /// Default is <c>true</c>.
    /// </summary>
    [Parameter]
    public bool HasDecimalSupport { get; set; } = true;

    #endregion

    #region Events

    /// <summary>
    /// Event triggered when a key is pressed.
    /// The pressed key is passed as a parameter.
    /// </summary>
    [Parameter]
    public EventCallback<string> OnKeyPressed { get; set; }

    #endregion

    #region Commands

    /// <summary>
    /// Invokes the <see cref="OnKeyPressed"/> event when a key is pressed.
    /// </summary>
    /// <param name="key">The key that was pressed.</param>
    private async Task ToggleKeyPressed(string key)
    {
        if (OnKeyPressed.HasDelegate)
        {
            await OnKeyPressed.InvokeAsync(key);
        }
    }

    #endregion

    #region Helpers

    /// <summary>
    /// Processes a numeric input update based on the pressed key.
    /// Supports digits, backspace, and decimal input while enforcing a maximum value.
    /// </summary>
    /// <param name="currentInput">The current input string.</param>
    /// <param name="key">The key that was pressed.</param>
    /// <param name="maxValue">The maximum allowed numeric value (default: <see cref="decimal.MaxValue"/>).</param>
    /// <returns>The updated input string after processing the key press.</returns>
    public static string ProcessKeyUpdate(string currentInput, string key,
        decimal maxValue = decimal.MaxValue)
    {
        if (string.IsNullOrEmpty(key))
            return currentInput;

        // Handle backspace: Remove the last character.
        if (key == BackSpace)
        {
            if (!string.IsNullOrEmpty(currentInput))
            {
                var updated = currentInput.Substring(0, currentInput.Length - 1);

                // If the result is empty, return "0" instead.
                return string.IsNullOrEmpty(updated) ? string.Empty : updated;
            }

            return currentInput;
        }

        // Handle the decimal point.
        if (key == ".")
        {
            // Only allow one decimal point.
            if (!currentInput.Contains('.'))
            {
                // If no digits yet or if current input is "0", start with "0.".
                return string.IsNullOrEmpty(currentInput) || currentInput == "0" || currentInput == "0.00"
                    ? "0."
                    : currentInput + ".";
            }

            return currentInput;
        }

        // Handle digit keys.
        if (char.IsDigit(key[0]))
        {
            // If the current input is "0" (and not a decimal like "0."), replace it.
            if (currentInput is "0" or "0.00")
            {
                currentInput = "";
            }

            // If a decimal is already present, enforce two digits after the decimal.
            if (currentInput.Contains('.'))
            {
                var decimalIndex = currentInput.IndexOf('.');
                var digitsAfterDecimal = currentInput.Length - decimalIndex - 1;
                if (digitsAfterDecimal >= 2)
                {
                    return currentInput; // Do not allow more than 2 digits after the decimal.
                }
            }

            // Form the new input and validate the maximum value.
            var newInput = currentInput + key;
            if (decimal.TryParse(newInput, NumberStyles.Any, CultureInfo.InvariantCulture,
                    out var parsedValue))
            {
                // Do not allow a value greater than max value.
                if (parsedValue > maxValue)
                {
                    return currentInput;
                }

                return newInput;
            }
        }

        return currentInput;
    }

    #endregion
}