using Common.Utility.Models.Tenant;
using EmbeddedApiInterface.Validators;
using FluentValidation;
using StoresUI.Shared.Resources;

namespace StoresUI.Shared.Validator.Tenant
{
    /// <summary>
    /// Validator for <see cref="TenantContactInfoModel"/>. 
    /// Ensures that primary and alternate emails and phone numbers are present and valid.
    /// </summary>
    public class TenantContactInfoModelValidator : AbstractValidator<TenantContactInfoModel>
    {
        /// <summary>
        /// Initializes a new instance of the <see cref="TenantContactInfoModelValidator"/> class.
        /// Sets up validation rules for tenant contact information.
        /// </summary>
        public TenantContactInfoModelValidator()
        {
            // Stop validation on first failure for each rule chain
            base.RuleLevelCascadeMode = CascadeMode.Stop;

            // Primary email must be present and valid
            RuleFor(x => x.PrimaryEmail)
                .NotEmpty().WithMessage(string.Format(Strings.PleaseEnter, Strings.PrimaryEmail))
                .Must(BuiltInValidators.IsValidEmail).WithMessage(Strings.InvalidEmail);

            // Each alternate email must be valid if present
            RuleForEach(x => x.AlternateEmail)
                .Must(BuiltInValidators.IsValidEmail).WithMessage(Strings.InvalidEmail);

            // Primary phone number must be present and valid
            RuleFor(x => x.PrimaryPhoneNumber)
                .NotEmpty().WithMessage(string.Format(Strings.PleaseEnter, Strings.PrimaryPhoneNumber))
                .Must(BuiltInValidators.IsValidPhone).WithMessage(Strings.InvalidPhoneNumber);

            // Each alternate phone number must be valid if present
            RuleForEach(x => x.AlternatePhoneNumbers)
                .Must(BuiltInValidators.IsValidPhone).WithMessage(Strings.InvalidPhoneNumber);
        }
    }
}
