using Microsoft.AspNetCore.Components.WebView;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace Store.MAUI.Services
{
    public interface IDownloadHandler
    {
        void InitializeDownloadHandler(BlazorWebViewInitializedEventArgs webView);
    }
}
