using Common.Utility.Models.ScreenLayoutModels;
using Microsoft.AspNetCore.Components;
using Microsoft.AspNetCore.Components.Forms;
using MudBlazor;
using Nextended.Core.Extensions;
using StoresUI.Shared.Resources;
using StoresUI.Shared.Utils;
using System.ComponentModel.DataAnnotations;
using System.Globalization;

namespace StoreUI.Pages.Pages.InventoryFeature.ImageLibrary
{
    /// <summary>
    /// Backing logic for the image file uploader used in the Image Library.
    /// Handles drag/drop styling, validation, conversion to Base64/bytes and
    /// notifies the parent via callbacks.
    /// </summary>
    public partial class ImageLibraryFileUpload
    {
        /// <summary>
        /// Maximum number of files the control will accept.
        /// Used for count validation.
        /// </summary>
        [Parameter]
        public int FileUploadLimit { get; set; } = int.MaxValue;

        private List<FileUpload>? preUploadedFileList = new List<FileUpload>();

        /// <summary>
        /// Already uploaded files (e.g., for edit flows).
        /// Setting this also seeds the internal <see cref="UploadedFileList"/>.
        /// </summary>
        [Parameter]
        public List<FileUpload> PreUploadedFileList
        {
            get => preUploadedFileList!;
            set
            {
                preUploadedFileList = value.Clone();
                UploadedFileList = preUploadedFileList.Clone();
                progress = 100;
                InvokeAsync(StateHasChanged);
            }
        }

        /// <summary>
        /// Accepted file extensions (e.g., ".jpg,.jpeg,.png").
        /// Binds to the file input accept attribute.
        /// </summary>
        [Parameter]
        public string AcceptedExtensions { get; set; } = string.Empty;

        /// <summary>
        /// Raised after files are selected/added. Supplies the full, current list.
        /// </summary>
        [Parameter, Required]
        public EventCallback<List<FileUpload>> OnInputFileChanges { get; set; }

        /// <summary>
        /// Raised after a file is removed. Supplies the remaining list and the removed file id.
        /// </summary>
        [Parameter, Required]
        public EventCallback<(List<FileUpload>, string deletedImageId)> OnUploadedFileRemove { get; set; }

        /// <summary>
        /// Instructional text displayed in the drop area.
        /// </summary>
        [Parameter, Required]
        public string UploadSectionInfoText { get; set; } = string.Empty;

        /// <summary>
        /// Current list of files tracked by the component.
        /// </summary>
        private List<FileUpload> UploadedFileList = new();

        /// <summary>
        /// Current validation message to display under the control.
        /// </summary>
        private string ImageUploadFieldValidationMsg = string.Empty;

        /// <summary>
        /// Reference to the Mud file upload control to open/clear the picker.
        /// </summary>
        private MudFileUpload<IReadOnlyList<IBrowserFile>>? _fileUpload;

        /// <summary>
        /// Drag/hover CSS class applied to the drop zone.
        /// </summary>
        private string _dragClass = DefaultDragClass;

        /// <summary>
        /// Conversion progress percentage for the active file.
        /// </summary>
        private int progress = 0;

        /// <summary>
        /// Latest browser files provided by the input.
        /// </summary>
        private IReadOnlyList<IBrowserFile>? UploadedFile = null;

        private bool isInvalidFileTypeUploaded = false;

        /// <summary>
        /// Indicates whether the last selection failed validation (type/size/count).
        /// </summary>
        public bool IsInvalidFileUploaded
        {
            get => isInvalidFileTypeUploaded;
            set => isInvalidFileTypeUploaded = value;
        }

        private bool _isLoading;

        /// <summary>
        /// True while the component is processing files (e.g., converting/reading).
        /// </summary>
        public bool IsLoading
        {
            get => _isLoading;
            set
            {
                _isLoading = value;
                InvokeAsync(StateHasChanged);
            }
        }

        /// <summary>
        /// Default CSS class for the dotted drop area.
        /// </summary>
        private const string DefaultDragClass = "uploader-box";

        /// <summary>
        /// Clears the input and resets the drag class.
        /// </summary>
        private async Task ClearAsync()
        {
            await (_fileUpload?.ClearAsync() ?? Task.CompletedTask);
            ClearDragClass();
        }

        /// <summary>
        /// Resets the drop zone to its default style.
        /// </summary>
        private void ClearDragClass() => _dragClass = DefaultDragClass;

        /// <summary>
        /// Highlights the drop zone while dragging over it.
        /// </summary>
        private void SetDragClass() => _dragClass = $"{DefaultDragClass} mud-border-secondary";

