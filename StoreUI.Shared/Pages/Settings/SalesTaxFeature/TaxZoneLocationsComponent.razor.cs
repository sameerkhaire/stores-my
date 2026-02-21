using Common.Utility.Models.SalesTax;
using Microsoft.AspNetCore.Components;
using MudBlazor.Utilities;
using StoreApi;
using StoreInterface.Models.Info;
using StoreInterface.Models.TaxZone;
using StoresUI.Shared.Resources;
using StoresUI.Shared.Utils;
using StoresUI.Shared.Validator.SalesTax;
using StoreUI.Pages.Pages.Base;
using System.ComponentModel.DataAnnotations;
using System.Linq;
using System.Xml.Linq;


namespace StoreUI.Pages.Pages.Settings.SalesTaxFeature
{
    public partial class TaxZoneLocationsComponent : AuthPageBase
    {
        /// <summary>
        /// List of tax zone locations to display and manage.
        /// </summary>
        [Parameter, Required]
        public List<EditableTaxZoneLocationModel> TaxZoneLocations { get; set; } = new();

        /// <summary>
        /// Indicates if the current Tax Zone is the default zone.
        /// When true, Locations are read-only and Add/Edit/Delete are disabled.
        /// </summary>
        [Parameter]
        public bool IsDefaultZone { get; set; }

        /// <summary>
        /// Optional action bar fragment to render below the locations table (Next/Previous buttons).
        /// </summary>
        [Parameter]
        public RenderFragment? ActionBar { get; set; }

        private static readonly EditableTaxZoneLocationModelValidator _locationValidator = new();

        private List<CountryModel> Countries { get; set; } = new();
        private Dictionary<string, List<StateModel>> StatesByCountry { get; set; } = new();

        /// <summary>
        /// New location being added via the Add panel.
        /// </summary>
        private EditableTaxZoneLocationModel NewLocation { get; set; } = new();

        /// <summary>
        /// Effective locations (non-deleted) used for table display & duplicate checks.
        /// </summary>
        private IEnumerable<EditableTaxZoneLocationModel> EffectiveLocations =>
            TaxZoneLocations.Where(l => !l.IsDeleted);

        protected override async Task OnInitializedAsync()
        {
            await base.OnInitializedAsync();
            await FetchCountryCodes();
            HydrateExistingLocations();
            InitializeNewLocationDefaultCountry();
        }

        #region CSS helpers

        private string SecondaryButtonClass =>
            new CssBuilder()
                .AddClass("secondary-button")
                .AddClass("add-button-fix-width")
                .AddClass("disabled", IsDefaultZone)
                .ToString();

        private string GetTextFieldStyle(bool editable) =>
            new CssBuilder("merchant-info-text-field")
                .AddClass("no-margin")
                .AddClass("readonly", !editable)
                .ToString();

        #endregion

        #region Data loading

        /// <summary>
        /// Fetches the list of country codes from the API and populates the Countries list.
        /// </summary>
        private async Task FetchCountryCodes()
        {
            var responseWrapper = await TerminalData.DataApi.CountryGet();
            if (responseWrapper.IsSuccess && responseWrapper.Data != null)
            {
                Countries.Clear();
                Countries.AddRange(responseWrapper.Data);
            }
        }

        /// <summary>
        /// Fetches the list of states for a given country code from the API, with caching.
        /// </summary>
        private async Task<List<StateModel>> GetStatesForCountry(string countryCode)
        {
            if (string.IsNullOrWhiteSpace(countryCode))
            {
                return new List<StateModel>();
            }

            if (StatesByCountry.TryGetValue(countryCode, out var cached))
            {
                return cached;
            }

            var responseWrapper = await TerminalData.DataApi.StateGet(
                new StoreInterface.Models.Info.StateRequest { CountryCode = countryCode });

            if (responseWrapper.IsSuccess && responseWrapper.Data != null)
            {
                var list = responseWrapper.Data;
                StatesByCountry[countryCode] = list;
                return list;
            }

            StatesByCountry[countryCode] = new List<StateModel>();
            return StatesByCountry[countryCode];
        }

