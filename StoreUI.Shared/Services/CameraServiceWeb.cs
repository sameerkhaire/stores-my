using Common.Utility.Models.ScreenLayoutModels;
using Microsoft.JSInterop;
using StoreUI.Pages.Interfaces;

namespace StoreUI.Pages.Services
{
    /// <summary>
    /// Captures an image and returns all required details for upload.
    /// </summary>
    public class CameraServiceWeb : ICameraService
    {
        private readonly IJSRuntime js;

        public CameraServiceWeb(IJSRuntime js)
        {
            this.js = js;
        }

        public async Task<FileUpload?> CapturePhotoAsync()
        {
            var base64 = await js.InvokeAsync<string>("captureImageAndReturnBase64");
            if (string.IsNullOrEmpty(base64))
                return null;

            var fileBytes = Convert.FromBase64String(base64);
            return new FileUpload
            {
                FileName = $"IMG_{DateTime.Now:yyyyMMdd_HHmmss}.png",
                fileBytes = fileBytes,
                FileMIMEType = "image/png"
            };
        }
    }
}
