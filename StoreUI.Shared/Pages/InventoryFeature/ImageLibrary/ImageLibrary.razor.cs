using Microsoft.AspNetCore.Components;
using Microsoft.JSInterop;
using MudBlazor;
using StoreApi;
using StoreInterface.Models.Image;
using StoresUI.Shared.Resources;
using StoresUI.Shared.Utils;
using StoreUI.Pages.Pages.Base;
using StoreUI.Pages.Pages.CommonComponents;
using System.Collections.Concurrent;

namespace StoreUI.Pages.Pages.InventoryFeature.ImageLibrary
{
    public partial class ImageLibrary : AuthPageBase
    {
        /// <summary>JS runtime used for any JS interop needs.</summary>
        [Inject] IJSRuntime JSRuntime { get; set; } = default!;

        /// <summary>MudBlazor dialog service for confirmations and alerts.</summary>
        [Inject] IDialogService DialogService { get; set; } = default!;

        private int CurrentPage = 1;
        private int RowsPerPage = 20;
        private int NumberOfPages;
        private string SearchText = string.Empty;
        private bool IsShowLoader = true;
        private bool IsLoading = false;

        private List<ImageCardVM> Items = new();
        private int TotalCount = 0;

        private readonly HashSet<string> SelectedIds = new(StringComparer.Ordinal);

        private readonly ConcurrentDictionary<string, bool> EditingMap = new();

        /// <summary>Initializes the page after authentication and loads the first page of images.</summary>
        protected override async Task OnAuthenticatedInitializedAsync()
        {
            if (MainLayout != null)
                MainLayout.AppBarTitle = Strings.Settings;

            SetLoading(true);
            await InvokeAsync(StateHasChanged);
            await GetImagesList(1);
        }

        /// <summary>
        /// Retrieves a page of images from the API and updates pagination and selection state.
        /// </summary>
        /// <param name="page">The 1-based page to load.</param>
        private async Task GetImagesList(int page, bool isFromSearch = false)
        {
            try
            {
                if (!isFromSearch)
                {
                    SetLoading(true);
                }

                page = Math.Max(0, (page - 1) * RowsPerPage);

                var req = new ImageSearchRequest
                {
                    Offset = page,
                    Limit = RowsPerPage,
                    ReturnCount = true,
                    IncludeGlobal = true,
                    IncludeInactive = true,
                    Order = 1,
                    SearchBy = SearchText ?? string.Empty
                };

                var response = await TerminalData.DataApi.ImageSearch(req, true);

                if (response.IsSuccess)
                {
                    var baseUrl = TerminalData.DataApi.BaseUrl;
                    var list = (response.Data ?? new List<ImageInfoModel>())
                        .Where(x => !string.IsNullOrWhiteSpace(x.ImageId))
                        .Select(m => MapToVM(m, baseUrl))
                        .ToList();

                    Items = list;
                    TotalCount = response.TotalCount ?? 0;
                    NumberOfPages = Math.Max(1, (int)Math.Ceiling((double)TotalCount / RowsPerPage));
                    SelectedIds.Clear();

                    StateHasChanged();
                }
                else
                {
                    await ShowDialog("Error", response.Error?.Errors?.FirstOrDefault()?.Message ?? response.Error?.Message ?? "Unknown error", "Ok");
                }
            }
            catch (Exception ex)
            {
                Console.WriteLine(ex);
                await ShowDialog("Error", "Unexpected error loading images.", "Ok");
            }
            finally
            {
                SetLoading(false);
            }
        }

        /// <summary>
        /// Reloads the current page; if it becomes empty and not on page 1, navigates to the previous page and reloads.
        /// </summary>
        private async Task RefreshSamePageOrPreviousAsync()
        {
            await GetImagesList(CurrentPage);
            if (Items.Count == 0 && CurrentPage > 1)
            {
                CurrentPage -= 1;
                await GetImagesList(CurrentPage);
            }
        }

        /// <summary>
        /// Handles search text changes by resetting to page 1 and fetching results.
        /// </summary>
        /// <param name="searchText">The search query string.</param>
        private async Task OnSearchTextChanged(string searchText)
        {
            try
            {
                SearchText = searchText;
                CurrentPage = 1;
                IsShowLoader = false;
                await GetImagesList(CurrentPage,isFromSearch: true);
            }
            catch
            {
            }
            finally
            {
                IsShowLoader = true;
                await InvokeAsync(StateHasChanged);
            }
        }

        /// <summary>
        /// Handles pagination changes and fetches the newly selected page.
        /// </summary>
        /// <param name="i">The new 1-based page index.</param>
        private async void PageChanged(int i)
        {
            try
            {
                CurrentPage = i;
                await GetImagesList(CurrentPage);
            }
            catch (Exception ex)
            {
                Console.WriteLine(ex);
            }
            finally
            {
                await InvokeAsync(StateHasChanged);
            }
        }