        /// <summary>
        /// Hydrates display fields (CountryDisplayName, StateDisplayName, ZipCodesInput) for existing locations.
        /// </summary>
        private void HydrateExistingLocations()
        {
            foreach (var location in TaxZoneLocations)
            {
                // Country
                var countryCode = location.TaxLocationModel.CountryCode;
                var nameFromModel = location.TaxLocationModel.CountryName;
                var country = Countries.FirstOrDefault(c =>
                    c.Alpha2 == countryCode ||
                    c.Alpha3 == countryCode ||
                    c.Name == nameFromModel);

                if (country != null)
                {
                    location.TaxLocationModel.CountryCode = country.Alpha2 ?? countryCode;
                    location.TaxLocationModel.CountryName = country.Name ?? nameFromModel;
                    location.CountryDisplayName = country.Name ?? string.Empty;
                }
                else
                {
                    location.CountryDisplayName = nameFromModel ?? string.Empty;
                }

                // State (only first, since we use single selection)
                var state = location.TaxLocationModel.States?.FirstOrDefault();
                if (state != null)
                {
                    location.StateDisplayName = state.Name ?? string.Empty;
                }

                // Zip codes
                if (location.TaxLocationModel.ZipCodes != null && location.TaxLocationModel.ZipCodes.Count > 0)
                {
                    location.ZipCodesInput = string.Join(", ", location.TaxLocationModel.ZipCodes);
                }
            }
        }

        /// <summary>
        /// Initializes the new location's default country to "US" if present.
        /// </summary>
        private void InitializeNewLocationDefaultCountry()
        {
            var us = Countries.FirstOrDefault(c => c.Alpha2 == "US");
            if (us != null)
            {
                NewLocation.TaxLocationModel.CountryCode = us.Alpha2 ?? "US";
                NewLocation.TaxLocationModel.CountryName = us.Name ?? "United States";
                NewLocation.CountryDisplayName = us.Name ?? "United States";
            }
        }

        #endregion

        #region Search functions

        /// <summary>
        /// Searches countries by name for the autocomplete.
        /// </summary>
        private Task<IEnumerable<string>> SearchCountry(string value, CancellationToken token)
        {
            var names = Countries.Select(c => c.Name ?? string.Empty).ToList();

            if (string.IsNullOrWhiteSpace(value))
            {
                return Task.FromResult<IEnumerable<string>>(names);
            }

            if (names.Contains(value))
            {
                names.Remove(value);
                names.Insert(0, value);
                return Task.FromResult<IEnumerable<string>>(names);
            }

            var filtered = names
                .Where(n => n.Contains(value, StringComparison.InvariantCultureIgnoreCase))
                .ToList();

            return Task.FromResult<IEnumerable<string>>(filtered);
        }


        /// <summary>
        /// Searches states by name for the autocomplete, based on the selected country in the location.
        /// </summary>
        private async Task<IEnumerable<string>> SearchState(string value, CancellationToken token, EditableTaxZoneLocationModel location)
        {
            var countryCode = location.TaxLocationModel.CountryCode;
            var states = await GetStatesForCountry(countryCode);
            var names = states.Select(s => s.Name ?? string.Empty).ToList();

            if (string.IsNullOrWhiteSpace(value))
            {
                return names;
            }

            if (names.Contains(value))
            {
                names.Remove(value);
                names.Insert(0, value);
                return names;
            }

            var filtered = names
                .Where(n => n.Contains(value, StringComparison.InvariantCultureIgnoreCase))
                .ToList();

            return filtered;
        }

        #endregion

        #region Event handlers - Add panel


        /// <summary>
        /// Handles country selection changes in the Add panel.
        /// </summary>
        private void OnCountryChanged(EditableTaxZoneLocationModel location, string value)
        {
            location.CountryDisplayName = value ?? string.Empty;
            location.CountryErrorText = string.Empty;
            location.StateDisplayName = string.Empty;
            location.StateErrorText = string.Empty;

            var country = Countries.FirstOrDefault(c => c.Name == value);
            if (country != null)
            {
                location.TaxLocationModel.CountryCode = country.Alpha2 ?? string.Empty;
                location.TaxLocationModel.CountryName = country.Name ?? string.Empty;
            }
            else
            {
                location.TaxLocationModel.CountryCode = string.Empty;
                location.TaxLocationModel.CountryName = string.Empty;
            }
        }


        /// <summary>
        /// Handles state selection changes in the Add panel.
        /// </summary>
        private async Task OnStateChanged(EditableTaxZoneLocationModel location, string value)
        {
            location.StateDisplayName = value ?? string.Empty;
            location.StateErrorText = string.Empty;

            var countryCode = location.TaxLocationModel.CountryCode;
            var states = await GetStatesForCountry(countryCode);

            var state = states.FirstOrDefault(s => s.Name == value);
            if (state != null)
            {
                location.TaxLocationModel.States = new List<StateModel>
            {
                new StateModel(state)
            };
            }
            else
            {
                location.TaxLocationModel.States = null;
            }
        }


