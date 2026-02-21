using System.Globalization;

namespace StoresUI.Shared.Utils;

public static class Extensions
{
    /// <summary>
    /// Formats a given decimal amount into a currency string using the "en-US" culture.
    /// E.x - $123.34
    /// </summary>
    /// <param name="amount">The nullable decimal amount to format.</param>
    /// <param name="culture">The culture code used for formatting the currency (default is "en-US").</param>
    /// <returns>A formatted currency string or an empty string if the amount is null or zero.</returns>
    public static string FormatCurrency(this decimal amount, string culture = "en-US")
        => amount.ToString("C", CultureInfo.CreateSpecificCulture(culture));
    
    /// <summary>
    /// Formats a given decimal amount into a currency string using the "en-US" culture.
    /// E.x - $123.34
    /// </summary>
    /// <param name="amount">The nullable decimal amount to format.</param>
    /// <param name="culture">The culture code used for formatting the currency (default is "en-US").</param>
    /// <returns>A formatted currency string or an empty string if the amount is null or zero.</returns>
    public static string FormatCurrency(this decimal? amount, string culture = "en-US")
        => amount.HasValue ? amount.Value.FormatCurrency(culture) : string.Empty;

    /// <summary>
    /// Formats a raw digit string as a US phone number (XXX-XXX-XXXX).
    /// </summary>
    /// <param name="digits">A string containing only numeric digits.</param>
    /// <returns>
    /// The formatted phone number. If fewer than 4 digits, returns the input unchanged.
    /// </returns>
    public static string FormatAsPhone(this string digits)
    {
        if (digits.Length <= 3)
            return digits;
        if (digits.Length <= 6)
            return $"{digits.Substring(0, 3)}-{digits.Substring(3)}";
        return $"{digits.Substring(0, 3)}-{digits.Substring(3, 3)}-{digits.Substring(6)}";
    }


    /// <summary>
    /// Formats a DateTime into a date string and 12-hour time using the specified culture.
    /// E.g. - 1/23/2025 02:34 PM (for en-US)
    /// </summary>
    /// <param name="date">The DateTime to format.</param>
    /// <param name="culture">The culture code used for formatting the date (default is "en-US").</param>
    /// <param name="format">The date and time format string (default is "MM/dd/yyyy hh:mm tt").</param>
    /// <returns>A formatted date/time string.</returns>
    public static string FormatDate(this DateTime date, string culture = "en-US",
        string format = "MM/dd/yyyy hh:mm tt")
        => date.ToString(format, CultureInfo.CreateSpecificCulture(culture));

    /// <summary>
    /// Formats a nullable DateTime into a date string and 12-hour time using the specified culture.
    /// Returns an empty string if the date is null.
    /// </summary>
    /// <param name="date">The nullable DateTime to format.</param>
    /// <param name="culture">The culture code used for formatting the date (default is "en-US").</param>
    /// <param name="format">The date and time format string (default is "MM/dd/yyyy hh:mm tt").</param>
    /// <returns>A formatted date/time string or an empty string if the date is null.</returns>
    public static string FormatDate(this DateTime? date, string culture = "en-US",
        string format = "MM/dd/yyyy hh:mm tt")
        => date.HasValue ? date.Value.FormatDate(culture, format) : string.Empty;

    /// <summary>
    /// Formats a DateOnly into a date string using the specified culture.
    /// E.g. - 1/23/2025 (for en-US)
    /// </summary>
    /// <param name="date">The DateOnly to format.</param>
    /// <param name="culture">The culture code used for formatting the date (default is "en-US").</param>
    /// <param name="format">The date format string (default is "MM/dd/yyyy").</param>
    /// <returns>A formatted date string.</returns>
    public static string FormatDate(this DateOnly date, string culture = "en-US", string format = "MM/dd/yyyy")
        => date.ToString(format, CultureInfo.CreateSpecificCulture(culture));

    /// <summary>
    /// Formats a DateOnly into a date string using the specified culture.
    /// E.g. - 1/23/2025 (for en-US)
    /// </summary>
    /// <param name="date">The DateOnly to format.</param>
    /// <param name="culture">The culture code used for formatting the date (default is "en-US").</param>
    /// <param name="format">The date format string (default is "MM/dd/yyyy").</param>
    /// <returns>A formatted date string.</returns>
    public static string FormatDate(this DateOnly? date, string culture = "en-US", string format = "MM/dd/yyyy")
        => date.HasValue ? date.Value.FormatDate(culture, format) : string.Empty;
}