        private int VisibleCount => Items.Count;
        private int SelectedCountOnPage => Items.Count(i => SelectedIds.Contains(i.ImageId));

        /// <summary>
        /// Gets the tri-state header checkbox value:
        /// <c>true</c> when all visible are selected, <c>false</c> when none, <c>null</c> for mixed.
        /// </summary>
        private bool? HeaderTriState =>
            VisibleCount == 0 ? false
            : SelectedCountOnPage == 0 ? false
            : SelectedCountOnPage == VisibleCount ? true
            : (bool?)null;

        /// <summary>
        /// Selects or clears all items on the current page based on the provided value.
        /// </summary>
        /// <param name="val">If <c>true</c> selects all; if <c>false</c> clears all; <c>null</c> treated as select all.</param>
        private void ToggleAllOnPage(bool? val)
        {
            var selectAll = val != false;
            if (selectAll)
                foreach (var it in Items) SelectedIds.Add(it.ImageId);
            else
                foreach (var it in Items) SelectedIds.Remove(it.ImageId);

            StateHasChanged();
        }

        /// <summary>
        /// Toggles selection for a single card.
        /// </summary>
        /// <param name="card">The card view model.</param>
        /// <param name="isChecked">New selection state.</param>
        private void ToggleCardSelection(ImageCardVM card, bool isChecked)
        {
            if (isChecked) SelectedIds.Add(card.ImageId);
            else SelectedIds.Remove(card.ImageId);
            StateHasChanged();
        }

        /// <summary>
        /// Saves inline edits for a card after client-side validation.
        /// </summary>
        /// <param name="card">The card being edited.</param>
        private async Task SaveCardAsync(ImageCardVM card)
        {
            if ((card.EditName?.Length ?? 0) is 0)
            {
                card.Errors.Name = Strings.PleaseEnterName;
                StateHasChanged();
                return;
            }
            if (card.EditTags.Any(t => t.Length > 25))
            {
                card.Errors.Tags = "Each tag must be 25 characters or fewer.";
                StateHasChanged();
                return;
            }

            try
            {
                card.Errors.Name = null;
                card.Errors.Tags = null;
                card.Errors.Api = null;
                card.IsSaving = true;

                var req = new ImageUpdateRequest
                {
                    ImageId = card.ImageId,
                    Name = card.EditName?.Trim() ?? string.Empty,
                    Keywords = JoinTags(card.EditTags),
                    Description = card.Description ?? string.Empty,
                    FileName = card.FileName ?? string.Empty
                };

                var result = await TerminalData.DataApi.ImageUpdate(req);
                if (result.IsSuccess && result.Data != null)
                {
                    var baseUrl = TerminalData.DataApi.BaseUrl;
                    var updated = MapToVM(result.Data, baseUrl);

                    card.Name = updated.Name;
                    card.KeywordsRaw = updated.KeywordsRaw;
                    card.Tags = updated.Tags;
                    card.EditName = updated.Name;
                    card.EditTags = updated.Tags;
                    card.IsEditing = false;
                }
                else
                {
                    card.Errors.Api = result.Error?.Errors?.FirstOrDefault()?.Message ?? result.Error?.Message ?? "Failed to save.";
                }
            }
            catch (Exception ex)
            {
                Console.WriteLine(ex);
                card.Errors.Api = "Unexpected error while saving.";
            }
            finally
            {
                card.IsSaving = false;
                StateHasChanged();
            }
        }

        /// <summary>
        /// Toggles the header tri-state checkbox: checks all when not fully checked; otherwise clears all.
        /// </summary>
        private void ToggleHeaderCheckbox()
        {
            var next = HeaderTriState != true;
            ToggleAllOnPage(next);
        }

        /// <summary>
        /// Shows a delete confirmation dialog.
        /// </summary>
        /// <param name="isDeletingSingleItem">Whether the dialog is for a single item delete.</param>
        /// <returns><c>true</c> if the user confirms; otherwise <c>false</c>.</returns>
        private async Task<bool> ShowDeleteItemDialog(bool isDeletingSingleItem)
        {
            var parameters = new DialogParameters<StoreGeneralDialog>
            {
                { dialog => dialog.ContentText, string.Format(Strings.DeleteItemDialogMsg, isDeletingSingleItem ? Strings.SingleImage : Strings.MultipleImages) },
                { dialog => dialog.PositiveBtnTxt, Strings.Delete },
                { dialog => dialog.NegativeBtnTxt, Strings.Cancel},
                { dialog => dialog.IsShowNegativeButton, true},
                { dialog => dialog.DialogTitle, string.Format(Strings.DeleteItemDialogTitle, isDeletingSingleItem ? Strings.Image : Strings.Images)},
                { dialog => dialog.VariantData, MudBlazor.Variant.Text}
            };

            var confirmationDialog = await DialogService.ShowAsync<StoreGeneralDialog>(null, parameters, StoreGeneralDialog.GetDialogOptions());
            var result = await confirmationDialog.Result;
            return result != null && !result.Canceled;
        }

