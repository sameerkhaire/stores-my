using Android.Content;
using Android.OS;
using Android.Print;
using StoreUI.Pages.Interfaces;
using StoreUI.Pages.Print;
using Application = Microsoft.Maui.Controls.Application;
using Activity = Android.App.Activity;
using WebView = Android.Webkit.WebView;
using Microsoft.Maui;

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
        var activity = await GetActivityAsync();
        var printManager = GetPrintManager(activity);

        var mainPage = Application.Current?.MainPage
                       ?? throw new Exception("MainPage is null");

        var webView = mainPage.FindByName<Microsoft.AspNetCore.Components.WebView.Maui.BlazorWebView>("blazorWebView")
                              ?.Handler?.PlatformView
                          as WebView
                      ?? TryGetWebViewFromContent(mainPage)
                      ?? throw new Exception("Could not locate Android WebView.");

        var jobName = $"{Application.Current?.GetType().Name} Document";

        var tcs = new TaskCompletionSource<bool>();
        var adapter = webView.CreatePrintDocumentAdapter(jobName);
        var proxyAdapter = new ProxyPrintDocumentAdapter(adapter, () => tcs.TrySetResult(true));

        printManager.Print(jobName, proxyAdapter, new PrintAttributes.Builder().Build());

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

    /// <summary>
    /// A print adapter that forwards everything to the real adapter,
    /// but intercepts OnFinish to fire your callback.
    /// </summary>
    private class ProxyPrintDocumentAdapter(PrintDocumentAdapter inner, Action onFinish) : PrintDocumentAdapter
    {
        public override void OnLayout(
            PrintAttributes? oldAttr,
            PrintAttributes? newAttr,
            CancellationSignal? cancellation,
            LayoutResultCallback? callback,
            Bundle? extras)
            => inner.OnLayout(oldAttr, newAttr, cancellation, callback, extras);

        public override void OnWrite(PageRange[]? pages,
            ParcelFileDescriptor? destination,
            CancellationSignal? cancellation,
            WriteResultCallback? callback)
            => inner.OnWrite(pages, destination, cancellation, callback);

        public override void OnFinish()
        {
            try
            {
                inner.OnFinish();
            }
            finally
            {
                // Make sure we always signal completion even if inner throws
                onFinish();
            }
        }
    }

    private static async Task PrintHtmlAsync(object html)
    {
        if (html is not string htmlString)
            throw new ArgumentException("HTML content must be a string.", nameof(html));
        
        var activity = await GetActivityAsync();
        var printManager = GetPrintManager(activity);

        var tcs = new TaskCompletionSource<bool>();

        var webView = CreateOffscreenWebView(activity);

        webView.SetWebViewClient(new WebViewClientInterceptor(() =>
        {
            try
            {
                var jobName = $"{Application.Current?.GetType().Name} Print Job";

                var adapter = webView.CreatePrintDocumentAdapter(jobName);
                var proxyAdapter = new ProxyPrintDocumentAdapter(adapter, () =>
                {
                    webView.Destroy(); // cleanup after printing
                    tcs.TrySetResult(true);
                });

                printManager.Print(jobName, proxyAdapter, new PrintAttributes.Builder().Build());
            }
            catch (Exception ex)
            {
                webView.Destroy();
                tcs.TrySetException(ex);
            }
        }));

        // Load the HTML content safely
        var base64 = Convert.ToBase64String(System.Text.Encoding.UTF8.GetBytes(htmlString));
        webView.LoadData(base64, "text/html; charset=utf-8", "base64");

        await tcs.Task;
    }

    private static async Task PrintUrlAsync(string url)
    {
        var activity = await GetActivityAsync();
        var printManager = GetPrintManager(activity);

        var tcs = new TaskCompletionSource<bool>();

        var webView = CreateOffscreenWebView(activity);

        webView.SetWebViewClient(new WebViewClientInterceptor(() =>
        {
            try
            {
                var jobName = $"{Application.Current?.GetType().Name} Print Job";

                var adapter = webView.CreatePrintDocumentAdapter(jobName);
                var proxyAdapter = new ProxyPrintDocumentAdapter(adapter, () =>
                {
                    webView.Destroy(); // cleanup after printing
                    tcs.TrySetResult(true);
                });

                printManager.Print(jobName, proxyAdapter, new PrintAttributes.Builder().Build());
            }
            catch (Exception ex)
            {
                webView.Destroy();
                tcs.TrySetException(ex);
            }
        }));

        // Start loading the URL
        webView.LoadUrl(url);

        await tcs.Task;
    }

    private static WebView? TryGetWebViewFromContent(Element? mainPage)
    {
        return (mainPage as ContentPage)?.Content is Microsoft.AspNetCore.Components.WebView.Maui.BlazorWebView bwv
            ? bwv.Handler?.PlatformView as WebView
            : null;
    }

    private static Task<Activity> GetActivityAsync()
    {
        var mauiContext = IPlatformApplication.Current?.Application.Windows[0]?.Handler?.MauiContext
                          ?? throw new Exception("MauiContext is null");

        return Task.FromResult(mauiContext.Context as Activity
                               ?? throw new Exception("Activity context is null"));
    }

    private static PrintManager GetPrintManager(Activity activity)
    {
        return activity.GetSystemService(Context.PrintService) as PrintManager
               ?? throw new Exception("PrintManager not available.");
    }

    private static WebView CreateOffscreenWebView(Activity activity)
    {
        var webView = new WebView(activity)
        {
            Visibility = Android.Views.ViewStates.Gone
        };

        webView.Settings.JavaScriptEnabled = true;
        return webView;
    }

    private class WebViewClientInterceptor(Action onPageFinishedCallback) : Android.Webkit.WebViewClient
    {
        public override void OnPageFinished(WebView? view, string? url)
        {
            base.OnPageFinished(view, url);
            onPageFinishedCallback();
        }
    }

    /// <summary>
    /// A helper class to handle the result of a JavaScript evaluation.
    /// </summary>
    private class JavascriptCallback(Action<string> onReceiveValue) : Java.Lang.Object, Android.Webkit.IValueCallback
    {
        public void OnReceiveValue(Java.Lang.Object? value)
        {
            onReceiveValue?.Invoke(value?.ToString() ?? string.Empty);
        }
    }
}