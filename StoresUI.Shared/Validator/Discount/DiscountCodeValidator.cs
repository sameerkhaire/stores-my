using EmbeddedApiInterface.Requests;
using EmbeddedApiInterface.Resources;
using FluentValidation;
using StoreInterface.Models.Discount;
using StoreInterface.Resource;
using StoresUI.Shared.Resources;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace StoresUI.Shared.Validator.Discount
{
    public class DiscountCodeRequestValidator : StandardRequestValidator<DiscountCodeRequest>
    {
        /// <summary>
        /// 
        /// </summary>
        public DiscountCodeRequestValidator() : base()
        {
            RuleFor(x => x.Code)
                .NotEmpty().WithMessage(_ => string.Format(Strings.PleaseEnter, Strings.PromoCode))
                .MaximumLength(26).WithMessage(_ => Strings.PromocodeTooLong)
                .Matches("^[A-Za-z0-9_-]+$").WithMessage(_ => GetText.DiscountCodeInvalid);
        }
    }
}
