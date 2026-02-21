namespace StoreUI.Pages.Print;

/// <summary>
/// Represents options for printing.
/// </summary>
public class PrintOptions
{
    /// <summary>
    /// Gets the type of print output.
    /// </summary>
    public PrintType PrintType { get; init; } = PrintType.Screen;

    /// <summary>
    /// Gets the object to be printed.
    /// </summary>
    public object Printable { get; init; } = "Print";
}