using EmbeddedApiInterface.Service;
using Microsoft.AspNetCore.Components;
using Microsoft.AspNetCore.Components.Web;
using MudBlazor;
using StoreApi;
using StoreInterface.Enums;
using StoreInterface.Models.Permission;
using StoreInterface.Models.Role;
using StoresUI.Shared.Resources;
using StoreUI.Pages.Navigation;
using StoreUI.Pages.Services;

namespace StoreUI.Pages.Pages.Settings.UserRole
{
    public partial class UserRolesAddEditPage
    {
        [Inject] private NavigationManager Nav { get; set; } = default!;
        [Inject] private RoleEditCreateState EditState { get; set; } = default!;
        [Inject] private IDialogService Dialogs { get; set; } = default!;

        protected string Title;
        protected bool IsEdit;
        protected string RoleName { get; set; } = "";
        protected string Description { get; set; } = "";

        protected string? TopError;

        public RoleModel? SelectedRoleToCopyFrom { get; set; }

        protected List<UiCategory> Categories { get; } = new();
        protected HashSet<string> SelectedPermissions { get; set; } = new(StringComparer.Ordinal);

        protected bool ShowPermissionBlockError;
        private bool _saving;
        private RoleModel? _original;

        private bool _nameTouched;

        /// <summary>
        /// Marks the role-name field as touched so inline validation can display.
        /// </summary>
        /// <param name="_">Unused focus event args.</param>
        protected void OnRoleNameBlur(FocusEventArgs e)
        {
            _nameTouched = true;
            _ = InvokeAsync(StateHasChanged);
        }

        // --- Duplicate-name helpers ---
        private readonly List<RoleModel> RoleItemSource = new();

        /// <summary>
        /// Normalizes a role name for duplicate comparisons (null-safe trim).
        /// </summary>
        private static string NormalizeName(string? s) => (s ?? string.Empty).Trim();

        /// <summary>
        /// Checks if a role name already exists in the locally cached role list.
        /// </summary>
        /// <param name="candidate">Candidate role name.</param>
        /// <param name="excludeRoleId">Optional RoleId to exclude (e.g., current editing role).</param>
        /// <returns>True if a different role with the same name exists (case-insensitive), otherwise false.</returns>
        private bool NameExists(string candidate, string? excludeRoleId = null)
        {
            var norm = NormalizeName(candidate);
            if (string.IsNullOrEmpty(norm)) return false;

            return RoleItemSource.Any(r =>
                !string.Equals(r.RoleId ?? "", excludeRoleId ?? "", StringComparison.Ordinal) &&
                string.Equals(NormalizeName(r.Name), norm, StringComparison.OrdinalIgnoreCase));
        }

        /// <summary>
        /// Determines whether the current RoleName would duplicate another role (ignoring the original name when editing).
        /// </summary>
        private bool IsDuplicateAgainstOthers()
        {
            if (IsEdit && string.Equals(NormalizeName(RoleName), NormalizeName(_original?.Name), StringComparison.OrdinalIgnoreCase))
                return false;

            var excludeId = IsEdit ? _original?.RoleId : null;
            return NameExists(RoleName, excludeId);
        }

        protected bool RoleNameHasError =>
            _nameTouched && (string.IsNullOrWhiteSpace(RoleName) || IsDuplicateAgainstOthers());

        protected string? RoleNameErrorText =>
            string.IsNullOrWhiteSpace(RoleName)
                ? Strings.RoleNameRequired
                : (IsDuplicateAgainstOthers() ? Strings.RoleNameMustBeUnique : null);

        protected bool IsReadOnly { get; private set; }

        /// <summary>
        /// Initializes page state after authentication: determines edit/view mode, pre-fills data if editing,
        /// computes read-only state based on tenant ownership, and loads permissions and role list.
        /// </summary>
        protected override async Task OnAuthenticatedInitializedAsync()
        {
            SetLoading();
            IsEdit = EditState.IsEdit;

            if (IsEdit)
            {
                if (EditState.Prefill is null)
                {
                    Nav.NavigateTo(Routes.UserRole.UserRoleListing);
                    return;
                }

                _original = EditState.Prefill;
                RoleName = _original?.Name?.Trim() ?? "";
                Description = _original?.Description ?? "";
                if (_original?.Permissions != null)
                    SelectedPermissions = new HashSet<string>(_original.Permissions.Select(p => p.ToString()), StringComparer.Ordinal);

                var localTenant = TerminalData.LocalTerminalConfig.TenantId ?? string.Empty;
                IsReadOnly = !string.IsNullOrEmpty(_original?.TenantId) && _original.TenantId != localTenant;
            }
            else
            {
                IsReadOnly = false;
            }

            Title = IsReadOnly ? Strings.ViewRole : (IsEdit ? Strings.EditRole : Strings.AddNewRole);

            await LoadPermissionsAsync();
            await GetRolesList();
            SetLoading(false);
        }

