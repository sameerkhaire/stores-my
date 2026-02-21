using Common.Utility.Models.SalesTax;
using EmbeddedApiInterface.Requests;
using EmbeddedApiInterface.Service;
using Microsoft.AspNetCore.Components;
using Microsoft.JSInterop;
using MudBlazor;
using Nextended.Core.Extensions;
using StoreApi;
using StoreData.Data.Trans;
using StoreData.Data.Trans.Sub;
using StoreInterface.Models.TaxClass;
using StoreInterface.Models.TaxZone;
using StoresUI.Shared.Resources;
using StoreUI.Pages.Components.Tabs;
using StoreUI.Pages.Navigation;
using StoreUI.Pages.Pages.Base;
using StoreUI.Pages.Pages.CommonComponents;
using StoreUI.Pages.Pages.InventoryFeature.Items;


namespace StoreUI.Pages.Pages.Settings.SalesTaxFeature
{
    public partial class AddTaxZoneLayout : AuthPageBase
    {
        [Inject] IJSRuntime JSRuntime { get; set; }

        /// <summary>
        /// The TerminalId for editing an existing tax zone.
        /// </summary>
        [Parameter]
        public string SalesTaxZoneId { get; set; } = string.Empty;


        [Parameter, SupplyParameterFromQuery(Name = "inactive")]
        public bool ShowInActive { get; set; }

        /// <summary>
        /// Indicates whether the component is in edit mode
        /// </summary>
        private bool IsEditMode => !string.IsNullOrEmpty(SalesTaxZoneId);

        /// <summary>
        /// List of available dashboard layouts.
        /// </summary>
        private TaxZoneCreateUpdateRequest TaxZoneCreateUpdateRequest { get; set; } = new();

        /// <summary>
        /// The title displayed in the screen header.
        /// </summary>
        private string ScreenTitle { get; set; } = string.Empty;

        /// <summary>
        /// The title displayed in the screen header.
        /// </summary>
        private int SelectedTab { get; set; } = 0;
        private TaxZoneDetailsComponent? TaxZoneDetailsComponent;
        private TaxZoneLocationsComponent? TaxZoneLocationsComponent;
        private TaxZoneRatesComponent? TaxZoneRatesComponent;
        private StoreTabs? StoreTabs;
        private bool _detailsValidationAttempted;

        /// <summary>
        /// This param is used for showing the validation on Tab of
        /// Details.
        ///
        /// This flag will trigger if any field under Details tab
        /// has issue.
        /// </summary>
        private bool IsErrorOnZoneDetails = false;

        /// <summary>
        /// This param is used for showing the validation on Tab of
        /// Locations.
        ///
        /// This flag will trigger if any field under Locations tab
        /// has issue.
        /// </summary>
        private bool IsErrorOnLocations = false;

        /// <summary>
        /// This param is used for showing the validation on Rates of
        /// Locations.
        ///
        /// This flag will trigger if any field under Rates tab
        /// has issue.
        /// </summary>
        private bool IsErrorOnRates = false;

        /// <summary>
        /// Indicates whether to include inactive tax classes in the tax class lookup.
        /// </summary>
        private bool IncludeInactiveTaxClass { get; set; } = false;

        /// <summary>
        /// Gets the editable tenant merchants for the tenant.
        /// </summary>
        public List<EditableTaxZoneLocationModel> EditableTaxZoneLocations { get; set; } = new();

        /// <summary>
        /// Editable tax rates for this tax zone.
        /// </summary>
        public List<EditableTaxRateModel> EditableTaxRates { get; set; } = new();