        /// <summary>
        /// Handles the Add button click event to add a new location.
        /// </summary>
        private async void OnAddClick()
        {
            if (IsDefaultZone)
                return;

            NewLocation.ClearErrors();

            if (!TryValidateAndPopulateLocationModel(NewLocation, isNewLocation: true))
            {
                StateHasChanged();
                return;
            }

            if (HasDuplicateMapping(NewLocation, EffectiveLocations, ignoreLocation: null, out var duplicateError))
            {
                NewLocation.DuplicateErrorText = duplicateError ?? Strings.DuplicateLocationNotAllowed; // adjust resource
                StateHasChanged();
                return;
            }

            // Clone underlying TaxLocationModel using its copy constructor
            var clonedTaxLocation = new TaxLocationModel(NewLocation.TaxLocationModel);
            var editable = new EditableTaxZoneLocationModel
            {
                TaxLocationModel = clonedTaxLocation,
                CountryDisplayName = NewLocation.CountryDisplayName,
                StateDisplayName = NewLocation.StateDisplayName,
                ZipCodesInput = NewLocation.ZipCodesInput,
                IsDeleted = false,
                IsInEditMode = false
            };

            TaxZoneLocations.Add(editable);

            // Reset add panel, keep default country "US"
            NewLocation = new EditableTaxZoneLocationModel();
            InitializeNewLocationDefaultCountry();

            StateHasChanged();
        }

        #endregion

        #region Event handlers - Table rows


        /// <summary>
        /// Handles the Edit button click event for a location row.
        /// </summary>
        private void OnEditClick(EditableTaxZoneLocationModel location)
        {
            if (IsDefaultZone)
                return;

            location.ClearErrors();
            location.IsInEditMode = true;

            // Sync ZipCodesInput from model if empty
            if (string.IsNullOrEmpty(location.ZipCodesInput) &&
                location.TaxLocationModel.ZipCodes != null &&
                location.TaxLocationModel.ZipCodes.Count > 0)
            {
                location.ZipCodesInput = string.Join(", ", location.TaxLocationModel.ZipCodes);
            }
        }


        /// <summary>
        /// Handles the Save button click event for a location row.
        /// </summary>
        private void OnSaveClick(EditableTaxZoneLocationModel location)
        {
            if (IsDefaultZone)
                return;

            location.ClearErrors();

            if (!TryValidateAndPopulateLocationModel(location, isNewLocation: false))
            {
                StateHasChanged();
                return;
            }

            if (HasDuplicateMapping(location, EffectiveLocations, ignoreLocation: location, out var duplicateError))
            {
                location.DuplicateErrorText = duplicateError ?? Strings.DuplicateLocationNotAllowed; // adjust resource
                StateHasChanged();
                return;
            }

            location.IsInEditMode = false;
            StateHasChanged();
        }


        /// <summary>
        /// Handles the Delete button click event for a location row.
        /// </summary>
        private void OnDeleteClick(EditableTaxZoneLocationModel location)
        {
            if (IsDefaultZone)
                return;

            location.IsDeleted = true;
            StateHasChanged();
        }

        #endregion

        #region Validation and duplicate detection

        /// <summary>
        /// Validates a location using the FluentValidator and populates TaxLocationModel.ZipCodes from ZipCodesInput.
        /// </summary>
        private bool TryValidateAndPopulateLocationModel(EditableTaxZoneLocationModel location, bool isNewLocation)
        {
            // Map CountryCode from display name if needed
            if (!string.IsNullOrEmpty(location.CountryDisplayName) &&
                string.IsNullOrEmpty(location.TaxLocationModel.CountryCode))
            {
                var country = Countries.FirstOrDefault(c => c.Name == location.CountryDisplayName);
                if (country != null)
                {
                    location.TaxLocationModel.CountryCode = country.Alpha2 ?? string.Empty;
                    location.TaxLocationModel.CountryName = country.Name ?? string.Empty;
                }
            }

            var validationResult = _locationValidator.Validate(location);
            if (!validationResult.IsValid)
            {
                var countryPropName =
                    $"{nameof(EditableTaxZoneLocationModel.TaxLocationModel)}.{nameof(TaxLocationModel.CountryCode)}";
                var zipPropName = nameof(EditableTaxZoneLocationModel.ZipCodesInput);

                location.CountryErrorText = validationResult.GetErrorForProperty(countryPropName);
                location.ZipCodeErrorText = validationResult.GetErrorForProperty(zipPropName);

                return false;
            }

            // Parse zip tokens into HashSet<string>
            HashSet<string>? zipSet = null;
            if (!string.IsNullOrWhiteSpace(location.ZipCodesInput))
            {
                var tokens = location.ZipCodesInput
                    .Split(',', StringSplitOptions.RemoveEmptyEntries | StringSplitOptions.TrimEntries)
                    .ToList();

                if (tokens.Count > 0)
                {
                    zipSet = new HashSet<string>(tokens);
                }
            }

            location.TaxLocationModel.ZipCodes = zipSet;

            // State already handled in OnStateChanged

            return true;
        }