        /// <summary>Cancels edit mode for a specific card and reverts editable fields.</summary>
        /// <param name="card">The card to cancel editing for.</param>
        private void CancelEdit(ImageCardVM card)
        {
            card.Errors.Name = null;
            card.Errors.Tags = null;
            card.Errors.Api = null;

            card.EditName = card.Name;
            card.EditTags = new List<string>(card.Tags);
            card.IsEditing = false;
            StateHasChanged();
        }

        /// <summary>Deletes a single image after user confirmation and refreshes pagination.</summary>
        /// <param name="card">The card to delete.</param>
        private async Task DeleteSingleAsync(ImageCardVM card)
        {
            var confirmed = await ConfirmDeleteAsync(1);
            if (!confirmed) return;

            SetLoading(true);
            await InvokeAsync(StateHasChanged);

            try
            {
                card.IsDeleting = true;

                var res = await TerminalData.DataApi.ImageDelete(new ImageIdRequest { ImageId = card.ImageId });
                if (res.IsSuccess)
                {
                    await RefreshSamePageOrPreviousAsync();
                    _ = ShowDialog(Strings.DeleteImage, Strings.ImageDeletedSuccess, Strings.Ok);
                }
                else
                {
                    await ShowDialog(Strings.DeleteImage, res.Error?.Message ?? "Failed to delete.", Strings.Ok);
                }
            }
            finally
            {
                card.IsDeleting = false;
                SetLoading(false);
                await InvokeAsync(StateHasChanged);
            }
        }

        /// <summary>
        /// Deletes all selected images on the current page after confirmation and refreshes pagination.
        /// </summary>
        private async Task DeleteSelectedAsync()
        {
            var count = SelectedIds.Count;
            if (count == 0) return;

            var confirmed = await ConfirmDeleteAsync(count);
            if (!confirmed) return;

            SetLoading(true);
            await InvokeAsync(StateHasChanged);

            var failures = new List<(string Name, string Message)>();
            var toDelete = Items.Where(i => SelectedIds.Contains(i.ImageId)).ToList();

            foreach (var card in toDelete)
            {
                try
                {
                    var res = await TerminalData.DataApi.ImageDelete(new ImageIdRequest { ImageId = card.ImageId });
                    if (!res.IsSuccess)
                    {
                        failures.Add((card.Name, res.Error?.Message ?? "Failed to delete."));
                    }
                }
                catch (Exception ex)
                {
                    failures.Add((card.Name, $"Exception: {ex.Message}"));
                }
            }

            SelectedIds.Clear();

            await RefreshSamePageOrPreviousAsync();

            SetLoading(false);
            await InvokeAsync(StateHasChanged);

            if (failures.Count == 0)
            {
               var resultMsg = count == 1
                       ? string.Format(Strings.ItemDeletedSuccessfully, count, Strings.Image.ToLower())
                       : string.Format(Strings.ItemsDeletedSuccessfully, count, Strings.Images.ToLower());
                var dailogTitle = count == 1 ? Strings.DeleteImage : Strings.DeleteImages;
                _ = ShowDialog(dailogTitle, resultMsg, Strings.Ok);
            }
            else
            {
                var lines = string.Join("\n", failures.Select(f => $"- {f.Name}: {f.Message}"));
                await ShowDialog("Some images couldn’t be deleted", lines, Strings.Ok);
            }
        }

        /// <summary>Returns the inverted value used by the search field to display its spinner.</summary>
        public bool GetIsShowLoader() => !IsShowLoader;

        /// <summary>Maps an API image model to the card view model.</summary>
        private static ImageCardVM MapToVM(ImageInfoModel m, string baseUrl) => new()
        {
            ImageId = m.ImageId,
            Name = m.Name ?? string.Empty,
            EditName = m.Name ?? string.Empty,
            KeywordsRaw = m.Keywords ?? string.Empty,
            Tags = ParseTags(m.Keywords),
            EditTags = ParseTags(m.Keywords),
            SizeBytes = m.Size,
            Width = m.Width,
            Height = m.Height,
            MimeType = m.MimeType,
            FileName = m.FileName,
            Description = m.Description,
            Url = Utilities.GenerateImageUrlfromId(baseUrl, m.ImageId)
        };

