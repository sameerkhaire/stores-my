using Common.Utility.Models.Tenant;
using FluentValidation;
using StoresUI.Shared.Resources;

namespace StoresUI.Shared.Validator.Tenant;

/// <summary>
/// Validator for <see cref="GeneralInfoModel"/>. 
/// Validates tenant general information such as Name, SubDomain, and Description.
/// </summary>
public class PaymentInfoModelValidator : AbstractValidator<PaymentInfoModel>
{
    /// <summary>
    /// Initializes a new instance of the <see cref="GeneralInfoModelValidator"/> class.
    /// </summary>
    /// <param name="isNameUnique">
    /// A function that asynchronously checks if the tenant name is unique.
    /// </param>
    public PaymentInfoModelValidator()
    {
        base.RuleLevelCascadeMode = CascadeMode.Stop;

        RuleFor(x => x.SelectedPaymentMethods)
            .NotEmpty().WithMessage(string.Format(Strings.PleaseSelect, Strings.SupportedPaymentMethods));
    }
}
