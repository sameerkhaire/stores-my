using StoreInterface.Models.Common;
using StoreInterface.Models.Discount;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace Common.Utility.Models.Discounts
{
    public class EditablePromocodeModel
    {
        public DiscountCodeValueModel Promocode { get; set; } = new DiscountCodeValueModel();

        public bool IsInEditMode { get; set; } = false;
        public bool IsPromocodeError { get; set; } = false;
        public bool IsUsageLimitError { get; set; } = false;
        public bool IsRedemptionError { get; set; } = false;

        public void ToggleEditMode()
        {
            IsInEditMode = !IsInEditMode;
        }
    }
}
