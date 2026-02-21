using FluentValidation;
using StoreInterface.Models.Item;
using StoresUI.Shared.Resources;

namespace StoresUI.Shared.Validator.Item
{
    public class ModifierOptionValidator : AbstractValidator<ModifierOptionModel>
    {
        public ModifierOptionValidator()
        {
            RuleFor(x => x.Name)
                .NotNull()
                .NotEmpty()
                .WithMessage(string.Format(Strings.PleaseEnter, Strings.OptionLabel));

            RuleFor(x => x.Name)
                .MaximumLength(50)
                .WithMessage(Strings.OptionNameTooLong);

            RuleFor(x => x.Price)
                .Must(price => decimal.TryParse(price.ToString(), out _))
                .WithMessage(Strings.OptionPriceInvalid);

            RuleFor(x => x.MaxLength)
                .InclusiveBetween(0, 124)
                .WithMessage(Strings.OptionsMaxLengthValidationTxt);
        }
    }
}
