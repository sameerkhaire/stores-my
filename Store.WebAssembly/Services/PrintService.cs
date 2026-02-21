using Microsoft.JSInterop;
using StoreUI.Pages.Interfaces;
using StoreUI.Pages.Print;

namespace Store.WebAssembly.Services;

/// <summary>
/// Provides print functionality using JavaScript interop.
/// </summary>
public class PrintService(IJSRuntime js) : IPrintService
{
    /// <summary>
    /// Invokes the JavaScript printJS function to print content.
    /// </summary>
    /// <param name="options">
    /// Optional print options. If null, a new <see cref="PrintOptions"/> instance is used.
    /// </param>
    public async Task PrintAsync(PrintOptions? options = null)
    {
        options ??= new PrintOptions();

        var jsOptions = new Dictionary<string, object?>
        {
            ["printable"] = options.Printable,
            ["type"] = options.PrintType.ToJsString()
        };

        await js.InvokeVoidAsync("printJS", jsOptions);
    }
}