using Common.Utility.Models.ScreenLayoutModels;
using EmbeddedApiInterface.Service;
using Microsoft.AspNetCore.Components;
using MudBlazor;
using Nextended.Core.Extensions;
using StoreApi;
using StoreInterface.Models.Image;
using StoresUI.Shared.Utils;
using StoreUI.Pages.Interfaces;
using StoreUI.Pages.Pages.CommonComponents.SharableImageLibrary;
using StoreUI.Pages.Pages.InventoryFeature.Items;
using System.ComponentModel.DataAnnotations;

namespace StoreUI.Pages.Pages.CommonComponents
{
    public partial class ItemVariantImageUploadDialog
    {
        [CascadingParameter]
        private MudDialogInstance MudDialog { get; set; }

        [Parameter]
        public bool Disable { get; set; } = false;

        [Parameter]
        public List<FileUpload> UploadedImages { get; set; } = new();
        public List<FileUpload> OldData{ get; set; } = new();

        [Parameter, Required]
        public string VariantName { get; set; }

        [Inject] IDialogService DialogService { get; set; }

        private List<string> DeletedImageIds { get; set; } = new();

        public int MaxSelectableImages = 5;
        public bool IsImageLoading { get; set; } = false;

        private void Submit()
        {
            var returnTuple = Tuple.Create(UploadedImages, DeletedImageIds);
            MudDialog.Close(DialogResult.Ok(returnTuple));
        }

        private void Cancel()
        {
            var returnTuple = Tuple.Create(OldData, new List<string>());
            MudDialog.Close(returnTuple);
        }

        protected override void OnInitialized()
        {
            base.OnInitialized();
            if(UploadedImages == null)
            {
                UploadedImages = new();
            }
            OldData = UploadedImages.Clone();

        }

        /// <summary>
        /// Opens the sharable image library dialog and adds newly selected images to the current group,
        /// ensuring no duplicates are added based on ImageId.
        /// </summary>
        /// <returns>A task that represents the asynchronous operation.</returns>
        /// <remarks>
        /// - Opens a MudBlazor dialog with max selectable images calculated dynamically.
        /// - Filters out already-added images from the selection.
        /// - Fetches file details only for new images and updates <c>ItemGroupImagesWebApp</c>.
        /// </remarks>
        private async Task OpenImageLibrary()
        {
            var dialogParams = new DialogParameters
        {
            { "MaxSelectableImages", MaxSelectableImages - UploadedImages.Count }
        };

            var options = new DialogOptions { CloseButton = false, MaxWidth = MaxWidth.Large, FullWidth = true, NoHeader = true };

            var dialog = DialogService.Show<SharableImageLibrary.SharableImageLibrary>("", dialogParams, options);
            var result = await dialog.Result;

            if (!result.Canceled && result.Data is List<ImageItemModel> selectedImages)
            {
                var newImageIds = selectedImages
                 .Select(img => img.ImageId)
                 .Where(id => UploadedImages?.All(file => file.Id != id) == true)
                 .ToList();

                // Fetch upload details only if there are new ImageIds to add
                if (newImageIds.Any())
                {
                    IsImageLoading = true;
                    _ = InvokeAsync(StateHasChanged);
                    var fetchImageDetails = await GetFileUploadsFromIds(newImageIds);
                    if (fetchImageDetails != null)
                    {
                        UploadedImages?.AddRange(fetchImageDetails);
                    }
                    IsImageLoading = false;
                    _ = InvokeAsync(StateHasChanged);
                }
            }
        }

