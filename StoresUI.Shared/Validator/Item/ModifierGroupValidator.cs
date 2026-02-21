using FluentValidation;
using StoreInterface.Models.Item;
using StoresUI.Shared.Resources;

namespace StoresUI.Shared.Validator.Item
{
    public class ModifierGroupValidator : AbstractValidator<ModifierGroupModel>
    {
        public ModifierGroupValidator()
        {
            RuleFor(x => x.Description)
                .MaximumLength(250)
                .WithMessage(Strings.ModifierGroupDescValidationMsg);

            RuleForEach(x => x.Modifiers).SetValidator(new ModifierValidator());
        }
    }
}
