namespace StoreUI.Pages.Extensions;

/// <summary>
/// Provides extension methods for <see cref="string"/>.
/// </summary>
public static class StringExtensions
{
    /// <summary>
    /// Returns the string value if it is not null, empty, or whitespace; otherwise, returns the specified placeholder.
    /// </summary>
    /// <param name="value">The string value to check.</param>
    /// <param name="placeholder">The placeholder to return if <paramref name="value"/> is null, empty, or whitespace. Defaults to "—".</param>
    /// <returns>
    /// The original string if it is not null, empty, or whitespace; otherwise, the placeholder.
    /// </returns>
    public static string OrDefault(this string? value, string placeholder = "—")
    {
        return string.IsNullOrWhiteSpace(value) ? placeholder : value;
    }
}