        /// <summary>
        /// Checks if the provided location would cause a duplicate mapping with existing locations.
        /// Duplicate definition:
        /// - same CountryCode
        /// - same State (abbreviation or both empty)
        /// - and at least one identical zip token; OR both have no zip codes.
        /// </summary>
        private static bool HasDuplicateMapping(
            EditableTaxZoneLocationModel candidate,
            IEnumerable<EditableTaxZoneLocationModel> allLocations,
            EditableTaxZoneLocationModel? ignoreLocation,
            out string? error)
        {
            error = null;

            var country = candidate.TaxLocationModel.CountryCode ?? string.Empty;
            var stateAbbr = candidate.TaxLocationModel.States?.FirstOrDefault()?.Abbreviation ?? string.Empty;

            var candidateZips = candidate.TaxLocationModel.ZipCodes;
            var hasCandidateZips = candidateZips != null && candidateZips.Count > 0;

            foreach (var other in allLocations)
            {
                if (ReferenceEquals(other, ignoreLocation))
                    continue;
                if (other.IsDeleted)
                    continue;

                var otherCountry = other.TaxLocationModel.CountryCode ?? string.Empty;
                var otherStateAbbr = other.TaxLocationModel.States?.FirstOrDefault()?.Abbreviation ?? string.Empty;

                if (!country.Equals(otherCountry, StringComparison.OrdinalIgnoreCase))
                    continue;
                if (!stateAbbr.Equals(otherStateAbbr, StringComparison.OrdinalIgnoreCase))
                    continue;

                var otherZips = other.TaxLocationModel.ZipCodes;
                var hasOtherZips = otherZips != null && otherZips.Count > 0;

                // Case 1: both have no zip codes => duplicate
                if (!hasCandidateZips && !hasOtherZips)
                {
                    error = Strings.DuplicateLocationNotAllowed; // adjust resource name if needed
                    return true;
                }

                // Case 2: candidate has zips and other has zips; check overlapping token(s)
                if (hasCandidateZips && hasOtherZips)
                {
                    if (candidateZips!.Any(z => otherZips!.Contains(z)))
                    {
                        error = Strings.DuplicateLocationNotAllowed; // adjust resource name if needed
                        return true;
                    }
                }
            }

            return false;
        }

        /// <summary>
        /// Returns a display string for zip codes in a row.
        /// </summary>
        private static string GetZipDisplayText(EditableTaxZoneLocationModel location)
        {
            if (!string.IsNullOrWhiteSpace(location.ZipCodesInput))
                return location.ZipCodesInput;

            if (location.TaxLocationModel.ZipCodes != null && location.TaxLocationModel.ZipCodes.Count > 0)
                return string.Join(", ", location.TaxLocationModel.ZipCodes);

            return string.Empty;
        }

        /// <summary>
        /// Validates all non-deleted locations. Can be used by parent on Next/Save if needed.
        /// </summary>
        public bool Validate()
        {
            var allValid = true;
            foreach (var location in EffectiveLocations)
            {
                location.ClearErrors();

                if (!TryValidateAndPopulateLocationModel(location, isNewLocation: false))
                {
                    allValid = false;
                    continue;
                }

                if (HasDuplicateMapping(location, EffectiveLocations, ignoreLocation: location, out var duplicateError))
                {
                    location.DuplicateErrorText = duplicateError ?? Strings.DuplicateLocationNotAllowed;
                    allValid = false;
                }
            }

            StateHasChanged();
            return allValid;
        }

        #endregion



    }
}
