using Microsoft.JSInterop;
using StoreUI.Pages.Interfaces;

namespace Store.WebAssembly.Services;

/// <summary>
/// Provides a Blazor WebAssembly implementation of <see cref="IUrlService"/> for launching URLs using JavaScript interop.
/// </summary>
public class BlazorUrlService : IUrlService
{
    private readonly IJSRuntime _js;

    /// <summary>
    /// Initializes a new instance of the <see cref="BlazorUrlService"/> class.
    /// </summary>
    /// <param name="js">The JavaScript runtime to use for interop calls.</param>
    public BlazorUrlService(IJSRuntime js)
    {
        _js = js;
    }

    /// <inheritdoc />
    /// <remarks>
    /// Uses <c>window.open</c> via JavaScript interop to open the specified URL in a new browser tab.
    /// </remarks>
    public async Task<bool> LaunchUrlAsync(string url)
    {
        try
        {
            await _js.InvokeVoidAsync("open", url, "_blank");
            return true;
        }
        catch
        {
            return false;
        }
    }
}