        /// <summary>
        /// Called after authentication is initialized. Fetches Tax Zone.
        /// </summary>
        protected override async Task OnAuthenticatedInitializedAsync()
        {
            ScreenTitle = !IsEditMode ? Strings.AddTaxZone : Strings.EditTaxZone;

            ResponseWrapper<List<TaxClassModel>> taxClasses = await TerminalData.DataApi.TaxClassSearch(new StandardPagedRequest()
            {
                Limit = int.MaxValue,
                Order = 1,
                IncludeInactive = true,
            });

            if (IsEditMode)
            {
                var selectedTaxZone = await GetSelectedTaxZoneAsync(SalesTaxZoneId);
                if (selectedTaxZone != null)
                {
                    TaxZoneCreateUpdateRequest = new TaxZoneCreateUpdateRequest
                    {
                        TaxZoneId = selectedTaxZone.TaxZoneId,
                        Name = selectedTaxZone.Name,
                        Description = selectedTaxZone.Description,
                        Default = selectedTaxZone.Default,
                        Priority = selectedTaxZone.Priority,
                        Active = selectedTaxZone.Active,
                        TaxRates = selectedTaxZone.TaxRates,
                        CarryOutStatus = selectedTaxZone.CarryOutStatus,
                        Locations = selectedTaxZone.Locations,
                    };

                    EditableTaxZoneLocations.Clear();

                    if (TaxZoneCreateUpdateRequest.Locations != null)
                    { 
                        EditableTaxZoneLocations.AddRange(
                            TaxZoneCreateUpdateRequest.Locations
                                .Select(location => new EditableTaxZoneLocationModel
                                {  
                                    TaxLocationModel = new TaxLocationModel(location)
                                }));
                    }

                    EditableTaxRates.Clear();

                    if (TaxZoneCreateUpdateRequest.TaxRates != null)
                    {
                       
                        // Create lookup: TaxClassId -> Active
                        var activeByTaxClassId = taxClasses?.Data?
                            .Where(tc => !string.IsNullOrWhiteSpace(tc.TaxClassId))
                            .GroupBy(tc => tc.TaxClassId.Trim())   
                            .ToDictionary(g => g.Key, g => g.First().Active) ?? new();

                        foreach (var rate in TaxZoneCreateUpdateRequest.TaxRates)
                        {
                            if (rate is null) continue;

                            var id = rate.TaxClassId?.Trim();
                            if (string.IsNullOrWhiteSpace(id)) continue;

                            if (activeByTaxClassId.TryGetValue(id, out var isActive))
                                rate.TaxClassActive = isActive;
                            else
                                rate.TaxClassActive = true;
                        }

                        EditableTaxRates.AddRange(
                            TaxZoneCreateUpdateRequest.TaxRates
                                .Select(rate => new EditableTaxRateModel
                                {    
                                    TaxRateModel = new TaxRateModel(rate)
                                }));
                    }
                }
            }
            else
            { 
                if (taxClasses != null && taxClasses.IsSuccess && taxClasses.Data?.Any() == true)
                {
                 var prepareTaxRates = taxClasses.Data.Select(item => new TaxRateModel
                 {
                         TaxClassId = item.TaxClassId,
                         TaxClassName = item.Name,
                         TaxClassActive = item.Active,
                         RatePercent = 0m
                     }).ToList();

                    EditableTaxRates.AddRange(
                            prepareTaxRates
                                .Select(rate => new EditableTaxRateModel
                                {
                                    TaxRateModel = new TaxRateModel(rate)
                                }));

                }

            }

        }

        /// <summary>
        /// This method is bound with the Cancel button.
        /// 
        /// This method will also check for the unsaved chagnes. If there are any found, 
        /// then it will show the dialog of unsaved changes. otherwise it will navigate 
        /// user back to the tax zone listing screen.
        /// </summary>
        private async void OnClickOfCancelButton()
        {
                var parameters = new DialogParameters<StoreGeneralDialog>
                {
                     { dialog => dialog.ContentText, AppStrings.ChangesNotSavedMsg },
                     { dialog => dialog.PositiveBtnTxt, AppStrings.KeepEditing },
                     { dialog => dialog.NegativeBtnTxt, AppStrings.DiscardChanges},
                     { dialog => dialog.Color, Color.Error },
                     { dialog => dialog.IsShowNegativeButton, true},
                     { dialog => dialog.DialogTitle, AppStrings.ChangesNotSavedTitle},
                };
                var confirmationDialog = await DialogService.ShowAsync<StoreGeneralDialog>(null, parameters, StoreGeneralDialog.GetDialogOptions());
                var result = await confirmationDialog.Result;
                if (result != null && result.Canceled)
                {
                    confirmationDialog.Close();
                    OnCancel();
                }
                else
                {
                    confirmationDialog.Close();
                }
        }



