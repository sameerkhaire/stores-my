namespace StoreUI.Pages.Print;

/// <summary>
/// Specifies the type of print output.
/// </summary>
public enum PrintType
{
    /// <summary>
    /// PDF print type.
    /// </summary>
    Pdf,

    /// <summary>
    /// HTML print type.
    /// </summary>
    Html,

    /// <summary>
    /// Image print type.
    /// </summary>
    Image,

    /// <summary>
    /// JSON print type.
    /// </summary>
    Json,

    /// <summary>
    /// Raw HTML print type.
    /// </summary>
    RawHtml,

    /// <summary>
    /// Screen print type.
    /// </summary>
    Screen
}

/// <summary>
/// Extension methods for the <see cref="PrintType"/> enum.
/// </summary>
public static class PrintTypeExtensions
{
    /// <summary>
    /// Converts the <see cref="PrintType"/> value to its corresponding JavaScript string representation.
    /// </summary>
    /// <param name="printType">The print type.</param>
    /// <returns>A string representing the print type for JavaScript interop.</returns>
    /// <exception cref="ArgumentOutOfRangeException">Thrown when the print type is not recognized.</exception>
    public static string ToJsString(this PrintType printType)
    {
        return printType switch
        {
            PrintType.Pdf => "pdf",
            PrintType.Html => "html",
            PrintType.Image => "image",
            PrintType.Json => "json",
            PrintType.RawHtml => "raw-html",
            PrintType.Screen => "screen",
            _ => throw new ArgumentOutOfRangeException(nameof(printType), printType, null)
        };
    }
}