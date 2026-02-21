using Common.Utility.Models.ScreenLayoutModels;
using Microsoft.AspNetCore.Components;
using Microsoft.AspNetCore.Components.Forms;
using MudBlazor;
using Nextended.Core.Extensions;
using StoresUI.Shared.Resources;
using StoresUI.Shared.Utils;
using System;
using System.Collections.Generic;
using System.ComponentModel.DataAnnotations;
using System.Globalization;
using System.Linq;
using System.Runtime.CompilerServices;
using System.Text;
using System.Threading.Tasks;

namespace StoreUI.Pages.Pages.CommonComponents.Inventory
{
    public partial class FileUploadComponent
    {
        /// <summary>
        /// This param indicates the limit till the files can be uploaded.
        /// 
        /// This param is also will be used in to indicate the count validation.
        /// </summary>
        [Parameter]
        public int FileUploadLimit { get; set; } = 1;

        /// <summary>
        /// This param contains the list of already uploaded images.
        /// 
        /// This is helpful for the edit flow where already uploaded images needed to be shown
        /// to the component.
        /// </summary>
        private List<FileUpload>? preUploadedFileList = new List<FileUpload>();
        [Parameter]
        public List<FileUpload> PreUploadedFileList
        {   
            get 
            {
                return preUploadedFileList;
            }
            set 
            {
                preUploadedFileList = value.Clone();
                UploadedFileList = preUploadedFileList.Clone();
                progress = 100;
                InvokeAsync(StateHasChanged);
            } 
        }

        /// <summary>
        /// This param indicates the extensions allowed to upload in the component.
        /// 
        /// This param is bound with the UI in the upload file section.
        /// </summary>
        [Parameter]
        public string AcceptedExtensions { get; set; } = string.Empty;

        /// <summary>
        /// This param is the callback which will be called upon uploading any file/files
        /// 
        /// After upload through this call back list of uploaded files will be provided.
        /// </summary>
        [Parameter, Required]
        public EventCallback<List<FileUpload>> OnInputFileChanges { get; set; }

        /// <summary>
        /// This param is the callback which will be called upon removing any file/files
        /// 
        /// After removing files, through this call back list of remaining files will be provided.
        /// </summary>
        [Parameter, Required]
        public EventCallback<(List<FileUpload>, string deletedImageId)> OnUploadedFileRemove { get; set; }

        /// <summary>
        /// This param will contain the text which will be represent on the component.
        /// 
        /// i.e. Chosse items Upto 5 items...
        /// </summary>
        [Parameter, Required]
        public string UploadSectionInfoText { get; set; } = string.Empty;

        /// <summary>
        /// This param cotains the listing of the uploaded files,
        /// 
        /// this param is used to track the files in internal component, also required to 
        /// handle the progress for edit flow.
        /// </summary>
        private List<FileUpload> UploadedFileList = new List<FileUpload>();

        /// <summary>
        /// This param is bound in the UI for the validation message.
        /// 
        /// This param is being updated with various types of message.
        /// </summary>
        private string ImageUploadFieldValidationMsg = string.Empty;

        /// <summary>
        /// 
        /// This param is used to launch the system file picker window based on 
        /// the plateform.
        /// 
        /// </summary>
        private MudFileUpload<IReadOnlyList<IBrowserFile>>? _fileUpload;

        /// <summary>
        /// 
        /// This param contains the default css classes, however this param 
        /// will be modified based on the events of drag. which would make 
        /// user see the drop area highlighted when dragged file and hover 
        /// over the area.
        /// 
        /// </summary>
        private string _dragClass = DefaultDragClass;

        /// <summary>
        /// 
        /// This param contains the progress of file conversion which got 
        /// selected. 
        /// 
        /// This param is bound with the UI for data representation. This
        /// Param will be updated based on the User selection.
        /// 
        /// </summary>
        private int progress = 0;

