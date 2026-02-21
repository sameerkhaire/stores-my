using Common.Utility.Models.Configs;
using Couchbase.Client.Transactions.DataModel;
using Microsoft.AspNetCore.Components;
using Microsoft.AspNetCore.Components.Web;
using Microsoft.Extensions.Options;
using MudBlazor;
using Nextended.Core.Extensions;
using StoreApi;
using StoreInterface.Models.Item;
using StoreInterface.Models.Trans;
using StoresUI.Shared.Resources;
using StoresUI.Shared.Utils;
using StoreUI.Pages.Components.Common;
using StoreUI.Pages.Pages.CommonComponents.DashboardLayout.ItemModifiers;
using System.ComponentModel.DataAnnotations;
using System.Globalization;
using System.Linq;
using System.Text.RegularExpressions;
using ApiModType = StoreInterface.Enums.ModifierType;
using UiModType = StoreUI.Pages.Pages.CommonComponents.DashboardLayout.ItemModifiers.ModifierType;

namespace StoreUI.Pages.Pages.CommonComponents.DashboardLayout
{
    public partial class AddToCartItemSelectionPopup
    {
        [CascadingParameter] private MudDialogInstance MudDialog { get; set; }

        [Parameter, Required] public required string Title { get; set; }
        [Parameter, Required] public required string Description { get; set; }
        public required List<string> ProductImages { get; set; } = new();

        [Inject] IOptions<ApiSettings>? ApiSettings { get; set; }

        [Parameter] public IList<TransactionItemOptionModel>? InitialOptions { get; set; }

        [Parameter, Required] public required Dictionary<string, List<string>> Varients { get; set; }
        [Parameter, Required] public int Quantity { get; set; }
        [Parameter, Required] public double Price { get; set; }           // base price from API (per-unit)
        public double SelectedItemPrice { get; set; }                      // TOTAL (unit * qty)

        [Parameter] public Dictionary<string, string> SelectedAttributes { get; set; } = new();
        [Parameter] public ItemModel Item { get; set; } = new();
        [Parameter] public bool ShowInfoOnly { get; set; }

        [Parameter] public bool IsEditMode { get; set; } = false;

        // Edit-context (from cart)
        [Parameter] public decimal? ExistingCartLinePrice { get; set; } // (legacy) line total if ever sent
        [Parameter] public decimal? ExistingCartUnitPrice { get; set; } // per-unit price stored in cart

        public ItemAttributeModel SelectedAtrributeItem { get; set; } = new();

        [Parameter] public int MaxQuantity { get; set; } = 999;

        public List<string> MainProductImages { get; set; } = new();
        public List<string> SelectedAttributeImages { get; set; } = new();
        public bool IsBusy { get; set; } = false;

        private decimal? UnitInput
        {
            get => _unitInput;
            set
            {
                if (_unitInput == value) return;   // ignore no-op
                _unitInput = value;
                OnUserUnitChanged(value);          // treat as user edit
            }
        }

        private bool _hasError;
        public bool HasError
        {
            get => _hasError;
            set { _hasError = value; InvokeAsync(StateHasChanged); }
        }

        private ModifiersPanel _modifiersRef;
        private DynamicAttributeSelector _attrRef;

        // === PRICING (auto) ===
        private decimal _unitPrice;                   // live unit from ModifiersPanel (variant + modifiers)
        private bool _sawFirstUnitFromModifiers;      // to do a one-time edit-lock check in edit flow

        private decimal? VariantUnitPriceDecimal =>
            !string.IsNullOrWhiteSpace(SelectedAtrributeItem?.ItemId)
                ? Convert.ToDecimal(SelectedAtrributeItem.Price ?? Convert.ToDecimal(Price))
                : Convert.ToDecimal(Price);

        // Variable price flag
        private bool IsVariablePrice => Item?.VariablePrice == true;

        // Unit input state (only visible/editable for variable-price)
        private decimal? _unitInput;      // numeric value driving totals
        private bool _unitLocked;         // becomes true once user edits unit in variable-price flow