        /// <summary>
        /// Handles file selection (browse or drop). Validates, converts, and raises callbacks.
        /// </summary>
        private async void OnInputFileChanged(InputFileChangeEventArgs e)
        {
            IsLoading = true;
            ClearDragClass();

            var files = e.GetMultipleFiles(int.MaxValue);
            var isLimitReached = (UploadedFileList.Count + files.Count) > FileUploadLimit;

            if (!isLimitReached)
            {
                bool allValid = true;
                UploadedFile = files;

                foreach (var file in UploadedFile)
                {
                    var imageFileSize = GetImageFileSize(file); // sets IsInvalidFileUploaded internally
                    if (!IsInvalidFileUploaded)
                    {
                        var base64 = await GetBase64FromIBrowserFile(file);
                        var fileItem = new FileUpload
                        {
                            Id = string.Empty,
                            FileName = file.Name,
                            FileBase64 = base64,
                            FileMIMEType = file.ContentType,
                            FileSize = imageFileSize,
                            Progress = 100,
                            fileBytes = await GetFileBytes(file),
                            FileUrl = string.Empty
                        };
                        UploadedFileList.Add(fileItem);
                    }
                    else
                    {
                        allValid = false;
                    }
                }

                if (!allValid)
                {
                    IsInvalidFileUploaded = true;
                    ImageUploadFieldValidationMsg = Strings.ImageUploadValidation;
                }
            }
            else
            {
                IsInvalidFileUploaded = true;
                ImageUploadFieldValidationMsg =
                    string.Format(CultureInfo.InvariantCulture, Strings.ImageUploadCountValidation, FileUploadLimit);
            }

            await OnInputFileChanges.InvokeAsync(UploadedFileList);
            IsLoading = false;
            await InvokeAsync(StateHasChanged);
        }

        /// <summary>
        /// Reads <paramref name="file"/> into a byte array with a 20 MB limit.
        /// </summary>
        private async Task<byte[]> GetFileBytes(IBrowserFile file)
        {
            const long MaxAllowedSize = 1024 * 1024 * 20;
            if (file.Size > MaxAllowedSize)
                throw new IOException($"Supplied file with size {file.Size} bytes exceeds the maximum of {MaxAllowedSize} bytes.");

            using var memoryStream = new MemoryStream();
            await file.OpenReadStream(MaxAllowedSize).CopyToAsync(memoryStream);
            return memoryStream.ToArray();
        }

        /// <summary>
        /// Returns a human-readable size for <paramref name="file"/> and updates validation flags.
        /// </summary>
        private string GetImageFileSize(IBrowserFile file)
        {
            double size = file.Size;
            string[] units = { "bytes", "KB", "MB", "GB", "TB" };
            int unitIndex = 0;

            while (size >= 1024 && unitIndex < units.Length - 1)
            {
                size /= 1024;
                unitIndex++;
            }

            IsInvalidFileUploaded = !IsUploadedFileValid(unitIndex, file);
            ImageUploadFieldValidationMsg = IsInvalidFileUploaded ? Strings.ImageUploadValidation : string.Empty;

            return $"{size:F2} {units[unitIndex]}";
        }

        /// <summary>
        /// Converts <paramref name="file"/> to Base64 while reporting progress.
        /// </summary>
        private async Task<string> GetBase64FromIBrowserFile(IBrowserFile file)
        {
            var progressData = new Progress<int>(percent =>
            {
                progress = percent;
                InvokeAsync(StateHasChanged);
            });

            return await ConvertFileToBase64WithProgressAsync(file, progressData);
        }

        /// <summary>
        /// Removes the given <paramref name="file"/> from the list and notifies the parent.
        /// </summary>
        private void ClearUploadedImage(FileUpload file)
        {
            UploadedFileList.Remove(file);
            OnUploadedFileRemove.InvokeAsync((UploadedFileList, file.Id));
            InvokeAsync(StateHasChanged);
        }

        /// <summary>
        /// Validates file type and size. Supports png, jpeg, jpg up to <see cref="AppConstants.MaxFileSizeForUploadOperation"/>.
        /// </summary>
        private bool IsUploadedFileValid(int unitIndex, IBrowserFile file)
        {
            string[] supportedTypes = { "png", "jpeg", "jpg" };
            var mimeType = file.ContentType;

            if (unitIndex <= 2 && file.Size <= AppConstants.MaxFileSizeForUploadOperation)
                return supportedTypes.Any(t => mimeType.Contains(t, StringComparison.OrdinalIgnoreCase));

            return false;
        }

        /// <summary>
        /// Streams <paramref name="file"/> into memory and returns its Base64 string,
        /// reporting progress via <paramref name="progress"/>.
        /// </summary>
        private async Task<string> ConvertFileToBase64WithProgressAsync(IBrowserFile file, IProgress<int> progress)
        {
            const int bufferSize = 81920; // 80 KB

            long totalBytesRead = 0;
            long totalBytes = file.Size;

            using Stream fileStream = file.OpenReadStream(maxAllowedSize: 1024 * 1024 * 20);
            using MemoryStream memoryStream = new();

            var buffer = new byte[bufferSize];
            int bytesRead;

            while ((bytesRead = await fileStream.ReadAsync(buffer, 0, buffer.Length)) > 0)
            {
                await memoryStream.WriteAsync(buffer, 0, bytesRead);
                totalBytesRead += bytesRead;
                progress.Report((int)((double)totalBytesRead / totalBytes * 100));
            }

            return Convert.ToBase64String(memoryStream.ToArray());
        }

        /// <summary>
        /// Converts raw bytes to a Base64 string.
        /// </summary>
        private string GetImageBase64FromBytes(byte[] fileBytes) => Convert.ToBase64String(fileBytes);

        /// <summary>
        /// Returns a data URL for a Base64 PNG string, or a placeholder icon when empty.
        /// </summary>
        private string GetImageFromBase64(string filebase64)
            => string.IsNullOrEmpty(filebase64)
                ? AppStrings.MediaUploadIconPath
                : $"data:image/png;base64,{filebase64}";
    }
}
