using Common.Utility.Models.Tenant;
using FluentValidation;
using StoreInterface.Enums;
using StoresUI.Shared.Resources;

namespace StoresUI.Shared.Validator.Tenant
{
    /// <summary>
    /// Validator for <see cref="SettingsInfoModel"/>. 
    /// Ensures that timeout values and SSO source name meet required constraints.
    /// </summary>
    public class SettingsInfoModelValidator : AbstractValidator<SettingsInfoModel>
    {
        /// <summary>
        /// Initializes a new instance of the <see cref="SettingsInfoModelValidator"/> class.
        /// Sets up validation rules for terminal timeout, web timeout, and SSO source name.
        /// </summary>
        public SettingsInfoModelValidator()
        {
            base.RuleLevelCascadeMode = CascadeMode.Stop;

            // TerminalTimeout: Required, must be an integer between 60 and 28800.
            RuleFor(x => x.TerminalTimeout)
                .NotEmpty()
                .WithMessage(string.Format(Strings.PleaseEnter, Strings.TerminalTimeout))
                .Must(value => int.TryParse(value, out var intValue) && intValue >= 60 && intValue <= 28800)
                .WithMessage(Strings.TerminalTimeoutRange);

            // WebTimeout: Required, must be an integer between 60 and 900.
            RuleFor(x => x.WebTimeout)
                .NotEmpty()
                .WithMessage(string.Format(Strings.PleaseEnter, Strings.WebTimeout))
                .Must(value => int.TryParse(value, out var intValue) && intValue >= 60 && intValue <= 900)
                .WithMessage(Strings.WebTimeoutRange);

            // SsoSource.Name: Required if SSO is enabled.
            //RuleFor(x => x.SsoSource.Name)
            //    .NotEmpty()
            //    .When(x => x.Sso != SsoSetting.Disabled)
            //    .WithMessage(string.Format(Strings.PleaseEnter, Strings.SSOSourceName));

            // SsoSource.Hint: Required if SSO is enabled.
            //RuleFor(x => x.SsoSource.Hint)
            //    .NotEmpty()
            //    .When(x => x.Sso != SsoSetting.Disabled)
            //    .WithMessage(string.Format(Strings.PleaseEnter, Strings.SSOSourceHint));
        }
    }
}
