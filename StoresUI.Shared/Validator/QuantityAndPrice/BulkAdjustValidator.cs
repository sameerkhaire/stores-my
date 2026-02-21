using Common.Utility.Models.Inventory.Item;
using Common.Utility.Models.Settings.ManageQuantityAndPrice;
using FluentValidation;
using StoresUI.Shared.Resources;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace StoresUI.Shared.Validator.QuantityAndPrice
{
    public class BulkAdjustValidator : AbstractValidator<BulkAdjustData>
    {
        public BulkAdjustValidator()
        {
            RuleFor(x => x.Price)
                .Must(x => x == null || (x >= -99999.99m && x <= 99999.99m))
                .WithMessage(Strings.PriceRangeWithNegativeValidationMessage);
        }
    }
}
