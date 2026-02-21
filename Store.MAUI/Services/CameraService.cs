using Common.Utility.Models.ScreenLayoutModels;
using CommunityToolkit.Maui.Alerts;
using StoreUI.Pages.Interfaces;
using CommunityToolkit.Maui.Core;
using Store.MAUI.Utility;


namespace StoreUI.Pages.Services
{
    /// <summary>
    /// Captures an image and returns all required details for upload.
    /// </summary>
    public class CameraService : ICameraService
    {
        public async Task<FileUpload?> CapturePhotoAsync()
        {
            if (!MediaPicker.Default.IsCaptureSupported)
                return null;

            try
            {
                var option = new SnackbarOptions
                {
                    BackgroundColor = Colors.Red,
                    TextColor = Colors.White,
                    ActionButtonTextColor = Colors.White,
                };

                var status = await Permissions.CheckStatusAsync<Permissions.Camera>();
                if (status != PermissionStatus.Granted)
                {
                    status = await Permissions.RequestAsync<Permissions.Camera>();
                }

                if (status != PermissionStatus.Granted)
                {
                    await Application.Current.MainPage.DisplaySnackbar(
                        "Please grant camera permission to capture images.", visualOptions: option
                    );
                    return null;
                }

                var photo = await MediaPicker.Default.CapturePhotoAsync();
                if (photo == null)
                    return null;

                var allowedTypes = new[] { "image/jpeg", "image/jpg", "image/png", "jpeg", "jpg", "png" };
                if (!allowedTypes.Contains(photo.ContentType?.ToLower()))
                {
                    var notSupportedMsg = $"The image format \"{photo.ContentType}\" is not supported. " +
                                          "Supported formats are JPG, JPEG, and PNG.";
                    await Application.Current.MainPage.DisplaySnackbar(
                        notSupportedMsg, visualOptions: option
                    );
                    return null;
                }


                using var stream = await photo.OpenReadAsync();
                using var ms = new MemoryStream();
                await stream.CopyToAsync(ms);

                // Determine proper MIME type
                string contentType = photo.ContentType?.ToLower() ?? "";
                string fileName = photo.FileName ?? $"IMG_{DateTime.Now:yyyyMMdd_HHmmss}.jpg";

                // If ContentType is missing or weird, infer from file extension
                if (contentType == "png" || fileName.EndsWith(".png", StringComparison.OrdinalIgnoreCase))
                    contentType = "image/png";
                else if (contentType == "jpg" || contentType == "jpeg" || fileName.EndsWith(".jpg", StringComparison.OrdinalIgnoreCase) || fileName.EndsWith(".jpeg", StringComparison.OrdinalIgnoreCase))
                    contentType = "image/jpeg";
                // Fallback
                else if (string.IsNullOrWhiteSpace(contentType))
                    contentType = "image/jpeg";

                return new FileUpload
                {
                    FileName = fileName,
                    fileBytes = MobileUtilities.FixOrientation(ms.ToArray(), contentType),
                    FileMIMEType = contentType
                };
            }
            catch (Exception ex)
            {
                var option = new SnackbarOptions
                {
                    BackgroundColor = Colors.Red,
                    TextColor = Colors.White,
                    ActionButtonTextColor = Colors.White,
                };
                await Application.Current.MainPage.DisplaySnackbar(
                    $"An error occurred while capturing the image.: {ex.Message}",
                    visualOptions: option
                );
                return null;
            }
        }
    }
}
