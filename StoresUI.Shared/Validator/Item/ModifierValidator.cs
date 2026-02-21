using FluentValidation;
using StoreInterface.Models.Item;
using StoresUI.Shared.Resources;

namespace StoresUI.Shared.Validator.Item
{
    public class ModifierValidator : AbstractValidator<ModifierModel>
    {
        public ModifierValidator()
        {
            RuleForEach(x => x.Options)
                .SetValidator(new ModifierOptionValidator());

            RuleFor(x => x.Name)
                .NotNull()
                .NotEmpty()
                .WithMessage(string.Format(Strings.PleaseEnter, Strings.Name));

            RuleFor(x => x.Name)
                .MaximumLength(50)
                .WithMessage(Strings.ModifierNameTooLong);
            // VALIDATION : this checks the multi select value with option count and validates the field
            /*RuleFor(x => x.MultiSelectLimit)
                 .LessThanOrEqualTo(x => x.Options != null ? x.Options.Count : 0)
                 .WithMessage(Strings.MultiSelectLimitValidationMsg);*/
        }
    }
}