        [Parameter] public string? Note { get; set; }
        private ItemDto _modItem = new();
        private string _unitText = string.Empty;          // what user sees/types
        private string _lastValidUnitText = string.Empty; // last valid text (used to snap back on invalid)
        private bool _isEditingUnit = false;              // focus state to decide formatting

        /// <summary>
        /// Public bind target for MudTextField. Rejects invalid chars instantly and keeps UnitInput synced.
        /// </summary>
        public string UnitText
        {
            get => _unitText;
            set
            {
                // Allow empty or numeric with optional single decimal point and partial decimals
                if (string.IsNullOrEmpty(value) || Regex.IsMatch(value, AppStrings.AllowedSignedPricePattern))
                {
                    _unitText = value;
                    _lastValidUnitText = value;

                    if (decimal.TryParse(value, NumberStyles.AllowDecimalPoint, CultureInfo.InvariantCulture, out var parsed))
                    {
                        // This goes through UnitInput setter -> locks + recomputes totals
                        UnitInput = parsed;
                    }
                    else
                    {
                        // Empty or ".", unlock back to auto pricing
                        _unitLocked = false;
                        _unitInput = null;
                        RecomputeTotal();
                    }
                }
                else
                {
                    // Reject immediately: revert to last valid text and re-render
                    _unitText = _lastValidUnitText;
                    InvokeAsync(StateHasChanged);
                }
            }
        }

        protected async override Task OnInitializedAsync()
        {
            await SetupDetails();
            await PrefillFromEditAsync();

            // Apply initial attribute selection once
            await InvokeAsync(() => _attrRef?.ApplyInitialSelection(SelectedAttributes));

            // show formatted 2-decimal when not editing
            SyncUnitTextFromUnit(showTwoDecimals: true);

            StateHasChanged();
        }

        /// <summary>
        /// Compute current "auto" unit price: modifiers/live each if available, else variant/base.
        /// </summary>
        private decimal CurrentAutoUnit()
        {
            if (_unitPrice > 0m) return _unitPrice;
            if (!string.IsNullOrWhiteSpace(SelectedAtrributeItem?.ItemId))
                return Convert.ToDecimal(SelectedAtrributeItem.Price ?? Convert.ToDecimal(Price));
            return Convert.ToDecimal(Price);
        }

        /// <summary>
        /// Keep the unit input in sync when NOT locked (variable-price only).
        /// </summary>
        private void SyncUnitInputFromAuto()
        {
            if (!IsVariablePrice || _unitLocked) return;
            _unitInput = CurrentAutoUnit();
        }

        /// <summary>
        /// Keep the TEXT in sync with the current unit value (avoid while actively typing).
        /// </summary>
        private void SyncUnitTextFromUnit(bool showTwoDecimals)
        {
            if (!IsVariablePrice || _isEditingUnit) return;

            if (_unitInput.HasValue)
            {
                _unitText = _unitInput.Value.ToString(showTwoDecimals ? "0.00" : "0.##", CultureInfo.InvariantCulture);
                _lastValidUnitText = _unitText;
            }
            else
            {
                _unitText = string.Empty;
                _lastValidUnitText = string.Empty;
            }
        }

        /// <summary>
        /// Recompute TOTAL from either locked unit or current auto unit.
        /// </summary>
        private void RecomputeTotal()
        {
            var unit = (_unitLocked && IsVariablePrice && _unitInput.HasValue)
                       ? _unitInput.Value
                       : CurrentAutoUnit();

            SelectedItemPrice = (double)(unit * Math.Max(1, Quantity));
            StateHasChanged();
        }

        /// <summary>
        /// Edit preload: If we have a per-unit from cart, compare to computed auto unit (rounded);
        /// equal => unlocked (follow auto), different => lock to the cart unit.
        /// </summary>
        private void TryApplyEditLockIfNeeded()
        {
            if (!IsEditMode || !IsVariablePrice || !ExistingCartUnitPrice.HasValue) return;
            if (_sawFirstUnitFromModifiers) return; // apply only once, after we have a first computed unit

            decimal Round2(decimal v) => Math.Round(v, 2, MidpointRounding.AwayFromZero);

            var auto = Round2(CurrentAutoUnit());
            var cart = Round2(ExistingCartUnitPrice.Value);

            if (auto == cart)
            {
                _unitLocked = false;
                _unitInput = auto;
            }
            else
            {
                _unitLocked = true;
                _unitInput = cart;
            }

            // Reflect to total and text now that lock decision is known
            RecomputeTotal();
            SyncUnitTextFromUnit(showTwoDecimals: true);

            _sawFirstUnitFromModifiers = true;
        }

