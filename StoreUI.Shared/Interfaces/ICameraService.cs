using Common.Utility.Models.ScreenLayoutModels;

namespace StoreUI.Pages.Interfaces
{
    public interface ICameraService
    {
        /// <summary>
        /// Captures an image and returns all required details for upload.
        /// </summary>
        Task<FileUpload?> CapturePhotoAsync();
    }
}
