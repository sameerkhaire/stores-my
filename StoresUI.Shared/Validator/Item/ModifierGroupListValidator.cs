using FluentValidation;
using StoreInterface.Models.Item;

namespace StoresUI.Shared.Validator.Item
{
    public class ModifierGroupListValidator : AbstractValidator<List<ModifierGroupModel>>
    {
        public ModifierGroupListValidator()
        {
            RuleForEach(x => x).SetValidator(new ModifierGroupValidator());
        }
    }
}
