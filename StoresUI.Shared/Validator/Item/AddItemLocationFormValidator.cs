using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;
using Common.Utility.Models.Inventory.Item;
using FluentValidation;
using StoreInterface.Models.Item;
using StoresUI.Shared.Resources;

namespace StoresUI.Shared.Validator.Item
{
    public class AddItemLocationFormValidator : AbstractValidator<ItemLocation>
    {
        public AddItemLocationFormValidator()
        {
            RuleFor(x => x.Name)
                .NotNull()
                .NotEmpty()
                .WithMessage(string.Format(Strings.PleaseSelect, Strings.Location));

            RuleFor(x => x.Price)
                .NotNull()
                .WithMessage(string.Format(Strings.PleaseEnter, Strings.Price));

            RuleFor(x => x.Price)
                .LessThanOrEqualTo(99999.99m)
                .When(x => x.Price != null)
                .WithMessage(Strings.PriceRangeValidationMessage);

            RuleFor(x => x.Quantity)
                .NotNull()
                .WithMessage(string.Format(Strings.PleaseEnter, Strings.TotalQuantity));
        }
    }
}
