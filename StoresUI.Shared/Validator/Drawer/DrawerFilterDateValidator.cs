using System;
using FluentValidation;
using Common.Utility.Models.Drawer;
using StoresUI.Shared.Resources;

namespace StoresUI.Shared.Validator.Drawer
{
    public class DrawerFilterDateValidator : AbstractValidator<DrawerFilterState>
    {
        /*
         Pseudocode / Plan:
         - Remove existing unconditional rule requiring DrawerStartDate.
         - Add rule: if DrawerStartDate has value => DrawerEndDate must have value (else error).
           Implementation: RuleFor(DrawerEndDate).NotNull().When(x => x.DrawerStartDate.HasValue)
         - Add rule: if DrawerEndDate has value => DrawerStartDate must have value (else error).
           Implementation: RuleFor(DrawerStartDate).NotNull().When(x => x.DrawerEndDate.HasValue)
         - Provide clear error messages.
         - Result: Either both dates selected or neither; selecting only one yields appropriate validation error(s).
        */
        public DrawerFilterDateValidator()
        {
            RuleFor(x => x.DrawerEndDate)
                .NotNull()
                .When(x => x.DrawerStartDate.HasValue)
                .WithMessage(string.Format(Strings.PleaseSelect, Strings.DrawerEndDate));

            RuleFor(x => x.DrawerStartDate)
                .NotNull()
                .When(x => x.DrawerEndDate.HasValue)
                .WithMessage(string.Format(Strings.PleaseSelect, Strings.DrawerStartDate));
        }
    }
}
