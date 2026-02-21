
using Common.Utility.Models.ScreenLayoutModels;
using EmbeddedApiInterface.Service;
using Jose;
using Microsoft.AspNetCore.Components;
using Microsoft.JSInterop;
using MudBlazor;
using Nextended.Core.Extensions;
using StoreApi;
using StoreInterface.Models.Image;
using StoreInterface.Models.Item;
using StoresUI.Shared.Utils;
using StoreUI.Pages.Pages.InventoryFeature.Items;
using System.Runtime.CompilerServices;
using static Google.Rpc.Context.AttributeContext.Types;


namespace StoreUI.Pages.Pages.CommonComponents.SharableImageLibrary
{
    public partial class SharableImageLibrary
    {
        [CascadingParameter] MudDialogInstance MudDialog { get; set; }

        public List<ImageItemModel> Images { get; set; } = new();
        [Parameter] public int MaxSelectableImages { get; set; } = int.MaxValue;

        [Inject] protected IJSRuntime JSRuntime { get; set; }

        private bool _isDialogLoading = true;

        private bool includeGlobalLibrary = true;


        private string _searchText = "";
        protected string searchText
        {
            get => _searchText;
            set
            {
                if (_searchText != value)
                {
                    _searchText = value;
                    ResetDisplayedImages();
                }
            }
        }
        private bool _isLoading;
        protected bool IsLoading
        {
            get => _isLoading;
            set
            {
                _isLoading = value;
                _ = InvokeAsync(StateHasChanged);
            }
        }

        private bool _isImageLoading;
        protected bool IsImageLoading
        {
            get => _isImageLoading;
            set
            {
                _isImageLoading = value;
                _ = InvokeAsync(StateHasChanged);
            }
        }

        private void ResetDisplayedImages()
        {
            _loadedCount = 0;
            DisplayedImages = FilteredImages.Take(_pageSize).ToList();
            _loadedCount = DisplayedImages.Count;
            _ = ResetScrollPositionAsync();
        }

        private async Task ReloadImages(bool value)
        {
            includeGlobalLibrary = value;
            _isDialogLoading = true;
            await GetAllImages();
            _isDialogLoading = false;
        }

        protected List<ImageItemModel> FilteredImages =>
       string.IsNullOrWhiteSpace(searchText)
           ? Images ?? new()
           : (Images ?? new()).Where(img => img.Name.Contains(searchText, StringComparison.OrdinalIgnoreCase)).ToList();

        protected bool MaxSelectableImagesReached => Images.Count(x => x.IsSelected) >= MaxSelectableImages;

        private async Task OnInputFileChanges(List<FileUpload> fileUpload)
        {
            _isDialogLoading = true;
            await UploadImagesToServer(fileUpload ?? []);
            _isDialogLoading = false;
        }
        private void OnFileRemove((List<FileUpload> fileUpload, string deletedImageId) data)
        {

        }

