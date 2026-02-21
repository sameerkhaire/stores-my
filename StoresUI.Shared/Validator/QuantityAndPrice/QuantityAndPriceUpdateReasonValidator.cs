using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;
using Common.Utility.Models.Inventory.Item;
using FluentValidation;
using StoreInterface.Models.Item;
using StoresUI.Shared.Resources;

namespace StoresUI.Shared.Validator.QuantityAndPrice
{
    public class QuantityAndPriceUpdateReasonValidator : AbstractValidator<ItemInfo>
    {
        public QuantityAndPriceUpdateReasonValidator()
        {
            RuleFor(x => x.Reason)
                .NotNull()
                .NotEmpty()
                .WithMessage(Strings.PleaseEnterAReason);

            RuleFor(x => x.Price)
                .LessThanOrEqualTo(99999.99m)
                .WithMessage(x => x.ItemId);

            RuleForEach(x => x.ItemAttributes)
                .ChildRules(attr =>
                {
                    attr.RuleFor(a => a.Price)
                        .LessThanOrEqualTo(99999.99m)
                        .WithMessage(x => x.ItemId);
                });
        }
    }
}
