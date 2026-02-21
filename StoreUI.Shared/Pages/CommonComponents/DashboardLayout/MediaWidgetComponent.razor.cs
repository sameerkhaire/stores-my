using Common.Utility.Models.SessionStorage;
using Microsoft.AspNetCore.Components;
using StoreApi;
using StoreInterface.Models.Image;
using StoreUI.Pages.Interfaces;
using System.ComponentModel.DataAnnotations;

namespace StoreUI.Pages.Pages.CommonComponents.DashboardLayout
{
    public partial class MediaWidgetComponent : BaseWidgetComponent
    {
        [Inject] public IAppStorageService? SessionStorageService { get; set; }

        [Parameter]
        public double CellWidth { get; set; } = 0;

        [Parameter]
        public double CellHeight { get; set; } = 0;    

        /// <summary>
        /// This parameter contains the dashboard layout id which is associated with [ScreenLayoutDetailsModel]
        /// </summary>
        [Parameter, Required]
        public string DashboardLayoutIdWithDeviceType { get; set; } = string.Empty;

        private string? ImageBase64 { get; set; }
        private bool IsLoading { get; set; } = true;
        public string? OldUploadedMediaId { get; set; }

        protected override void OnParametersSet()
        {
            if (ScreenLayoutData.UploadedMediaId == OldUploadedMediaId)
            {
                return;
            }
            _ = LoadImageAsync();
        }

        private async Task LoadImageAsync()
        {
            var uploadedMediaId = ScreenLayoutData.UploadedMediaId;
            try
            {
                if (string.IsNullOrEmpty(uploadedMediaId))
                {
                    return;
                }

                IsLoading = true;
                await InvokeAsync(StateHasChanged);

                // Get the persisted image from the session storage
                // Fetch image from session storage first
                var cacheKey = $"{DashboardLayoutIdWithDeviceType}-{ScreenLayoutData.Identifier}";
                var localMediaInfoModel = await SessionStorageService!.GetItemAsync<LocalMediaInfoModel>(cacheKey);
                if (localMediaInfoModel is not null)
                    ImageBase64 = localMediaInfoModel.Base64;

                // If ImageBase64 still null or empty, try to fetch the image from the default screen config
                if (string.IsNullOrEmpty(ImageBase64))
                {
                    var imageDownloadRequest = new ImageDownloadRequest
                    {
                        Width = (int)CellWidth,
                        Height = (int)CellHeight,
                        ImageId = uploadedMediaId,
                    };

                    // Replace with your API endpoint to fetch the image
                    var responseWrapper = await TerminalData.DataApi.ImageDownload(imageDownloadRequest);

                    if (responseWrapper.IsSuccess)
                    {
                        var imageBytes = responseWrapper.Data ?? [];
                        if (imageBytes.Length == 0)
                        {
                            ImageBase64 = null;
                            return;
                        }

                        // Convert the byte array to a Base64 string
                        ImageBase64 = $"data:image/png;base64,{Convert.ToBase64String(imageBytes)}";
                    }
                    else
                    {
                        ImageBase64 = null;
                    }
                }
            }
            catch (Exception ex)
            {
                Console.WriteLine($"Error loading image: {ex.Message}");
                ImageBase64 = null;
            }
            finally
            {
                IsLoading = false;
                await InvokeAsync(StateHasChanged);
                OldUploadedMediaId = uploadedMediaId;
            }
        }
    }
}