        /// <summary>
        /// 
        /// This param contains the selected file from the file picker window.
        /// 
        /// This param also is responsible for image conversion to base 64 and 
        /// obtaining other valueable info such as filename, MIME type, size etc.
        /// 
        /// Upon clearning the image with delete icon, this param will be set 
        /// to null again.
        /// 
        /// </summary>
        IReadOnlyList<IBrowserFile>? UploadedFile = null;

        /// <summary>
        /// 
        /// This param is for Media upload type dialog.
        /// 
        /// It contains the binding with validation for the selected non image file.
        /// 
        /// This param is bound with the UI for data representation. This
        /// Param will be updated based on the User selection. however, 
        /// data will be bound and sent to parent screen upon saving.
        /// 
        /// </summary>
        private bool isInvalidFileTypeUploaded = false;
        public bool IsInvalidFileUploaded
        {
            get
            {
                return isInvalidFileTypeUploaded;
            }
            set
            {
                isInvalidFileTypeUploaded = value;
            }
        }

        /// <summary>
        /// This param is used to show the progress indicator while
        /// the image is processed and loaded.
        /// </summary>
        private bool _isLoading;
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
        /// 
        /// This param is containing the default style for the image upload
        /// section. which would render the view as dotted border layout.
        /// 
        /// </summary>
        private const string DefaultDragClass = "relative rounded-lg border-4 border-dashed pa-4 mud-width-full mud-height-full";

        /// <summary>
        /// 
        /// This method will be setting the task as complete upon successful
        /// selection of image and clearing the css class to default style.
        /// 
        /// </summary>
        private async Task ClearAsync()
        {
            await (_fileUpload?.ClearAsync() ?? Task.CompletedTask);
            ClearDragClass();
        }

        /// <summary>
        /// 
        /// This function will reset the css class to its default value and update the
        /// param bound in the UI, it will show initial style of drop area.
        /// 
        /// </summary>
        private void ClearDragClass()
            => _dragClass = DefaultDragClass;

        /// <summary>
        /// 
        /// This method will set the additional css class to the string and will
        /// update the param used in UI. to indicate the highlighter upon dragging
        /// of file in area.
        /// 
        /// </summary>
        private void SetDragClass()
            => _dragClass = $"{DefaultDragClass} mud-border-secondary";

        /// <summary>
        /// 
        /// This method will be called immediatly upon selecting the file from
        /// the picker or being dragged and drop in area.
        /// 
        /// This method will be obtaining the IBrowserFile and its related 
        /// information such as name, size, MIME type, base 64 etc.
        /// 
        /// Also, there will be validation at this point as this method is 
        /// starting point of process for any selected file in the area.
        /// 
        /// </summary>
        private async void OnInputFileChanged(InputFileChangeEventArgs e)
        {
            IsLoading = true;
            ClearDragClass();
            var files = e.GetMultipleFiles();
            List<FileUpload> filesList = new List<FileUpload>();
            var IsLimitReached = (UploadedFileList.Count + files.Count) > FileUploadLimit;
            string imageBase64 = string.Empty;
            string imageFileSize = string.Empty;
            string imageFileName = string.Empty;
            string imageFileMIMEType = string.Empty;
            if (!IsLimitReached)
            {
                bool isAllFilesAreValidForUpload = true;

                UploadedFile = files;

                foreach (var file in UploadedFile)
                {
                    imageFileSize = GetImageFileSize(file);
                    imageFileName = file.Name;
                    imageFileMIMEType = file.ContentType;

                    if (!IsInvalidFileUploaded)
                    {
                        imageBase64 = await GetBase64FromIBrowserFile(file);
                        var fileItem = new FileUpload()
                        {
                            Id = string.Empty,
                            FileName = file.Name,
                            FileBase64 = imageBase64,
                            FileMIMEType = file.ContentType,
                            FileSize = imageFileSize,
                            Progress = 100,
                            fileBytes = await GetFileBytes(file),
                            FileUrl = string.Empty,
                        };
                        UploadedFileList.Add(fileItem);
                    }
                    else
                    {
                        isAllFilesAreValidForUpload = false;
                    }
                }
                if (!isAllFilesAreValidForUpload)
                {
                    IsInvalidFileUploaded = true;
                    ImageUploadFieldValidationMsg = Strings.ImageUploadValidation;
                }
            }
            else
            {
                IsInvalidFileUploaded = true;
                ImageUploadFieldValidationMsg = string.Format(CultureInfo.InvariantCulture, Strings.ImageUploadCountValidation, FileUploadLimit);
            }
            await OnInputFileChanges.InvokeAsync(UploadedFileList);
            IsLoading = false;
            await InvokeAsync(StateHasChanged);
        }

