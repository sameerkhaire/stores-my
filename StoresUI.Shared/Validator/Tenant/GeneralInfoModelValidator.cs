using Common.Utility.Models.Tenant;
using EmbeddedApiInterface.Resources;
using FluentValidation;
using StoresUI.Shared.Resources;

namespace StoresUI.Shared.Validator.Tenant
{
    /// <summary>
    /// Validator for <see cref="GeneralInfoModel"/>. 
    /// Validates tenant general information such as Name, SubDomain, and Description.
    /// </summary>
    public class GeneralInfoModelValidator : AbstractValidator<GeneralInfoModel>
    {
        /// <summary>
        /// Initializes a new instance of the <see cref="GeneralInfoModelValidator"/> class.
        /// </summary>
        /// <param name="isNameUnique">
        /// A function that asynchronously checks if the tenant name is unique.
        /// </param>
        public GeneralInfoModelValidator(Func<string, Task<bool>> isNameUnique)
        {
            base.RuleLevelCascadeMode = CascadeMode.Stop;

            RuleFor(x => x.Name)
                .NotEmpty().WithMessage(string.Format(Strings.PleaseEnter, Strings.TenantName))
                .MaximumLength(64).WithMessage(GetFrameworkText.Validator_TooLong)
                .MustAsync(async (name, cancellationToken) => await isNameUnique.Invoke(name))
                .WithMessage(Strings.TenantNameAlreadyExists);

            RuleFor(x => x.SubDomain)
                .NotEmpty().WithMessage(string.Format(Strings.PleaseEnter, Strings.Subdomain))
                .Matches(@"^[a-z0-9A-Z]+([_\-a-z0-9A-Z]+)*$").WithMessage(Strings.SubdomainValidInput)
                .MaximumLength(48).WithMessage(GetFrameworkText.Validator_TooLong);

            RuleFor(x => x.Description)
                .MaximumLength(255).WithMessage(GetFrameworkText.Validator_TooLong);
        }
    }
}
