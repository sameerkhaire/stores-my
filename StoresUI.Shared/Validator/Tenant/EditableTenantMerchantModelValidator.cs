using Common.Utility.Models.Tenant;
using EmbeddedApiInterface.Validators;
using FluentValidation;
using StoresUI.Shared.Resources;

namespace StoresUI.Shared.Validator.Tenant;

/// <summary>
/// Validator for <see cref="EditableTenantMerchantModel"/>.
/// Ensures that the merchant name and merchant key are provided and valid.
/// </summary>
public class EditableTenantMerchantModelValidator : AbstractValidator<EditableTenantMerchantModel>
{
    /// <summary>
    /// Initializes a new instance of the <see cref="EditableTenantMerchantModelValidator"/> class.
    /// Sets up validation rules for <see cref="EditableTenantMerchantModel"/>.
    /// </summary>
    public EditableTenantMerchantModelValidator()
    {
        base.RuleLevelCascadeMode = CascadeMode.Stop;

        // Merchant name must not be empty.
        RuleFor(x => x.TenantMerchant.MerchantName)
            .NotEmpty().WithMessage(Strings.MerchantNameRequired);

        // Merchant key must not be empty and must be a valid token.
        RuleFor(x => x.TenantMerchant.MerchantKey)
            .NotEmpty().WithMessage(Strings.MerchantKeyRequired)
            .Must(x => BuiltInValidators.IsValidToken(x, "m")).WithMessage(Strings.InvalidMerchantKey);

        // AccountId must not be empty if TriPosConfig is not null and either AcceptorId or AccountToken is not empty
        RuleFor(x => x.TenantMerchant.TriPosConfig.AccountId)
            .NotEmpty()
            .WithMessage(Strings.PleaseEnterAccountId)
            .When(x =>
                x.TenantMerchant.TriPosConfig != null &&
                (
                    !string.IsNullOrEmpty(x.TenantMerchant.TriPosConfig.AcceptorId) ||
                    !string.IsNullOrEmpty(x.TenantMerchant.TriPosConfig.AccountToken)
                )
            );

        RuleFor(x => x.TenantMerchant.TriPosConfig.AccountId)
            .Must(x => x.Length <= 12)
            .WithMessage(Strings.AccountIdExceedsLimit)
            .When(x => x.TenantMerchant.TriPosConfig != null);

        // AcceptorId must not be empty if TriPosConfig is not null and either AccountId or AccountToken is not empty
        RuleFor(x => x.TenantMerchant.TriPosConfig.AcceptorId)
            .NotEmpty()
            .WithMessage(Strings.PleaseEnterAcceptorId)
            .When(x =>
                x.TenantMerchant.TriPosConfig != null &&
                (
                    !string.IsNullOrEmpty(x.TenantMerchant.TriPosConfig.AccountId) ||
                    !string.IsNullOrEmpty(x.TenantMerchant.TriPosConfig.AccountToken)
                )
            );

        RuleFor(x => x.TenantMerchant.TriPosConfig.AcceptorId)
            .Must(x => x.Length <= 14)
            .WithMessage(Strings.AcceptorIdExceedsLimit)
            .When(x => x.TenantMerchant.TriPosConfig != null);

        // AccountToken must not be empty if TriPosConfig is not null and either AccountId or AcceptorId is not empty
        RuleFor(x => x.TenantMerchant.TriPosConfig.AccountToken)
            .NotEmpty()
            .WithMessage(Strings.PleaseEnterAccountToken)
            .When(x =>
                x.TenantMerchant.TriPosConfig != null &&
                (
                    !string.IsNullOrEmpty(x.TenantMerchant.TriPosConfig.AccountId) ||
                    !string.IsNullOrEmpty(x.TenantMerchant.TriPosConfig.AcceptorId)
                )
            );

        RuleFor(x => x.TenantMerchant.TriPosConfig.AccountToken)
            .Must(x => x.Length <= 100)
            .WithMessage(Strings.AccountTokenExceedsLimit)
            .When(x => x.TenantMerchant.TriPosConfig != null);
    }
}
