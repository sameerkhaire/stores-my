using Microsoft.Extensions.Logging;
using StoreUI.Pages.Logging.LogTarget;

namespace StoreUI.Pages.Logging;

/// <summary>
/// A rule that determines whether a log entry (category + level) should be routed to a specific target.
/// </summary>
/// <param name="categoryPattern">Lightweight wildcard pattern used to match logger categories.</param>
/// <param name="min">Inclusive minimum allowed level.</param>
/// <param name="max">Inclusive maximum allowed level.</param>
/// <param name="target">Target to receive matching entries.</param>
public class LoggingRule(string categoryPattern, LogLevel min, LogLevel max, ILogTarget target)
{
    /// <summary>
    /// The category pattern used for matching. Supports a single '*' wildcard.
    /// </summary>
    public string CategoryPattern { get; } = categoryPattern;

    /// <summary>
    /// Minimum level included by the rule (inclusive).
    /// </summary>
    public LogLevel Min { get; } = min;

    /// <summary>
    /// Maximum level included by the rule (inclusive).
    /// </summary>
    public LogLevel Max { get; } = max;

    /// <summary>
    /// The target to which matching log entries will be forwarded.
    /// </summary>
    public ILogTarget Target { get; } = target;

    /// <summary>
    /// Determines whether the given category and level match this rule.
    /// </summary>
    /// <param name="category">The logger category name.</param>
    /// <param name="level">The log level of the entry.</param>
    /// <returns><c>true</c> if the rule matches; otherwise <c>false</c>.</returns>
    public bool Matches(string category, LogLevel level)
    {
        if (level < Min || level > Max) 
            return false;

        if (CategoryPattern == "*" || CategoryPattern == "**") return true;
        
        // Very lightweight wildcard (single * anywhere)
        if (CategoryPattern.Contains('*'))
        {
            var pattern = CategoryPattern.Trim();

            if (pattern == "*") 
                return true;

            if (pattern.StartsWith("*") && pattern.EndsWith("*"))
                return category.Contains(pattern.Trim('*'));

            if (pattern.StartsWith("*"))
                return category.EndsWith(pattern.TrimStart('*'));

            if (pattern.EndsWith("*"))
                return category.StartsWith(pattern.TrimEnd('*'));
        }

        return string.Equals(CategoryPattern, category, System.StringComparison.Ordinal);
    }
}
