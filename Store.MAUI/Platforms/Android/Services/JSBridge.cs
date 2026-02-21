using Android.Content;
using Android.OS;
using Android.Webkit;
using Android.Widget;
using Java.Interop;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;
using Environment = Android.OS.Environment;

namespace Store.MAUI.Platforms.Android.Services
{
    public class JSBridge : Java.Lang.Object
    {
        readonly Context context;

        public JSBridge(Context context)
        {
            this.context = context;
        }

        //TODO need to pass the conf-is-mobile parameter.
        public static String getBase64StringFromBlobUrl(String blobUrl)
        {
            if (blobUrl.StartsWith("blob"))
            {
                return "javascript: var xhr = new XMLHttpRequest();" +
                        "xhr.open('GET', '" + blobUrl + "', true);" +
                        "xhr.setRequestHeader('Content-type','application/pdf');" +
                        "xhr.responseType = 'blob';" +
                        "xhr.onload = function(e) {" +
                        "    if (this.status == 200) {" +
                        "        var blobPdf = this.response;" +
                        "        var reader = new FileReader();" +
                        "        reader.readAsDataURL(blobPdf);" +
                       
                        "        reader.onload = function() {" +
                        "            var base64data = reader.result;" +
                        "            Android.ReceiveBase64(base64data);" +
                        "        }" +
                        "    }" +
                        "};" +
                        "xhr.send();";
            }
            return "javascript: console.log('It is not a Blob URL');";
        }

        [JavascriptInterface]
        [Export("receiveBase64")]
        public void ReceiveBase64(string base64Data)
        {
            try
            {
                // Remove the prefix if it exists: "data:application/pdf;base64,..."
                var base64 = base64Data.Substring(base64Data.IndexOf(",") + 1);
                var bytes = Convert.FromBase64String(base64);
                var filePath = Path.Combine(context.GetExternalFilesDir(Environment.DirectoryDownloads).AbsolutePath, "downloaded_file.pdf");

                File.WriteAllBytes(filePath, bytes);
                Toast.MakeText(context, $"File saved to: {filePath}", ToastLength.Long).Show();
            }
            catch (Exception ex)
            {
                Toast.MakeText(context, $"Error saving file: {ex.Message}", ToastLength.Long).Show();
            }
        }
    }

}