        /// <summary>
        /// Prefills the popup from edit context + first computed prices.
        /// </summary>
        private async Task PrefillFromEditAsync()
        {
            try
            {
                if (Quantity <= 0) Quantity = 1;

                if (SelectedAttributes != null && SelectedAttributes.Count > 0
                    && Item?.ItemAttributes?.Count > 0)
                {
                    var match = Item.ItemAttributes.FirstOrDefault(attr =>
                    {
                        if (attr.Attributes == null) return false;
                        foreach (var kv in SelectedAttributes)
                        {
                            if (!attr.Attributes.TryGetValue(kv.Key, out var v) ||
                                !string.Equals(v, kv.Value, StringComparison.Ordinal))
                                return false;
                        }
                        return true;
                    });

                    if (match != null)
                    {
                        SelectedAtrributeItem = match;
                        MaxQuantity = match.Quantity ?? 999;

                        SelectedAttributeImages.Clear();
                        if (match.ImageIds?.Count > 0)
                        {
                            await GetImages(match.ImageIds, false);
                            ProductImages = SelectedAttributeImages.Concat(MainProductImages).ToList();
                        }
                    }
                }

                // Initial total with variant/base (modifiers panel will refine via OnUnitPriceChanged)
                var unit = CurrentAutoUnit();
                SelectedItemPrice = (double)(unit * Quantity);

                // For variable price, seed numeric input from auto (may be overridden by edit-lock later)
                SyncUnitInputFromAuto();
            }
            catch
            {
                // keep UI usable
            }
        }

        protected override Task OnAfterRenderAsync(bool firstRender)
        {
            if (firstRender)
                _modifiersRef?.ForceRecalculatePrice(); // kicks OnUnitPriceChanged -> TryApplyEditLockIfNeeded
            return Task.CompletedTask;
        }

        private async Task SetupDetails()
        {
            Title = Item.Active ? Item.Name : $"{Item.Name} ({Strings.InActive})";
            Description = Item.Description;

            _modItem = MapItemToModifiers(Item);

            MainProductImages.Clear();
            SelectedAttributeImages.Clear();
            if (Item.ImageIds != null && Item.ImageIds.Count > 0)
            {
                await GetImages(Item.ImageIds.Clone(), true);
                ProductImages = SelectedAttributeImages.Concat(MainProductImages).ToList();
            }
        }

        private Task GetImages(List<string> imagesIds, bool isProductImages)
        {
            if (imagesIds == null || imagesIds.Count == 0) return Task.CompletedTask;

            var baseUrl = TerminalData.DataApi.BaseUrl;

            if (isProductImages)
                MainProductImages.AddRange(imagesIds.Select(id => Utilities.GenerateImageUrlfromId(baseUrl, id)));
            else
                SelectedAttributeImages.AddRange(imagesIds.Select(id => Utilities.GenerateImageUrlfromId(baseUrl, id)));

            return Task.CompletedTask;
        }

        /// <summary>
        /// Variant changed: update images, unit (auto), then total; unit input & text follow unless locked.
        /// </summary>
        private async Task HandleSelectedItem(ItemAttributeModel? selected)
        {
            if (selected is null) return;

            SelectedAtrributeItem = selected;
            MaxQuantity = SelectedAtrributeItem.Quantity ?? 999;

            // Ask modifiers to recompute unit (ensures same-price-variant transitions still recalc)
            _modifiersRef?.ForceRecalculatePrice();

            // Images
            SelectedAttributeImages.Clear();
            if (SelectedAtrributeItem.ImageIds?.Count > 0)
                await GetImages(SelectedAtrributeItem.ImageIds, false);

            ProductImages = SelectedAttributeImages.Concat(MainProductImages).ToList();

            // If not locked, mirror auto unit into numeric + text; then recompute total
            if (!IsVariablePrice || !_unitLocked)
            {
                SyncUnitInputFromAuto();
                SyncUnitTextFromUnit(showTwoDecimals: !_isEditingUnit);
            }

            RecomputeTotal();
        }