        /// <summary>
        /// Loads the full permission tree from the API and maps it into UI categories/groups/actions.
        /// Preserves server-provided ordering and recalculates tri-state checkboxes.
        /// </summary>
        protected async Task LoadPermissionsAsync()
        {
            Categories.Clear();

            ResponseWrapper<List<PermissionModel>> resp = await TerminalData.DataApi.PermissionGetAll();
            if (resp.IsError) return;

            var list = resp.Data ?? new List<PermissionModel>();

            var categoryOrder = list.Select(x => x.Category).Distinct().ToList();

            foreach (var catName in categoryOrder)
            {
                var uiCat = new UiCategory(catName) { Expanded = true };

                foreach (var grp in list.Where(x => x.Category == catName))
                {
                    var uiGrp = new UiGroup(grp.Group) { Key = $"{catName}|{grp.Group}" };

                    int idx = 0;
                    foreach (var act in grp.Actions.OrderBy(a => a.Order))
                    {
                        var uiAct = new UiAction(act.Permission.ToString(), act.Action)
                        { Key = $"{catName}|{grp.Group}|{act.Permission}|{idx++}" };

                        uiGrp.Actions.Add(uiAct);
                    }

                    uiCat.Groups.Add(uiGrp);
                }

                Categories.Add(uiCat);
            }

            RecalcAllStates();
            _ = InvokeAsync(StateHasChanged);
        }

        /// <summary>
        /// Copies permissions from the selected role into the current selection model.
        /// </summary>
        private async Task OnClickOfCopyButton()
        {
            if (SelectedRoleToCopyFrom is null) return;

            var copied = SelectedRoleToCopyFrom.Permissions?.Select(p => p.ToString()) ?? Array.Empty<string>();
            SelectedPermissions = new HashSet<string>(copied, StringComparer.Ordinal);

            RecalcAllStates();
            SelectedRoleToCopyFrom = null;
            await InvokeAsync(StateHasChanged);
        }

        /// <summary>
        /// Toggles all actions within a category to selected/unselected based on current tri-state value.
        /// Ignored in read-only mode.
        /// </summary>
        protected void ToggleCategory(UiCategory cat, bool? value)
        {
            if (IsReadOnly) return;
            var target = cat.CheckState != true;
            foreach (var g in cat.Groups)
                foreach (var a in g.Actions)
                    SetAction(a.Permission, target);
            RecalcAllStates();
            _ = InvokeAsync(StateHasChanged);
        }

        /// <summary>
        /// Toggles all actions within a group to selected/unselected based on current tri-state value.
        /// Ignored in read-only mode.
        /// </summary>
        protected void ToggleGroup(UiCategory cat, UiGroup grp, bool? value)
        {
            if (IsReadOnly) return;
            var target = grp.CheckState != true;
            foreach (var a in grp.Actions)
                SetAction(a.Permission, target);
            RecalcAllStates();
            _ = InvokeAsync(StateHasChanged);
        }

        /// <summary>
        /// Toggles a single action on/off.
        /// Ignored in read-only mode.
        /// </summary>
        protected void ToggleAction(UiCategory cat, UiGroup grp, UiAction act, bool value)
        {
            if (IsReadOnly) return;
            SetAction(act.Permission, value);
            RecalcAllStates();
            _ = InvokeAsync(StateHasChanged);
        }

        /// <summary>
        /// Adds/removes a permission key to/from the selected-permissions set.
        /// </summary>
        private void SetAction(string perm, bool on)
        {
            if (on) SelectedPermissions.Add(perm);
            else SelectedPermissions.Remove(perm);
        }

        /// <summary>
        /// Recomputes tri-state values for all groups and categories based on current leaf selections.
        /// </summary>
        private void RecalcAllStates()
        {
            foreach (var cat in Categories)
            {
                foreach (var grp in cat.Groups)
                {
                    var total = grp.Actions.Count;
                    var on = grp.Actions.Count(a => SelectedPermissions.Contains(a.Permission));

                    grp.CheckState = total == 0 ? false
                        : on == 0 ? false
                        : on == total ? true
                        : (bool?)null;
                }

                var cTotal = cat.Groups.Sum(g => g.Actions.Count);
                var cOn = cat.Groups.Sum(g => g.Actions.Count(a => SelectedPermissions.Contains(a.Permission)));

                cat.CheckState = cTotal == 0 ? false
                    : cOn == 0 ? false
                    : cOn == cTotal ? true
                    : (bool?)null;
            }
        }

