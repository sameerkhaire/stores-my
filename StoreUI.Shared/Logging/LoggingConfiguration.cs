using Microsoft.Extensions.Logging;
using StoreUI.Pages.Logging.LogTarget;

namespace StoreUI.Pages.Logging;

/// <summary>
/// Holds the runtime logging rules that map logger categories/levels to log targets.
/// </summary>
public class LoggingConfiguration
{
    private readonly List<LoggingRule> _rules = [];

    /// <summary>
    /// Gets the active logging rules in the order they were added.
    /// </summary>
    public IReadOnlyList<LoggingRule> Rules => _rules;

    /// <summary>
    /// Adds a logging rule that forwards entries within the given level range and matching category pattern
    /// to the specified <see cref="ILogTarget"/>.
    /// </summary>
    /// <param name="min">Minimum <see cref="LogLevel"/> to include.</param>
    /// <param name="max">Maximum <see cref="LogLevel"/> to include.</param>
    /// <param name="target">The <see cref="ILogTarget"/> that will receive matching entries.</param>
    /// <param name="categoryPattern">A lightweight wildcard pattern to match category names (default '*').</param>
    /// <returns>The current <see cref="LoggingConfiguration"/> for fluent chaining.</returns>
    public LoggingConfiguration AddTarget(
        LogLevel min,
        LogLevel max,
        ILogTarget target,
        string categoryPattern = "*")
    {
        _rules.Add(new LoggingRule(categoryPattern, min, max, target));
        return this;
    }
}