        /// <summary>
        /// Modifiers panel emits new unit (variant + modifiers). This is the authoritative "auto" unit.
        /// </summary>
        private Task OnUnitPriceChanged(decimal unit)
        {
            _unitPrice = unit;

            // First unit seen from modifiers in edit mode? Decide lock now.
            if (IsEditMode && IsVariablePrice && !_sawFirstUnitFromModifiers)
            {
                TryApplyEditLockIfNeeded();
                // If we decided above, SelectedItemPrice & text already updated.
                return Task.CompletedTask;
            }

            // If NOT locked, keep input & text in sync with auto unit and update TOTAL.
            if (!IsVariablePrice || !_unitLocked)
            {
                SyncUnitInputFromAuto();
                SyncUnitTextFromUnit(showTwoDecimals: !_isEditingUnit);
                RecomputeTotal();
            }

            return Task.CompletedTask;
        }

        /// <summary>
        /// Stepper -> quantity changed. TOTAL should always be unit * qty.
        /// </summary>
        private void OnStepperValueChanged(int value)
        {
            Quantity = Math.Max(1, value);
            RecomputeTotal();
        }

        /// <summary>
        /// Numeric value changed (via text parsing). Edit => lock; clearing => unlock back to auto.
        /// </summary>
        private void OnUserUnitChanged(decimal? val)
        {
            if (!IsVariablePrice) return;

            _unitInput = val;
            _unitLocked = val.HasValue;
            RecomputeTotal();
        }

        /// <summary>
        /// Always send a per-unit price when variable price is enabled:
        /// - If user edited the unit input -> send the locked value.
        /// - If not edited -> send the current auto-calculated unit (variant + modifiers).
        /// </summary>
        private decimal? ResolveVariablePriceToSend()
        {
            if (!IsVariablePrice) return null;

            var unitToSend = (_unitLocked && _unitInput.HasValue)
                ? _unitInput.Value
                : CurrentAutoUnit();

            return Math.Round(unitToSend, 2, MidpointRounding.AwayFromZero);
        }

        private void Cancel() => MudDialog.Close(DialogResult.Cancel());

        private void AddToCart()
        {
            if (HasError) return;
            if (_modifiersRef != null && !_modifiersRef.ValidateOrAssumeInitialValid())
                return;

            var selections = _modifiersRef?.GetSelections() ?? new List<SelectionDto>();

            var modifierOptions = ToModifierOptions(
                selections,
                InitialOptions,
                unchangedEdit: _modifiersRef?.IsUnchangedEdit() == true,
                textGroupsDirty: _modifiersRef?.IsAnyTextGroupDirty() == true,
                dirtyGroups: _modifiersRef?.GetDirtyGroupIds() ?? Array.Empty<string>());

            var variantItemId = !string.IsNullOrWhiteSpace(SelectedAtrributeItem?.ItemId)
                ? SelectedAtrributeItem!.ItemId
                : (Item.ItemId ?? string.Empty);

            List<CartItemModifierOption>? selectedModifiers = null;
            if (modifierOptions.Count > 0) selectedModifiers = modifierOptions;
            else if (Item.ModifierGroups != null && Item.ModifierGroups.Any()) selectedModifiers = new();

            var upd = new CartItemUpdate
            {
                ItemId = variantItemId,
                Quantity = Quantity,
                ModifierOptions = selectedModifiers,
                Note = Note ?? string.Empty
            };

            // Always send per-unit price for variable-price items (whether locked or auto) so API includes modifiers.
            var unitOverride = ResolveVariablePriceToSend();
            if (unitOverride.HasValue)
                upd.Price = unitOverride.Value;

            var req = new CartItemsUpdatesRequest
            {
                Items = new List<CartItemUpdate> { upd },
                DiscountCode = string.Empty
            };

            MudDialog?.Close(DialogResult.Ok(req));
        }

