using Foundation;
using StoreUI.Pages.Interfaces;
using StoreUI.Pages.Print;
using UIKit;
using WebKit;

namespace Store.MAUI.Services;

public class PrintService : IPrintService
{
    public async Task PrintAsync(PrintOptions? options = null)
    {
        options ??= new PrintOptions();

        switch (options.PrintType)
        {
            case PrintType.Screen:
                await PrintScreenAsync();
                break;
            case PrintType.RawHtml:
            case PrintType.Html:
                await PrintHtmlAsync(options.Printable);
                break;
            case PrintType.Pdf:
                await PrintPdfAsync(options.Printable);
                break;
            case PrintType.Image:
                await PrintImageAsync(options.Printable);
                break;
            case PrintType.Json:
                await PrintJsonAsync(options.Printable);
                break;
            default:
                throw new NotSupportedException("Unknow print type: " + options.PrintType);
        }
    }

    private static async Task PrintScreenAsync()
    {
        var window = Application.Current?.Windows[0];
        if (window == null)
            throw new Exception("Window is null");

        if (window.Page is not ContentPage page)
            throw new Exception("Main page is not a ContentPage");

        if (page.Content is not Microsoft.AspNetCore.Components.WebView.Maui.BlazorWebView blazorWebView)
            throw new Exception("BlazorWebView not found in page content");

        if (blazorWebView.Handler?.PlatformView is not WKWebView wkWebView)
            throw new Exception("WKWebView not found");

        var printFormatter = wkWebView.ViewPrintFormatter;

        var printInfo = UIPrintInfo.PrintInfo;
        printInfo.OutputType = UIPrintInfoOutputType.General;
        printInfo.JobName = "Blazor Print";

        var printController = UIPrintInteractionController.SharedPrintController;
        printController.PrintInfo = printInfo;
        printController.PrintFormatter = printFormatter;

        var tcs = new TaskCompletionSource<bool>();

        // Ensure we present on the main thread
        MainThread.BeginInvokeOnMainThread(() =>
        {
            var didPresent = printController.Present(true, (controller, completed, error) =>
            {
                if (error != null)
                {
                    // Printable error from UIKit
                    tcs.TrySetException(new NSErrorException(error));
                }
                else
                {
                    // completed == true when printed; false if user cancelled
                    tcs.TrySetResult(completed);
                }
            });

            if (!didPresent)
            {
                // e.g. on iPad you might need to supply a source rect or bar-button
                tcs.TrySetException(new InvalidOperationException("Print controller failed to present"));
            }
        });

        await tcs.Task;
    }

    private static async Task PrintHtmlAsync(object html)
    {
        if (html is not string htmlString)
            throw new ArgumentException("HTML content must be a string.", nameof(html));

        var tcs = new TaskCompletionSource<bool>();

        await MainThread.InvokeOnMainThreadAsync(() =>
        {
            var webView = new WKWebView(CoreGraphics.CGRect.Empty, new WKWebViewConfiguration());

            // The navigation delegate is used to know when the webview has finished loading the content.
            var navigationDelegate = new WebViewNavigationDelegate(() =>
            {
                var printInfo = UIPrintInfo.PrintInfo;
                printInfo.OutputType = UIPrintInfoOutputType.General;
                printInfo.JobName = "Print HTML";

                var printController = UIPrintInteractionController.SharedPrintController;
                printController.PrintInfo = printInfo;
                printController.PrintFormatter = webView.ViewPrintFormatter;

                printController.Present(true, (controller, completed, error) =>
                {
                    if (error != null)
                    {
                        tcs.TrySetException(new NSErrorException(error));
                    }
                    else
                    {
                        tcs.TrySetResult(completed);
                    }
                });
            });

            webView.NavigationDelegate = navigationDelegate;
            webView.LoadHtmlString(htmlString, NSBundle.MainBundle.BundleUrl);
        });

        await tcs.Task;
    }

    private static Task PrintPdfAsync(object pdf)
    {
        throw new NotImplementedException("Print Pdf is not implemented yet. ");
    }

    private static Task PrintJsonAsync(object json)
    {
        throw new NotImplementedException("Print Json is not implemented yet. ");
    }

    private static Task PrintImageAsync(object imageUrl)
    {
        throw new NotImplementedException("Print Image is not implemented yet. ");
    }

    private static Task PrintRawHtmlAsync(object rawHtml)
    {
        throw new NotImplementedException("Print Raw Html is not implemented yet. ");
    }

    private class WebViewNavigationDelegate(Action onFinished) : WKNavigationDelegate
    {
        public override void DidFinishNavigation(WKWebView webView, WKNavigation navigation)
        {
            // The web content has finished loading.
            onFinished?.Invoke();
            // De-register the delegate to avoid potential memory leaks
            webView.NavigationDelegate = null;
        }

        public override void DidFailNavigation(WKWebView webView, WKNavigation navigation, NSError error)
        {
            // Handle navigation failure if necessary
            Console.WriteLine($"Webview navigation failed: {error.LocalizedDescription}");
            webView.NavigationDelegate = null;
        }
    }
}