        /// <summary>
        /// Uploads the images to the server.
        /// </summary>
        /// <param name="uploadableImages">The list of images to upload.</param>
        /// <returns>The list of image IDs.</returns>
        private async Task<List<string>> UploadImagesToServer(List<FileUpload> uploadableImages)
        {
            List<string> imageIds = new List<string>();

            foreach (var uplodableImage in uploadableImages)
            {
                if (uplodableImage.Id.IsNullOrEmpty())
                {
                    using var stream = new MemoryStream(uplodableImage.fileBytes);
                    ResponseWrapper<ImageInfoModel> imageUploadResponse = await TerminalData.DataApi.ImageUploadCreate(
                        stream,
                        uplodableImage.FileMIMEType,
                        new ImageUploadCreateRequest()
                        {
                            TenantId = TerminalData.DataApi.StoreUser.TenantId,
                            Name = uplodableImage.FileName,
                            Keywords = $"{uplodableImage.FileName}",
                            FileName = uplodableImage.FileName,
                            Description = string.Empty,
                            Body = uplodableImage.fileBytes
                        },
                        true
                    );
                    if (imageUploadResponse != null && imageUploadResponse.IsSuccess && imageUploadResponse.Data != null)
                    {
                        imageIds.Add(imageUploadResponse.Data.ImageId);
                    }
                    stream.Close();
                }
                else
                {
                    imageIds.Add(uplodableImage.Id);
                }
            }

            return imageIds;
        }


        /// <summary>
        /// Handles the image capture button click event.
        /// Launches camera capture, validates the file type,
        /// uploads the image to the server, fetches uploaded image details,
        /// and updates the item group image list.
        /// </summary>
        private async Task OnCaptureImageClicked()
        {
            // Capture a photo using the camera service
            var capturedImage = await CameraService.CapturePhotoAsync();

            if (capturedImage == null)
                return;

            // Allowed MIME types for image upload
            var allowedTypes = new[] { "image/jpeg", "image/jpg", "image/png" };

            // Validate MIME type (case-insensitive)
            if (!allowedTypes.Contains(capturedImage.FileMIMEType.ToLower()))
                return;

            IsImageLoading = true;
            _ = InvokeAsync(StateHasChanged);

            // Upload the captured image to the server
            var uploadedImageIds = await UploadImagesToServer([capturedImage]);
            if (uploadedImageIds != null)
            {
                // Fetch uploaded image details using their IDs
                var uploadedImages = await GetFileUploadsFromIds(uploadedImageIds);
                if (uploadedImages != null)
                {
                    UploadedImages.AddRange(uploadedImages);
                    _ = InvokeAsync(StateHasChanged);
                }
            }

            IsImageLoading = false;
        }



        /// <summary>
        /// Retrieves file uploads from a list of image IDs.
        /// </summary>
        /// 
        /// <param name="imageIds">
        /// The list of image IDs
        /// </param>
        /// 
        /// <returns>
        /// The list of file uploads
        /// </returns>
        private async Task<List<FileUpload>> GetFileUploadsFromIds(List<string> imageIds)
        {
            List<FileUpload> fileUploads = new List<FileUpload>();
            if (imageIds != null && imageIds.Count > 0)
            {
                foreach (var id in imageIds)
                {
                    await Task.Run(async () =>
                    {
                        FileUpload fileupload = new FileUpload();
                        ResponseWrapper<ImageInfoModel> responseInfoWrapper = await TerminalData.DataApi.ImageGet(new ImageIdRequest()
                        {
                            ImageId = id,
                        }, true);

                        if (responseInfoWrapper != null && responseInfoWrapper.IsSuccess && responseInfoWrapper.Data != null)
                        {
                            ImageInfoModel imageInfoModel = responseInfoWrapper.Data;
                            ResponseWrapper<byte[]> responseImgWrapper = await TerminalData.DataApi.ImageDownload(new ImageDownloadRequest()
                            {
                                ImageId = id,
                                Height = 48,
                                Width = 48,
                            }, true);

                            if (responseImgWrapper != null && responseImgWrapper.IsSuccess && responseImgWrapper.Data != null)
                            {
                                fileupload = new FileUpload()
                                {
                                    Id = id,
                                    FileName = imageInfoModel.Name,
                                    FileBase64 = Convert.ToBase64String(responseImgWrapper.Data),
                                    fileBytes = responseImgWrapper.Data,
                                    FileMIMEType = imageInfoModel.MimeType,
                                    FileSize = Utilities.GetReadableFileSize(imageInfoModel.Size.ToString()),
                                };
                                fileUploads.Add(fileupload);
                            }
                        }
                    });
                }
            }
            return fileUploads;
        }

        /// <summary>
        /// Here the uploaded image is being cleared.
        /// </summary>
        private void ClearUploadedImage(FileUpload file)
        {
            UploadedImages.Remove(file);
            InvokeAsync(StateHasChanged);
        }

    }
}