        private async void OnStepperValidationChanged(bool value)
        {
            HasError = value;
            await InvokeAsync(StateHasChanged);
        }

        // ====== Focus handlers for text field ======
        private void HandleUnitFocus(FocusEventArgs _)
        {
            _isEditingUnit = true;
            // show compact (no forced trailing zeros) while typing
            if (_unitInput.HasValue)
            {
                var compact = _unitInput.Value.ToString("0.##", CultureInfo.InvariantCulture);
                if (compact != _unitText)
                {
                    _unitText = compact;
                    _lastValidUnitText = compact;
                    InvokeAsync(StateHasChanged);
                }
            }
        }

        private void HandleUnitBlur(FocusEventArgs _)
        {
            _isEditingUnit = false;

            // Empty/invalid => fall back to auto (unlocked) and format 2 decimals
            if (string.IsNullOrWhiteSpace(_unitText) || !Regex.IsMatch(_unitText, AppStrings.AllowedSignedPricePattern) ||
                !decimal.TryParse(_unitText, NumberStyles.AllowDecimalPoint, CultureInfo.InvariantCulture, out var parsed))
            {
                _unitLocked = false;
                SyncUnitInputFromAuto();
                RecomputeTotal();
                SyncUnitTextFromUnit(showTwoDecimals: true);
                return;
            }

            // Valid number: round to 2 and show 2 decimals
            var rounded = Math.Round(parsed, 2, MidpointRounding.AwayFromZero);
            UnitInput = rounded; // updates total & locks
            _unitText = rounded.ToString("0.00", CultureInfo.InvariantCulture);
            _lastValidUnitText = _unitText;
            InvokeAsync(StateHasChanged);
        }

        private static ItemDto MapItemToModifiers(ItemModel item)
        {
            var dto = new ItemDto
            {
                ItemId = item.ItemId ?? string.Empty,
                Name = item.Name ?? string.Empty,
                BasePrice = Convert.ToDecimal(item.Price)
            };

            if (item.ModifierGroups == null) return dto;

            foreach (var mg in item.ModifierGroups)
            {
                var section = new ModifierSectionDto
                {
                    SectionId = mg.GroupId,
                    Name = mg.Name,
                    Description = mg.Description
                };

                if (mg.Modifiers != null)
                {
                    foreach (var m in mg.Modifiers)
                    {
                        UiModType type = m.Type switch
                        {
                            ApiModType.Single => UiModType.Single,
                            ApiModType.Multi => UiModType.Multi,
                            ApiModType.Text => UiModType.Textbox,
                            _ => UiModType.Single
                        };

                        var group = new ModifierGroupDto
                        {
                            GroupId = m.ModifierId ?? Guid.NewGuid().ToString(),
                            Name = m.Name ?? string.Empty,
                            Description = null,
                            Type = type,
                            Required = m.Required,
                            SelectionLimit = (type == UiModType.Single) ? null : m.MultiSelectLimit
                        };

                        if (m.Options != null)
                        {
                            foreach (var o in m.Options)
                            {
                                group.Options.Add(new ModifierOptionDto
                                {
                                    OptionId = o.OptionId ?? Guid.NewGuid().ToString(),
                                    Label = o.Name ?? string.Empty,
                                    PriceImpact = Convert.ToDecimal(o.Price),
                                    IsDefault = o.Default,
                                    MaxLength = o.MaxLength
                                });
                            }
                        }

                        section.Groups.Add(group);
                    }
                }

                dto.Sections.Add(section);
            }

            return dto;
        }