        /// <summary>Opens the upload dialog and refreshes the list when the dialog returns success.</summary>
        private async Task OpenUploadDialogAsync()
        {
            var parameters = new DialogParameters<UploadImagesDialog>();
            var options = new DialogOptions { CloseOnEscapeKey = true, MaxWidth = MaxWidth.Medium, FullWidth = false };

            var dlg = await DialogService.ShowAsync<UploadImagesDialog>(Strings.UploadImages, parameters, options);
            var result = await dlg.GetReturnValueAsync<bool?>();

            if (result == true)
            {
                CurrentPage = 1;

                SetLoading(true);
                await InvokeAsync(StateHasChanged);

                await GetImagesList(CurrentPage);
            }
        }


        /// <summary>Parses a comma-separated keywords string into a trimmed tag list.</summary>
        private static List<string> ParseTags(string? keywords)
            => (keywords ?? string.Empty)
               .Split(',', StringSplitOptions.RemoveEmptyEntries)
               .Select(t => t.Trim())
               .Where(t => !string.IsNullOrWhiteSpace(t))
               .ToList();

        /// <summary>Joins a list of tags into a comma-separated string.</summary>
        private static string JoinTags(List<string> tags)
            => string.Join(", ", tags.Select(t => t.Trim()).Where(t => !string.IsNullOrWhiteSpace(t)));

        /// <summary>Shows a confirm dialog for deleting one or more images.</summary>
        /// <param name="count">Number of images to be deleted.</param>
        private async Task<bool> ConfirmDeleteAsync(int count)
        {
            var result = await ShowDeleteItemDialog(count == 1);
            return result == true;
        }

        /// <summary>Displays a generic dialog with a single positive button.</summary>
        private async Task ShowDialog(string title, string message, string buttonText)
        {
            var p = new DialogParameters<StoreGeneralDialog>
            {
                { d => d.DialogTitle, title },
                { d => d.PositiveBtnTxt, buttonText },
                { d => d.ContentText, message },
                { d => d.VariantData, Variant.Text }
            };
            await DialogService.ShowAsync<StoreGeneralDialog>(null, p, StoreGeneralDialog.GetDialogOptions());
        }

        /// <summary>Sets the page overlay loading flag.</summary>
        private void SetLoading(bool isLoading) => IsLoading = isLoading;
    }

    /// <summary>View model for a single image card, including display and edit state.</summary>
    public class ImageCardVM
    {
        /// <summary>Unique image identifier.</summary>
        public string ImageId { get; set; } = string.Empty;

        /// <summary>Display name of the image.</summary>
        public string Name { get; set; } = string.Empty;

        /// <summary>Raw keywords string as returned by the API.</summary>
        public string KeywordsRaw { get; set; } = string.Empty;

        /// <summary>Current tag list shown in read mode.</summary>
        public List<string> Tags { get; set; } = new();

        /// <summary>File size in bytes.</summary>
        public int SizeBytes { get; set; }

        /// <summary>Pixel width of the image.</summary>
        public int Width { get; set; }

        /// <summary>Pixel height of the image.</summary>
        public int Height { get; set; }

        /// <summary>MIME type of the image (e.g., image/jpeg).</summary>
        public string MimeType { get; set; } = "image/jpeg";

        /// <summary>Original file name, if available.</summary>
        public string? FileName { get; set; }

        /// <summary>Optional description.</summary>
        public string? Description { get; set; }

        /// <summary>Resolved URL for the image thumbnail/content.</summary>
        public string Url { get; set; } = string.Empty;

        /// <summary>True when the card is in edit mode.</summary>
        public bool IsEditing { get; set; }

        /// <summary>True while a save operation is in progress.</summary>
        public bool IsSaving { get; set; }

        /// <summary>True while a delete operation is in progress.</summary>
        public bool IsDeleting { get; set; }

        /// <summary>Edit buffer for the image name.</summary>
        public string EditName { get; set; } = string.Empty;

        /// <summary>Edit buffer for the image tags.</summary>
        public List<string> EditTags { get; set; } = new();

        /// <summary>Validation and API error messages for the card.</summary>
        public CardErrors Errors { get; } = new();
    }

    /// <summary>Container for validation and API error messages related to a card.</summary>
    public class CardErrors
    {
        /// <summary>Error related to the image name field.</summary>
        public string? Name { get; set; }

        /// <summary>Error related to the tags field.</summary>
        public string? Tags { get; set; }

        /// <summary>General API error that occurred during an operation.</summary>
        public string? Api { get; set; }
    }
}
