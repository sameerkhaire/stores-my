using Common.Utility.Models;
using Microsoft.AspNetCore.Components;

namespace StoreUI.Pages.Pages.CommonComponents.ButtonLayout
{
    public partial class ButtonLayoutConfigImageLessViewComponent
    {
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
        private string GetFontSize()
        {
            return string.IsNullOrEmpty(Height) ? "14px" : $"{FontSize}";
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
            var inlineStyle = $"color: {textColor}; font-size: {GetFontSize()}; width: 110px; visibility: {visibilityCSSValue}; display: -webkit-box; -webkit-line-clamp: 2; -webkit-box-orient: vertical; overflow: hidden; text-overflow: ellipsis; word-break: break-word; overflow-wrap: break-word;";
            attributes["style"] = inlineStyle;

            return attributes;
        }
    }
}