        private static List<CartItemModifierOption> ToModifierOptions(
            List<SelectionDto> selections,
            IList<TransactionItemOptionModel>? initialOptions,
            bool unchangedEdit,
            bool textGroupsDirty,
            IReadOnlyCollection<string> dirtyGroups)
        {
            var result = new List<CartItemModifierOption>();
            var currentChoiceByGroup = selections
                .Where(s => s.Type != ModifierType.Textbox)
                .ToDictionary(
                    s => s.GroupId,
                    s => (s.OptionIds ?? new List<string>())
                            .Select(id => (id ?? string.Empty).Trim())
                            .Where(id => id.Length > 0)
                            .Distinct(StringComparer.Ordinal)
                            .ToList(),
                    StringComparer.Ordinal);

            var initialChoiceByGroup = new Dictionary<string, List<string>>(StringComparer.Ordinal);
            var initialText = new Dictionary<string, string>(StringComparer.Ordinal);

            if (initialOptions is { Count: > 0 })
            {
                foreach (var o in initialOptions)
                {
                    var gid = (o.ModifierId ?? string.Empty).Trim();
                    var opt = (o.OptionId ?? string.Empty).Trim();
                    var txt = (o.TextValue ?? string.Empty).Trim();

                    if (gid.Length == 0 || opt.Length == 0) continue;

                    if (txt.Length > 0)
                    {
                        initialText[opt] = txt;
                    }
                    else
                    {
                        if (!initialChoiceByGroup.TryGetValue(gid, out var list))
                        {
                            list = new List<string>();
                            initialChoiceByGroup[gid] = list;
                        }
                        if (!list.Contains(opt, StringComparer.Ordinal))
                            list.Add(opt);
                    }
                }
            }

            var allChoiceGroups = new HashSet<string>(currentChoiceByGroup.Keys, StringComparer.Ordinal);
            foreach (var key in initialChoiceByGroup.Keys) allChoiceGroups.Add(key);

            foreach (var groupId in allChoiceGroups)
            {
                List<string>? toSend = null;

                if (currentChoiceByGroup.TryGetValue(groupId, out var curIds) && curIds.Count > 0)
                {
                    toSend = curIds;
                }
                else
                {
                    var untouchedGroup = !dirtyGroups.Contains(groupId);
                    if ((unchangedEdit || untouchedGroup) && initialChoiceByGroup.TryGetValue(groupId, out var initIds) && initIds.Count > 0)
                        toSend = initIds;
                }

                if (toSend != null)
                {
                    foreach (var id in toSend)
                        result.Add(new CartItemModifierOption { OptionId = id, TextValue = string.Empty });
                }
            }

            var currentText = new Dictionary<string, string>(StringComparer.Ordinal);
            foreach (var s in selections.Where(x => x.Type == ModifierType.Textbox))
            {
                if (s.TextEntries == null) continue;
                foreach (var te in s.TextEntries)
                {
                    var optId = (te.OptionId ?? string.Empty).Trim();
                    if (optId.Length == 0) continue;
                    currentText[optId] = (te.Value ?? string.Empty).Trim();
                }
            }

            var allTextIds = new HashSet<string>(currentText.Keys, StringComparer.Ordinal);
            foreach (var k in initialText.Keys) allTextIds.Add(k);

            foreach (var optId in allTextIds)
            {
                var curHas = currentText.TryGetValue(optId, out var curVal);
                var initHas = initialText.TryGetValue(optId, out var initVal);

                string toSend = string.Empty;

                if (unchangedEdit)
                {
                    toSend = !string.IsNullOrWhiteSpace(curVal) ? curVal : (initHas ? initVal : string.Empty);
                }
                else
                {
                    if (curHas)
                    {
                        if (!string.IsNullOrWhiteSpace(curVal))
                            toSend = curVal;
                        else if (!textGroupsDirty && initHas && !string.IsNullOrWhiteSpace(initVal))
                            toSend = initVal;
                    }
                    else
                    {
                        if (!textGroupsDirty && initHas && !string.IsNullOrWhiteSpace(initVal))
                            toSend = initVal;
                    }
                }

                if (!string.IsNullOrWhiteSpace(toSend))
                    result.Add(new CartItemModifierOption { OptionId = optId, TextValue = toSend });
            }

            result = result
                .GroupBy(m => ((m.OptionId ?? "").Trim(),
                               (m.TextValue ?? "").Trim().ToUpperInvariant()))
                .Select(g => g.First())
                .ToList();

            return result;
        }
    }

    public class AttributesModel
    {
        public Dictionary<string, string>? SelectedAttributes { get; set; }
    }
}