        /// <summary>
        /// This method is used to get the selected tax zone details
        /// </summary>
        /// <param name="taxZoneId"></param>
        private async Task<TaxZoneModel?> GetSelectedTaxZoneAsync(string taxZoneId)
        {
            var selectedTaxZone = await TerminalData.DataApi.TaxZoneGet(
                new TaxZoneIdRequest { TaxZoneId = taxZoneId });

            if (selectedTaxZone?.IsSuccess == true)
            {
                return selectedTaxZone.Data;
            }

            return null;
        }

        /// <summary>
        /// Handles the cancel action, navigating back without saving.
        /// </summary>
        /// <returns>A task representing the asynchronous operation.</returns>
        private void OnCancel()
        {
            var url = $"{Routes.SalesTax.SalesTaxList}?taxzone=true&inactive={ShowInActive.ToString().ToLowerInvariant()}";
            NavigateTo(url,true);
        }

        /// <summary>
        /// Handles the save action, including validation and API calls.
        /// </summary>
        private async Task OnSave()
        {
            // Validate locations & rates before saving
            var locationsValid = TaxZoneLocationsComponent?.Validate() ?? true;
            var ratesValid = TaxZoneRatesComponent?.Validate() ?? true;
            var detailsValid = TaxZoneDetailsComponent?.Validate() ?? true;
            _detailsValidationAttempted = true;

            IsErrorOnLocations = !locationsValid;
            IsErrorOnRates = !ratesValid;
            IsErrorOnZoneDetails = !detailsValid;

            if (!locationsValid || !ratesValid || IsErrorOnZoneDetails)
            {
                // Do not proceed if any validation fails.
                return;
            }

            // Sync from editable UI models into the request model
            SyncLocationsFromEditableModels();
            SyncTaxRatesFromEditableModels();

            if (IsEditMode)
            {
                await UpdateTaxZoneAsync();
            }
            else
            {
                await CreateTaxZoneAsync();
            }
        }

        /// <summary>
        /// Synchronizes the editable tax zone rates into the request model
        /// that will be sent to the API.
        /// </summary>
        private void SyncTaxRatesFromEditableModels()
        {
            if (EditableTaxRates == null || EditableTaxRates.Count == 0)
            {
                TaxZoneCreateUpdateRequest.TaxRates = null;
                return;
            }

            var effectiveRates = EditableTaxRates
                .Where(r => !r.IsDeleted)
                .Select(r => new TaxRateModel(r.TaxRateModel))
                .ToList();

            TaxZoneCreateUpdateRequest.TaxRates = effectiveRates.Count > 0
                ? effectiveRates
                : null;
        }


        /// <summary>
        /// Synchronizes the editable tax zone locations into the request model
        /// that will be sent to the API.
        /// </summary>
        private void SyncLocationsFromEditableModels()
        {
            if (EditableTaxZoneLocations == null || EditableTaxZoneLocations.Count == 0)
            {
                TaxZoneCreateUpdateRequest.Locations = null;
                return;
            }

            var effectiveLocations = EditableTaxZoneLocations
                .Where(l => !l.IsDeleted)
                .Select(l => new TaxLocationModel(l.TaxLocationModel))
                .ToList();

            TaxZoneCreateUpdateRequest.Locations = effectiveLocations.Count > 0
                ? effectiveLocations
                : null;
        }

