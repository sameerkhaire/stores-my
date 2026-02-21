using Common.Utility.Models.SessionStorage;
using Microsoft.AspNetCore.Components;
using Microsoft.JSInterop;
using StoreApi;
using StoreInterface.Models.Image;
using StoreUI.Pages.Interfaces;
using System.Buffers.Text;
using System.ComponentModel.DataAnnotations;
using System.Text;

namespace StoreUI.Pages.Pages.CommonComponents.DashboardLayout
{
    public partial class TextWidgetComponent : BaseWidgetComponent
    {
        
        /// <summary>
        /// This param is referenced in the UI.
        /// </summary>
        private ElementReference contentHtml;

        /// <summary>
        /// This param is assigned to the ID of the div.
        /// 
        /// kept this id to be changing as one screen might contain multiple
        /// of this widget, hence to differentiate each component.
        /// </summary>
        private string DivId { get; set; } = "contentDiv_" + Guid.NewGuid().ToString();

        [Inject] IJSRuntime? JS { get; set; }
        [Inject] public IAppStorageService? SessionStorageService { get; set; }

        /// <summary>
        /// This parameter contains the dashboard layout id which is associated with [ScreenLayoutDetailsModel]
        /// </summary>
        [Parameter, Required]
        public string DashboardLayoutIdWithDeviceType { get; set; } = string.Empty;

        public string WidgetText { get; set; } = string.Empty;

        public string OldWidgetTextBase64 { get; set; } = string.Empty;

        protected override async Task OnInitializedAsync()
        {
            await LoadTextAsync();
            _ = base.OnInitializedAsync();
        }

        protected override async Task OnParametersSetAsync()
        {
            if (string.IsNullOrEmpty(WidgetText) || OldWidgetTextBase64 != ScreenLayoutData.TextObj)
            {
                await LoadTextAsync();
            }
            _ = base.OnParametersSetAsync();
        }

        /// <summary>
        /// This method will be called when UI rendering is completed.
        /// </summary>
        /// <param name="firstRender"></param>
        /// <returns></returns>
        protected override async Task OnAfterRenderAsync(bool firstRender)
        {
            if (WidgetText != null && JS !=null) 
            {
                await JS.InvokeVoidAsync("setInnerHTML", DivId, WidgetText);
            }
            await base.OnAfterRenderAsync(firstRender);
        }

        /// <summary>
        /// This method used for set width dynamic.
        /// </summary>
        /// <returns></returns>
        private string GetWidgetWidth()
        {
            return "width: 100%; height: 100%;";
        }

        /// <summary>
        /// Loads and decodes the widget's text content from session storage or the screen layout data.
        /// If found, decodes the Base64-encoded text to plain text and updates the component state.
        /// </summary>
        private async Task LoadTextAsync()
        {
            var base64EncodedText = ScreenLayoutData.TextObj;
            try
            {
                if (string.IsNullOrEmpty(base64EncodedText))
                    return;

                // Try to get the Base64 text from session storage
                var cacheKey = $"{DashboardLayoutIdWithDeviceType}-{ScreenLayoutData.Identifier}";
                var textBase64 = await SessionStorageService!.GetItemAsync<string>(cacheKey);

                // Fallback to the model's value if not found in storage
                var encodedText = !string.IsNullOrEmpty(textBase64) ? textBase64 : base64EncodedText;

                if (!string.IsNullOrEmpty(encodedText))
                {
                    ScreenLayoutData.TextObj = encodedText;
                    WidgetText = Encoding.UTF8.GetString(Convert.FromBase64String(encodedText));
                }
                else
                {
                    WidgetText = string.Empty;
                }
            }
            catch (Exception ex)
            {
                Console.WriteLine($"Error loading widget text: {ex.Message}");
                WidgetText = string.Empty;
            }
            finally
            {
                await InvokeAsync(StateHasChanged);
                OldWidgetTextBase64 = base64EncodedText ?? string.Empty;
            }
        }
    }
}
