using Common.Utility.Models.Drawer.EditDrawer;
using FluentValidation;
using StoresUI.Shared.Resources;

namespace StoresUI.Shared.Validator.Drawer
{
    public class CashierStateValidator : BaseValidator<CashierState>
    {

        public CashierStateValidator()
        {

            //Reason for change must not be empty.
            RuleFor(x => x.ReasonForChange)
                .NotEmpty()
                .WithMessage(string.Format(Strings.PleaseEnter, Strings.ReasonForChange));
        }
    }
}