        /// <summary>
        /// This method is used to update the tax zone details
        /// </summary>
        private async Task UpdateTaxZoneAsync()
        {
            var updatedTaxZone = await TerminalData.DataApi.TaxZoneEdit(TaxZoneCreateUpdateRequest);
            if (updatedTaxZone?.IsSuccess == true)
            {
                OnCancel();
            }
            else
            {
                var errorMessage = updatedTaxZone?.Error?.Message ?? Strings.SomethingWentWrong;

                if (!string.IsNullOrWhiteSpace(errorMessage))
                {
                    errorMessage = System.Text.RegularExpressions.Regex.Replace(
                        errorMessage,
                        Strings.Priority,
                        Strings.RuleOrder,
                        System.Text.RegularExpressions.RegexOptions.IgnoreCase
                    );
                }
               _= ShowDialog(Strings.TaxZoneError, errorMessage ?? Strings.SomethingWentWrong, false, Strings.Ok, null);
            }
        }

        /// <summary>
        /// This method is used to create the tax zone details
        /// </summary>
        private async Task CreateTaxZoneAsync()
        {
            var selectedTaxZone = await TerminalData.DataApi.TaxZoneCreate(TaxZoneCreateUpdateRequest);

            if (selectedTaxZone?.IsSuccess == true)
            {
                OnCancel();
            } else
            {
                var errorMessage = selectedTaxZone?.Error?.Message ?? Strings.SomethingWentWrong;

                if (!string.IsNullOrWhiteSpace(errorMessage))
                {
                    errorMessage = System.Text.RegularExpressions.Regex.Replace(
                        errorMessage,
                        Strings.Priority,
                        Strings.RuleOrder,
                        System.Text.RegularExpressions.RegexOptions.IgnoreCase
                    );
                }
                _ = ShowDialog(Strings.TaxZoneError, errorMessage ?? Strings.SomethingWentWrong, false,Strings.Ok,null);
            }
        }

        /// <summary>
        /// This method is used to handle tab change event.
        /// </summary>
        private void OnTabChanged(int selectedIndex)
        {
          SelectedTab = selectedIndex;
            // Validate locations & rates before saving
            var locationsValid = TaxZoneLocationsComponent?.Validate() ?? true;
            var ratesValid = TaxZoneRatesComponent?.Validate() ?? true;
            var detailsValid = TaxZoneDetailsComponent?.Validate() ?? true;
            _detailsValidationAttempted = true;

            IsErrorOnLocations = !locationsValid;
            IsErrorOnRates = !ratesValid;
            IsErrorOnZoneDetails = !detailsValid;
        }

        /// <summary>
        /// Handles the cancel action by navigating back in browser history.
        /// If <paramref name="showCancelDialog"/> is true, shows a confirmation dialog before navigating back.
        /// Otherwise, navigates back immediately.
        /// </summary>
        /// <param name="showCancelDialog">Whether to show a confirmation dialog before navigating back. Default is true.</param>
        private async Task OnPrevious()
        {
            ValidateTabChange();
            StoreTabs?.SelectTabAsync(SelectedTab - 1);
        }

        /// <summary>
        /// Handles the next step action in the stepper, including validation.
        /// </summary>
        private async Task OnNext()
        {
            ValidateTabChange();
            StoreTabs?.SelectTabAsync(SelectedTab + 1);
        
        }

        /// <summary>
        /// Validates the current tab when changing tabs.
        /// </summary>
        private void ValidateTabChange()
        {
            if (SelectedTab == 0)
            {
                var detailsValid = TaxZoneDetailsComponent?.Validate() ?? true;
                IsErrorOnZoneDetails = !detailsValid;
                _detailsValidationAttempted = true;
            }
            else if (SelectedTab == 1)
            {
                var locationsValid = TaxZoneLocationsComponent?.Validate() ?? true;
                IsErrorOnLocations = !locationsValid;
            }
            else if (SelectedTab == 2)
            {
                var ratesValid = TaxZoneRatesComponent?.Validate() ?? true;
                IsErrorOnRates = !ratesValid;
            }
        }

    }
}