        /// <summary>
        /// Validates inputs, enforces local duplicate-name rule, maps selections to the API model,
        /// and calls RoleCreate/RoleUpdate. No-ops in read-only mode.
        /// </summary>
        protected async Task SaveAsync()
        {
            if (IsReadOnly) return;
            if (_saving) return;
            _saving = true;

            try
            {
                TopError = null;
                ShowPermissionBlockError = false;

                // ensure inline "required" shows even if user didn't focus the field
                _nameTouched = true;
                await InvokeAsync(StateHasChanged);

                RoleName = (RoleName ?? string.Empty).Trim();

                if (string.IsNullOrWhiteSpace(RoleName))
                    return;

                if (IsDuplicateAgainstOthers())
                {
                    await ShowDialog(Strings.DuplicateName, Strings.RoleNameMustBeUnique, false, Strings.Ok, null);
                    return;
                }

                if (SelectedPermissions.Count == 0)
                {
                    ShowPermissionBlockError = true;
                    return;
                }

                var perms = new HashSet<Permission>();
                foreach (var p in SelectedPermissions)
                {
                    if (Enum.TryParse<Permission>(p, out var e))
                        perms.Add(e);
                    else
                        perms.Add(Permission.Default);
                }

                var req = new RoleCreateUpdateRequest
                {
                    RoleId = IsEdit ? (_original?.RoleId ?? "") : "",
                    Name = RoleName,
                    Description = Description ?? "",
                    Active = true,
                    Permissions = perms
                };
                SetLoading(true);

                ResponseWrapper<RoleModel> resp = IsEdit
                    ? await TerminalData.DataApi.RoleUpdate(req)
                    : await TerminalData.DataApi.RoleCreate(req);
                
                SetLoading(false);

                if (resp.IsError)
                {
                    TopError = resp.Error?.Message ?? Strings.SomethingWentWrong;
                    await ShowDialog(Strings.Error, TopError, false, Strings.Ok, null);
                    _ = InvokeAsync(StateHasChanged);
                    return;
                }
                else
                {
                    EditState.SetForCreate();
                    Nav.NavigateTo(Routes.UserRole.UserRoleListing);
                }
            }
            finally
            {
                _saving = false;
            }
        }

        /// <summary>
        /// Navigates back to the listing. If there are unsaved changes, prompts the user first.
        /// </summary>
        protected async void Cancel()
        {
            if (IsDirty())
            {
                bool result = await ShowDialog(Strings.ChangesNotSavedTitle, Strings.ChangesNotSavedMsg, true, Strings.KeepEditing, Strings.DiscardChanges);
                if (!result)
                    Nav.NavigateTo(Routes.UserRole.UserRoleListing);
            }
            else
            {
                Nav.NavigateTo(Routes.UserRole.UserRoleListing);
            }
        }

        /// <summary>
        /// Loads the full list of roles for duplicate-name checks and "copy-from" options.
        /// </summary>
        private async Task GetRolesList()
        {
            try
            {
                ResponseWrapper<List<RoleModel>> responseWrapper = await TerminalData.DataApi.RoleGet(new RoleSearchRequest()
                {
                    ReturnCount = true,
                    Limit = int.MaxValue,
                    Order = 1,
                    IncludeInactive = true,
                    SearchBy = string.Empty,
                    IncludeGlobal = true
                }, true);

                if (responseWrapper.IsSuccess && responseWrapper.Data?.Any() == true)
                {
                    RoleItemSource.Clear();
                    RoleItemSource.AddRange(responseWrapper.Data);
                    await InvokeAsync(StateHasChanged);
                }
            }
            catch (Exception ex)
            {
                Console.WriteLine(ex.ToString());
            }
        }

        /// <summary>
        /// Indicates whether the form has unsaved changes compared with the original values.
        /// </summary>
        private bool IsDirty()
        {
            if (!IsEdit)
                return !string.IsNullOrWhiteSpace(RoleName)
                       || !string.IsNullOrWhiteSpace(Description)
                       || SelectedPermissions.Count > 0;

            var originalName = _original?.Name?.Trim() ?? "";
            var originalDesc = _original?.Description ?? "";
            var origPerms = new HashSet<string>(_original?.Permissions?.Select(p => p.ToString()) ?? Array.Empty<string>(), StringComparer.Ordinal);

            return !string.Equals(originalName, RoleName?.Trim() ?? "", StringComparison.Ordinal)
                   || !string.Equals(originalDesc, Description ?? "", StringComparison.Ordinal)
                   || !origPerms.SetEquals(SelectedPermissions);
        }

        protected sealed record UiCategory(string Name)
        {
            public string Key { get; init; } = Name;
            public bool Expanded { get; set; } = true;
            public bool? CheckState { get; set; }
            public List<UiGroup> Groups { get; } = new();
        }

        protected sealed record UiGroup(string Name)
        {
            public string Key { get; init; } = Guid.NewGuid().ToString("N");
            public bool? CheckState { get; set; }
            public List<UiAction> Actions { get; } = new();
        }

        protected sealed record UiAction(string Permission, string Label)
        {
            public string Key { get; init; } = Guid.NewGuid().ToString("N");
        }
    }
}
