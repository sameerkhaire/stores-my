namespace StoresUI.Shared.Extensions;

/// <summary>
/// Provides extension methods for <see cref="string"/>.
/// </summary>
public static class StringExtensions
{
    /// <summary>
    /// Returns <paramref name="defaultValue"/> when <paramref name="value"/> is null or an empty string.
    /// Otherwise, returns <paramref name="value"/>.
    /// </summary>
    /// <param name="value">The input string to check for null or empty.</param>
    /// <param name="defaultValue">The value to return when <paramref name="value"/> is null or empty.</param>
    /// <returns>
    /// <paramref name="defaultValue"/> if <paramref name="value"/> is null or empty; otherwise <paramref name="value"/>.
    /// </returns>
    public static string IfNullOrEmpty(this string? value, string defaultValue) =>
        string.IsNullOrEmpty(value) ? defaultValue : value;

    /// <summary>
    /// Returns <paramref name="value"/> when it is not null or empty; otherwise invokes
    /// <paramref name="defaultValueFactory"/> and returns its result.
    /// </summary>
    /// <param name="value">The input string to check for null or empty.</param>
    /// <param name="defaultValueFactory">A factory that produces the fallback string. Invoked lazily only when <paramref name="value"/> is null or empty.</param>
    /// <returns>
    /// <paramref name="value"/> if it is not null or empty; otherwise the string returned by <paramref name="defaultValueFactory"/>.
    /// </returns>
    /// <remarks><paramref name="defaultValueFactory"/> must not be null.</remarks>
    public static string IfNullOrEmpty(this string? value, Func<string> defaultValueFactory) =>
        string.IsNullOrEmpty(value) ? defaultValueFactory() : value;

    /// <summary>
    /// Returns <paramref name="defaultValue"/> when <paramref name="value"/> is null, empty,
    /// or consists only of white-space characters. Otherwise, returns <paramref name="value"/>.
    /// </summary>
    /// <param name="value">The input string to check for null, empty or white-space.</param>
    /// <param name="defaultValue">The value to return when <paramref name="value"/> is null, empty or white-space.</param>
    /// <returns>
    /// <paramref name="defaultValue"/> if <paramref name="value"/> is null, empty or white-space; otherwise <paramref name="value"/>.
    /// </returns>
    public static string IfNullOrWhiteSpace(this string? value, string defaultValue) =>
        string.IsNullOrWhiteSpace(value) ? defaultValue : value;

    /// <summary>
    /// Returns <paramref name="value"/> when it is not null, empty, or consists only of white-space characters;
    /// otherwise invokes <paramref name="defaultValueFactory"/> and returns its result.
    /// </summary>
    /// <param name="value">The input string to check for null, empty or white-space.</param>
    /// <param name="defaultValueFactory">A factory that produces the fallback string. Invoked lazily only when <paramref name="value"/> is null, empty or white-space.</param>
    /// <returns>
    /// <paramref name="value"/> if it is not null, empty or white-space; otherwise the string returned by <paramref name="defaultValueFactory"/>.
    /// </returns>
    /// <remarks><paramref name="defaultValueFactory"/> must not be null.</remarks>
    public static string IfNullOrWhiteSpace(this string? value, Func<string> defaultValueFactory) =>
        string.IsNullOrWhiteSpace(value) ? defaultValueFactory() : value;
}