        /// <summary>
        /// This method will fetch the IBrowserFile bytes from the file.
        /// 
        /// This byte[] will be stored in instance and passed through the
        /// respective bound model.
        /// </summary>
        /// 
        /// <param name="file">
        /// This param contains the IbrowserFile which is selected by the user.
        /// </param>
        /// 
        /// <returns>
        /// Returns the actual file in byte[] format.
        /// </returns>
        private async Task<byte[]> GetFileBytes(IBrowserFile file)
        {
            const long MaxAllowedSize = 1024 * 1024 * 20; 
            if (file.Size > MaxAllowedSize)
            {
                throw new IOException($"Supplied file with size {file.Size} bytes exceeds the maximum of {MaxAllowedSize} bytes.");
            }

            byte[] fileBytes = Array.Empty<byte>();
            using var memoryStream = new MemoryStream();
            await file.OpenReadStream(MaxAllowedSize).CopyToAsync(memoryStream);
            fileBytes = memoryStream.ToArray();
            memoryStream.Close();
            return fileBytes;
        }

        /// <summary>
        /// 
        /// This method is responsible for obtaining the size of 
        /// selected file.
        /// 
        /// Size will be calculated through the bytes and figured 
        /// through the division of 1024.
        /// 
        /// </summary>
        /// <param name="file"></param>
        /// <returns></returns>
        private string GetImageFileSize(IBrowserFile file)
        {
            double fileSize = file.Size;
            string[] sizeUnits = { "bytes", "KB", "MB", "GB", "TB" };
            int unitIndex = 0;
            while (fileSize >= 1024 && unitIndex < sizeUnits.Length - 1)
            {
                fileSize /= 1024;
                unitIndex++;
            }
            IsInvalidFileUploaded = !IsUploadedFileValid(unitIndex, file);
            ImageUploadFieldValidationMsg = IsInvalidFileUploaded ? Strings.ImageUploadValidation : string.Empty;
            return $"{fileSize:F2} {sizeUnits[unitIndex]}";
        }

        /// <summary>
        /// 
        /// This method observes the updates in the progress and obtain the 
        /// bsae 64 obtained from conversion method
        /// 
        /// </summary>
        /// 
        /// <param name="file">
        /// Here, file is the IBrowserFile chosen by the user from system through file
        /// picker
        /// </param>
        /// 
        /// <returns>
        /// This method returns the base 64 of any image as string.
        /// </returns>
        private async Task<string> GetBase64FromIBrowserFile(IBrowserFile file)
        {
            var progressData = new Progress<int>(percent =>
            {
                Console.WriteLine($"Progress: {percent}%");
                progress = percent;
                InvokeAsync(StateHasChanged);
            });
            string base64String = await ConvertFileToBase64WithProgressAsync(file, progressData);
            Console.WriteLine("Base 64 : " + base64String);
            return base64String;
        }

        /// <summary>
        /// Here the uploaded image is being cleared.
        /// </summary>
        private void ClearUploadedImage(FileUpload file)
        {
            UploadedFileList.Remove(file);
            OnUploadedFileRemove.InvokeAsync((UploadedFileList, file.Id));
            InvokeAsync(StateHasChanged);
        }

