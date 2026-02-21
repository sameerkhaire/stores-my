using StoreUI.Pages.Print;

namespace StoreUI.Pages.Interfaces;

/// <summary>
/// Provides methods to print content from the UI.
/// </summary>
public interface IPrintService
{
    Task PrintAsync(PrintOptions? options = null);
}