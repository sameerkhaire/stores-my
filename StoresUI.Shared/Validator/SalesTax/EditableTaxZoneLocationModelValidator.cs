using Common.Utility.Models.SalesTax;
using FluentValidation;
using StoresUI.Shared.Resources;
using System.Linq;
using System.Text.RegularExpressions;

namespace StoresUI.Shared.Validator.SalesTax
{
    /// <summary>
    /// Validator for <see cref="EditableTaxZoneLocationModel"/>.
    /// Ensures that the country is selected and zip codes (if provided) are valid.
    /// </summary>
    public class EditableTaxZoneLocationModelValidator : AbstractValidator<EditableTaxZoneLocationModel>
    {
        private static readonly Regex Zip5Regex = new(AppStrings.Zip5Regex, RegexOptions.Compiled);
       


        /// <summary>
        /// Initializes a new instance of the <see cref="EditableTaxZoneLocationModelValidator"/> class.
        /// </summary>
        public EditableTaxZoneLocationModelValidator()
        {
            RuleLevelCascadeMode = CascadeMode.Stop;

            RuleFor(x => x.TaxLocationModel.CountryCode)
                .NotEmpty()
                .WithMessage(Strings.PleaseSelectCountry);

            RuleFor(x => x.ZipCodesInput)
                .Must(BeValidZipList)
                .WithMessage(Strings.InvalidZipCode);
        }

        /// <summary>
        /// Validates the zip code input string as a list of zip codes/ranges/wildcards.
        /// </summary>
        private static bool BeValidZipList(string? zipInput)
        {
            if (string.IsNullOrWhiteSpace(zipInput))
                return true;

            var tokens = zipInput
                .Split(',', System.StringSplitOptions.RemoveEmptyEntries | System.StringSplitOptions.TrimEntries)
                .ToList();

            if (tokens.Count == 0)
                return true;

            return tokens.All(IsValidZipToken);
        }

        /// <summary>
        /// Validator for <see cref="EditableTaxZoneLocationModel"/>.
        /// Ensures that the country is selected and zip codes (if provided) are valid.
        /// </summary>
        private static bool IsValidZipToken(string token)
        {
            token = (token ?? string.Empty).Trim();
            if (string.IsNullOrEmpty(token))
                return false;

          
            if (Zip5Regex.IsMatch(token))
                return true;

            return false;
        }

    }

}
