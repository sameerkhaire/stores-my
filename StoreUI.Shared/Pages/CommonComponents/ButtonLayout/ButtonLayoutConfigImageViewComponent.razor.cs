using Common.Utility.Models;
using Common.Utility.Models.Configs;
using Microsoft.AspNetCore.Components;
using StoreApi;
using Microsoft.Extensions.Options;
using Nextended.Core.Extensions;
using StoresUI.Shared.Utils;

namespace StoreUI.Pages.Pages.CommonComponents.ButtonLayout
{
    public partial class ButtonLayoutConfigImageViewComponent
    {

        [Inject] IOptions<ApiSettings>? ApiSettings { get; set; }

        [Parameter]
        public ButtonConfigModel ButtonGridDetailObj { get; set; } = new();
        [Parameter]
        public string ItemName { get; set; } = string.Empty;
        [Parameter]
        public string Price { get; set; } = string.Empty;
        [Parameter]
        public bool IsShowOverlayOnSelection { get; set; } = false;

        [Parameter]
        public string Height { get; set; }
        [Parameter]
        public string FontSize { get; set; }

        [Parameter] public EventCallback<ButtonConfigModel> OnAddClick { get; set; }
        [Parameter] public EventCallback<ButtonConfigModel> OnAdditionalInfoClick { get; set; }
        [Parameter]
        public bool IsItemLoading { get; set; } = false;

        [Parameter]
        public bool IsItemOutOfStock { get; set; } = false;

        [Parameter]
        public bool IsItemInactive { get; set; } = false;
        private string GetHeight()
        {
            if (string.IsNullOrEmpty(Height))
                return "120px";
            else
            {
                return Height switch
                {
                    "TrueFit" => "152px",
                    _ => "100%"
                };
            }
            
        }

        private string BackgroundStyle => $"background-image: url('{CurrentImageUrl}');";
        private string CurrentImageUrl = string.Empty;

        private bool _isLoading;

        /// <summary>
        /// Indicates whether the page is currently loading data or performing operations.
        /// Setting this value triggers a Loader into UI.
        /// </summary>
        protected bool IsLoading
        {
            get => _isLoading;
            set
            {
                _isLoading = value;
                _ = InvokeAsync(StateHasChanged);
            }
        }

        private bool _isPlaceHolderNeedsToShow;

        /// <summary>
        /// Indicates whether the page is currently loading data or performing operations.
        /// Setting this value triggers a Loader into UI.
        /// </summary>
        protected bool IsPlaceHolderNeedsToShow
        {
            get => _isPlaceHolderNeedsToShow;
            set
            {
                _isPlaceHolderNeedsToShow = value;
                _ = InvokeAsync(StateHasChanged);
            }
        }

        private void OnImageLoaded()
        {
            IsLoading = false;
        }

        private void OnImageError()
        {
            IsPlaceHolderNeedsToShow = true;
            IsLoading = false;
        }

        protected override async Task OnInitializedAsync()
        {
            if (ButtonGridDetailObj.ImageId.IsNullOrEmpty())
            {
                IsLoading = false;
                IsPlaceHolderNeedsToShow = true;
            } else
            {
                var baseUrl = TerminalData.DataApi.BaseUrl;
                IsLoading = true;
                CurrentImageUrl = Utilities.GenerateImageUrlfromId(baseUrl, ButtonGridDetailObj.ImageId);
            }
            
            await base.OnInitializedAsync();
        }

        private void OnAddButtonClick(ButtonConfigModel data)
        {
            //Item Id should be passed here
            OnAddClick.InvokeAsync(data);
        }

        private void OnAdditionalInfoButtonClick(ButtonConfigModel data)
        {
            //Item Id should be passed here
            OnAdditionalInfoClick.InvokeAsync(data);
        }

        private string GetFontSize()
        {
            return string.IsNullOrEmpty(Height) ? "14px" : $"{FontSize}";
        }
        /// <summary>
        /// This method is bound to provide the dynamic style where style data is dependent on model.
        /// 
        /// This function generates style tag along with the dynamic values.
        /// </summary>
        /// 
        /// <param name="textColor">
        /// This param will be passed from the razor component. 
        /// 
        /// This will be the string format hex color code.
        /// </param>
        /// 
        /// <returns>
        /// This method returns the dictionary of string and object, 
        /// 
        /// Here string is the tag and object could be anything which needs to be defined dynamically 
        /// in tag.
        /// </returns>
        private Dictionary<string, object> GetMudTextStyleDynamically(string textColor, bool isTextComponentVisible)
        {
            var attributes = new Dictionary<string, object>();
            var visibilityCSSValue = isTextComponentVisible ? "visible" : "hidden";
            // Conditionally add inline style if needed
            var inlineStyle = $"color: {textColor}; font-size: {GetFontSize()}; width: 100%; visibility: {visibilityCSSValue}; display: -webkit-box; -webkit-line-clamp: 1; -webkit-box-orient: vertical; overflow: hidden; text-overflow: ellipsis; word-break: break-word; overflow-wrap: break-word;";
            attributes["style"] = inlineStyle;

            return attributes;
        }
    }
}