        /// <summary>
        /// Uploads the images to the server.
        /// </summary>
        /// <param name="uploadableImages">The list of images to upload.</param>
        /// <returns>The list of image IDs.</returns>
        private async Task<List<string>> UploadImagesToServer(List<FileUpload> uploadableImages)
        {
            List<string> imageIds = new List<string>();

            var baseUrl = TerminalData.DataApi.BaseUrl;

            foreach (var uplodableImage in uploadableImages)
            {
                if (uplodableImage.Id.IsNullOrEmpty())
                {
                    var baseName = Path.GetFileNameWithoutExtension(uplodableImage?.FileName ?? string.Empty)?.Trim() ?? string.Empty;
                    using var stream = new MemoryStream(uplodableImage.fileBytes);
                    ResponseWrapper<ImageInfoModel> imageUploadResponse = await TerminalData.DataApi.ImageUploadCreate(
                        stream,
                        uplodableImage.FileMIMEType,
                        new ImageUploadCreateRequest()
                        {
                            TenantId = TerminalData.DataApi.StoreUser.TenantId,
                            Name = baseName,
                            Keywords = string.IsNullOrWhiteSpace(baseName) ? string.Empty : $"{baseName}, ",
                            FileName = uplodableImage.FileName,
                            Description = string.Empty,
                            Body = uplodableImage.fileBytes
                        },
                        true
                    );
                    if (imageUploadResponse != null && imageUploadResponse.IsSuccess && imageUploadResponse.Data != null)
                    {
                        var newImage = new ImageItemModel
                        {
                            Name = imageUploadResponse.Data.Name,
                            Url = Utilities.GenerateImageUrlfromId(baseUrl, imageUploadResponse.Data.ImageId),
                            IsSelected = true,
                            ImageId = imageUploadResponse.Data.ImageId,
                            Size = imageUploadResponse.Data.Size,
                            Type = imageUploadResponse.Data.MimeType

                        };

                        Images.Insert(0, newImage);
                        imageIds.Add(imageUploadResponse.Data.ImageId);
                        ResetDisplayedImages();
                        _ = InvokeAsync(StateHasChanged);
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

        protected void ClearSelection()
        {
            foreach (var image in Images)
                image.IsSelected = false;
        }

        protected void ConfirmSelection()
        {
            var selected = Images.Where(x => x.IsSelected).ToList();
            MudDialog.Close(DialogResult.Ok(selected));
        }

        protected override async Task OnInitializedAsync()
        {
            await ReloadImages(includeGlobalLibrary);

        }


        private async Task GetAllImages()
        {
            var request = new ImageSearchRequest
            {
                IncludeGlobal = includeGlobalLibrary,
                Limit = int.MaxValue
            };
            var baseUrl = TerminalData.DataApi.BaseUrl;
            ResponseWrapper<List<ImageInfoModel>> responseWrapper = await TerminalData.DataApi.ImageSearch(request, false);
            if (responseWrapper != null && responseWrapper.IsSuccess && responseWrapper.Data != null)
            {
                Images = responseWrapper.Data
               .Where(info => !string.IsNullOrWhiteSpace(info.ImageId))
               .Select(info => new ImageItemModel
               {
                   Name = info.Name,
                   Url = Utilities.GenerateImageUrlfromId(baseUrl, info.ImageId),
                   IsSelected = false,
                   ImageId = info.ImageId,
                   Size = info.Size,
                   Type = info.MimeType


               })
               .ToList();

                searchText = String.Empty;
                ResetDisplayedImages();
                _ = InvokeAsync(StateHasChanged);
            }
        }
        private async Task ResetScrollPositionAsync()
        {
            await JSRuntime.InvokeVoidAsync("resetScrollTop", _scrollContainerRef);
        }


        protected void CloseDialog()
        {
            MudDialog.Cancel();
        }

        private ElementReference _scrollContainerRef;
        private int _pageSize = 20;
        private int _loadedCount = 0;
        protected List<ImageItemModel> DisplayedImages = new();

        protected override async Task OnAfterRenderAsync(bool firstRender)
        {
            if (firstRender)
            {
                LoadInitialImages();
                _ = InvokeAsync(StateHasChanged);
            }
        }

        private void LoadInitialImages()
        {
            DisplayedImages = FilteredImages.Take(_pageSize).ToList();
            _loadedCount = DisplayedImages.Count;
        }

        private async Task HandleScroll()
        {
            var scrollTop = (int)await JSRuntime.InvokeAsync<double>("getScrollTop", _scrollContainerRef);
            var scrollHeight = (int)await JSRuntime.InvokeAsync<double>("getScrollHeight", _scrollContainerRef);
            var clientHeight = (int)await JSRuntime.InvokeAsync<double>("getClientHeight", _scrollContainerRef);

            if (scrollTop + clientHeight + 100 >= scrollHeight)
            {
                await LoadMoreImages();
            }
        }

        private void ToggleSelection(ImageItemModel image)
        {
            if (image.IsSelected)
            {
                // Allow unselecting always
                image.IsSelected = false;
            }
            else if (!image.IsSelected && !MaxSelectableImagesReached)
            {
                // Allow selecting only if max not reached
                image.IsSelected = true;
            }

            _ = InvokeAsync(StateHasChanged); // reflect UI change
        }


        private string GetNameWithoutExtension(string fileName)
        {
            return Path.GetFileNameWithoutExtension(fileName);
        }

        private async Task LoadMoreImages()
        {
            if (_loadedCount >= FilteredImages.Count) return;

            var nextBatch = FilteredImages.Skip(_loadedCount).Take(_pageSize).ToList();
            DisplayedImages.AddRange(nextBatch);
            _loadedCount = DisplayedImages.Count;
        }
    }
}