        /// <summary>
        /// 
        /// Below method returns the bool value which indicates whether this
        /// file is within the certain size and of particular type.
        /// 
        /// Currently supported is only png, jpg, jpeg and size limit is 1.5mb
        /// 
        /// Add the supported type in future in the array to fill in the type
        /// of validation for file.
        /// 
        /// </summary>
        /// 
        /// <param name="unitIndex">
        /// This value indicates whether value is in bytes, kb, or mb
        /// </param>
        /// 
        /// <param name="file">
        /// This param contains the selected file.
        /// </param>
        /// 
        /// <returns>
        /// this will return
        /// true : if uploaded file is valid
        /// false: if uploaded file is not valid.
        /// </returns>
        private bool IsUploadedFileValid(int unitIndex, IBrowserFile file)
        {
            string[] supportedTypes = { "png", "jpeg", "jpg" };
            var mimeType = file.ContentType;
            if (unitIndex <= 2)
            {
                if (file.Size <= AppConstants.MaxFileSizeForUploadOperation)
                {
                    foreach (var type in supportedTypes)
                    {
                        if (mimeType.Contains(type))
                        {
                            return true;
                        }
                    }
                }
            }
            return false;
        }

        /// <summary>
        /// 
        /// This method is responsible for conversion of selected file.
        /// 
        /// This method is being called from the starting point of file selection post 
        /// successful validation.
        /// 
        /// Here, Image is being converted to base 64. This method takes the time to 
        /// fully forge the base 64 of any selected image. Hence, Progress variable is
        /// handled through here.
        /// 
        /// This method will also update the progress of file conversion to base 64.
        /// 
        /// </summary>
        /// 
        /// <param name="file">
        /// 
        /// Here, file is the IBrowserFile chosen by the user from system through file
        /// picker
        /// 
        /// </param>
        /// 
        /// <param name="progress">
        /// 
        /// Here, progress and observable progress to constantly update the live progress
        /// of the file conversion.
        /// 
        /// </param>
        /// 
        /// <returns>
        /// 
        /// This method returns the base 64 of any image as string.
        /// 
        /// </returns>
        private async Task<string> ConvertFileToBase64WithProgressAsync(IBrowserFile file, IProgress<int> progress)
        {
            const int bufferSize = 81920; // 80 KB chunk size
            byte[] buffer = new byte[bufferSize];
            long totalBytesRead = 0;
            long totalBytes = file.Size;
            string base64String = string.Empty;

            using Stream fileStream = file.OpenReadStream(maxAllowedSize: 1024 * 1024 * 20);
            using MemoryStream memoryStream = new MemoryStream();
            int bytesRead;
            while ((bytesRead = await fileStream.ReadAsync(buffer, 0, buffer.Length)) > 0)
            {
                await memoryStream.WriteAsync(buffer, 0, bytesRead);
                totalBytesRead += bytesRead;
                int progressPercentage = (int)((double)totalBytesRead / totalBytes * 100);
                progress.Report(progressPercentage);
            }
            byte[] fileBytes = memoryStream.ToArray();
            base64String = Convert.ToBase64String(fileBytes);

            return base64String;
        }

        /// <summary>
        /// This method will convert the provided byte array to 
        /// base 64 string.
        /// </summary>
        /// 
        /// <param name="fileBytes">
        /// This param contains file Bytes which are either 
        /// provided from outside or  being fethed from the file 
        /// picker.
        /// </param>
        /// 
        /// <returns>
        /// This method' response string contains the base 64 string 
        /// of the file bytes.
        /// </returns>
        private string GetImageBase64FromBytes(byte[] fileBytes) => Convert.ToBase64String(fileBytes);

        /// <summary>
        /// This method will show the image preview which is in base 64 format.
        /// </summary>
        /// <returns></returns>
        private string GetImageFromBase64(string filebase64)
        {
            if (filebase64.Equals(string.Empty))
            {
                return AppStrings.MediaUploadIconPath;
            }
            else
            {
                return $"data:image/png;base64,{filebase64}";
            }
        }
    }
}
