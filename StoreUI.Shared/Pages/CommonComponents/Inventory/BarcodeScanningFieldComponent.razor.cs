using Microsoft.AspNetCore.Components;
using MudBlazor.Utilities;
using Nextended.Core.Extensions;
using QRCoder;
using StoresUI.Shared;
using StoresUI.Shared.Resources;
using System;
using System.Collections.Generic;
using System.ComponentModel.DataAnnotations;
using System.Linq;
using System.Text;
using System.Text.RegularExpressions;
using System.Threading.Tasks;

namespace StoreUI.Pages.Pages.CommonComponents.Inventory
{
    public partial class BarcodeScanningFieldComponent
    {
        /// <summary>
        /// This will disable the Barcode TextField when set to true.
        /// </summary>
        [Parameter]
        public bool Disable { get; set; } = false;

        /// <summary>
        /// This will be used to add any custom class to the BarcodeScanningFieldComponent.
        /// </summary>
        [Parameter]
        public string Class { get; set; } = string.Empty;

        /// <summary>
        /// This param is bound with the @bind-value property.
        /// 
        /// This param will contain the latest text entered by the user.
        /// </summary>
        private string barcodeData = string.Empty;
        [Parameter, Required]
        public string BarcodeData
        {
            get => barcodeData;
            set
            {
                if (barcodeData != value)
                {
                    barcodeData = value;
                    BarcodeDataChanged.InvokeAsync(value);
                }
            }
        }

        /// <summary>
        /// This is the callback invoked for data changes in the Barcode field.
        /// </summary>
        [Parameter]
        public EventCallback<string> BarcodeDataChanged { get; set; }

        /// <summary>
        /// This is a callback used to add the implementation of any kind upon click
        /// of the Scan button.
        /// </summary>
        [Parameter]
        public EventCallback OnClickOfScan { get; set; }

        /// <summary>
        /// This is a callback used to add the implementation of any kind upon click
        /// of the Generate button.
        /// </summary>
        [Parameter]
        public EventCallback OnClickOfGenerate { get; set; }

        /// <summary>
        /// This is a callback used to be called when clear text button is clicked.
        /// </summary>
        [Parameter]
        public EventCallback OnClickOfClearButton { get; set; }

        /// <summary>
        /// This param is bound with the Barcode text field and will
        /// trigger to true in case of any invalid characters.
        /// </summary>
        [Parameter]
        public bool IsErrorForProperBarcode { get; set; }

        /// <summary>
        /// this param is used for showing the error message on the field 
        /// </summary>
        [Parameter]
        public string IsErrorForProperBarcodeMsg { get; set; }

        /// <summary>
        /// this param is used for marking the field as read only
        /// </summary>
        [Parameter]
        public bool IsBarcodeInputReadOnly { get; set; } = false;

        private string Font14Weight100 { get; set; } = string.Empty;

        /// <summary>
        /// This method is bound with the onclick of Scan button.
        /// 
        /// Upon click of the scan button this method will invoke the implementations
        /// provided from calling component.
        /// </summary>
        private void ScanButtonClick()
        {
            OnClickOfScan.InvokeAsync();
        }

        protected override void OnAfterRender(bool firstRender)
        {
            base.OnAfterRender(firstRender);
        }

        /// <summary>
        /// This method is bound with the onclick of Generate button.
        ///
        /// Upon click of the Generate button this method will invoke the implementations
        /// provided from calling component.
        /// </summary>
        private void GenerateButtonClick()
        {
            OnClickOfGenerate.InvokeAsync();
        }

        private void OnClickOfClear()
        {
            OnClickOfClearButton.InvokeAsync();
        }

        private string GetTextStyleForTextField()
        {
            if (IsBarcodeInputReadOnly)
            {
                return $"color: {AppColors.DisabledTextColor}";
            }
            else
            {
                return $"color: {AppColors.PrimaryGray}";
            }
        }

        private string GetFont14WeightClass()
        {
            if (string.IsNullOrEmpty(Font14Weight100)) { 
              Font14Weight100 = new CssBuilder().AddClass("font-14-weight-400", true).AddClass(Class, Disable).Build();
            }
            return Font14Weight100;
        }

        private string GetClearIconForField()
        {
            if (IsBarcodeInputReadOnly && !Disable)
            {
                return AppStrings.DeleteBlackIcon;
            }
            else
            {
                return string.Empty;
            }
        }
    }
}
