using Common.Utility.Comparers.Drawer;
using Common.Utility.Models.Drawer.EditDrawer;
using Common.Utility.Utils.Busy;
using Microsoft.AspNetCore.Components;
using MudBlazor;
using Nextended.Core.DeepClone;
using StoreApi;
using StoreInterface.Enums;
using StoreInterface.Models.Drawer;
using StoresUI.Shared.Resources;
using StoresUI.Shared.Utils;
using StoresUI.Shared.Validator.Drawer;
using StoreUI.Pages.Pages.CommonComponents;

namespace StoreUI.Pages.Pages.Drawer.ManageDrawers;

public enum EditDrawerDialogMode
{
    None,
    View,
    Edit
}

public partial class EditDrawerDialog : ComponentBase, IDisposable
{
    #region Fields

    private CashierStateComparer _cashierStateComparer = new();

    private CashierState _initialCashierState = new();

    private CashierStateValidator _cashierStateValidatior = new();

    private string? _reasonForChangeError;

    #endregion

    #region Injections

    /// <summary>
    /// Injected BusyState service used to coordinate and track busy/loading state for the component.
    /// </summary>
    [Inject]
    private BusyState? BusyState { get; set; }

    /// <summary>
    /// The dialog service for displaying dialogs.
    /// </summary>
    [Inject]
    public IDialogService? DialogService { get; set; }

    /// <summary>
    /// Service for handling page navigation within the application.
    /// </summary>
    [Inject]
    protected NavigationManager? NavigationManager { get; set; }

    #endregion

    #region Parameters

    [CascadingParameter] public MudDialogInstance? MudDialog { get; set; }

    /// <summary>
    /// Gets or sets the drawer model to be edited.
    /// </summary>
    [Parameter, EditorRequired] public DrawerModel Drawer { get; set; }

    /// <summary>
    /// Gets or sets the mode of the edit drawer dialog. see <see cref="EditDrawerDialogMode"/>.
    /// </summary>
    [Parameter] public EditDrawerDialogMode Mode { get; set; } = EditDrawerDialogMode.View;

    #endregion

    #region Properties

    /// <summary>
    /// Gets or sets a value indicating whether the dialog is loading.
    /// </summary>
    private bool IsLoading => BusyState?.IsBusy ?? false;

    /// <summary>
    /// Gets a value indicating whether the drawer can be closed in the current view mode.
    /// </summary>
    private bool CanCloseDrawer => Mode == EditDrawerDialogMode.Edit && Drawer.Open;

    /// <summary>
    /// Gets a value indicating whether the current user can edit the drawer in the dialog.
    /// </summary>
    private bool CanEditDrawer => Mode == EditDrawerDialogMode.View && HasDrawerEditPermission();

    /// <summary>
    /// Cashier state for managing the drawer edit process.
    /// </summary>
    private CashierState CashierState { get; set; } = new();

    #endregion

    private async Task Close()
    {
        if (!_cashierStateComparer.Equals(_initialCashierState, CashierState))
            await ShowUnsavedChangesDialog();
        else
            MudDialog?.Cancel();
    }

    /// <summary>
    /// Confirms the drawer edit operation.
    /// </summary>
    private async Task ConfirmAsync()
    {
        if (Mode == EditDrawerDialogMode.View)
            return;

        if (!Validate())
            return;

        await BusyExtension.IsBusyFor(BusyState, async () =>
        {
            var recordedDiff = (CashierState.RecordedCash + CashierState.RecordedCheck) -
                               (Drawer.CloseCash.GetValueOrDefault(0m) + Drawer.CloseCheck.GetValueOrDefault(0m));

            var overShort = Drawer.OverShort + recordedDiff;

            var closeAmount = Drawer.CloseAmount;
            if (Drawer.CloseAmount.HasValue)
                closeAmount += recordedDiff;

            var request = new DrawerEditRequest
            {
                DrawerId = Drawer.DrawerId,
                CloseAmount = closeAmount,
                CloseCheck = CashierState.RecordedCheck,
                CloseCash = CashierState.RecordedCash,
                OpenAmount = CashierState.TillAmount,
                Note = CashierState.ReasonForChange,
                OverShort = overShort
            };

            var response = await TerminalData.DataApi.DrawerEdit(request);

            if (response.IsError)
            {
                await ShowDialog(title: "Edit Drawer Error",
                    contentText: response?.Error?.Message ?? string.Empty,
                    showNegativeButton: false,
                    positiveBtnText: Strings.Ok,
                    negativeBtnText: null);
                return;
            }

        });

        MudDialog?.Close();
    }

    protected override void OnInitialized()
    {
        base.OnInitialized();
        if (BusyState != null)
            BusyState.StateChanged += BusyStateChanged;

        if (Mode == EditDrawerDialogMode.Edit)
            BuildCashierState();
    }

    /// <summary>
    /// Builds the initial cashier state based on the current drawer information.
    /// </summary>
    private void BuildCashierState()
    {
        if (Drawer == null)
            return;

        CashierState = new CashierState
        {
            TillAmount = Drawer.OpenAmount,
            RecordedCash = Drawer.CloseCash,
            RecordedCheck = Drawer.CloseCheck
        };

        _initialCashierState = CashierState.CloneDeep();
    }

    private void BusyStateChanged()
    {
        _ = InvokeAsync(StateHasChanged);
    }

    private async Task OnCashierStateChangedAsync(CashierState state)
    {
        CashierState = state;
        await InvokeAsync(StateHasChanged);
    }

    /// <summary>
    /// Navigates to the drawer closing page.
    /// </summary>
    private void CloseDrawer()
    {
        var dictionary = new Dictionary<string, string>
        {
            { "mode", Mode.ToString() },
            { "drawerId", Drawer.DrawerId.ToString() },
            { "intent", "closeDrawer" }
        };

        var dialogResult = DialogResult.Ok(dictionary);

        MudDialog?.Close(dialogResult);
    }

    private async Task EditAsync()
    {
        if (Mode == EditDrawerDialogMode.Edit || !HasDrawerEditPermission())
            return;

        Mode = EditDrawerDialogMode.Edit;
        BuildCashierState();

        await InvokeAsync(StateHasChanged);
    }

    /// <summary>
    /// Determines if the user has permission to close the drawer.
    /// Permission depends on whether the drawer is for today or another day.
    /// </summary>
    /// <returns> whether the user has permission to close the drawer. </returns>
    private bool HasCloseDrawerPermission()
    {
        // Permission check
        var tanentNow = TerminalData.DataApi.StoreUser.TimeUtcToUser(DateTime.UtcNow);
        var todayDrawer = Drawer.DrawerDate == DateOnly.FromDateTime(tanentNow);

        return todayDrawer
            ? TerminalData.DataApi.StoreUser.HasAnyPermissions(Permission.DrawerClose)
            : TerminalData.DataApi.StoreUser.HasAnyPermissions(Permission.DrawerCloseOther);
    }

    /// <summary>
    /// Determines whether the current user has permission to edit the specified drawer based on its open or closed
    /// state.
    /// </summary>
    /// <returns>true if the user has the required permission to edit the drawer in its current state; otherwise, false.</returns>
    private bool HasDrawerEditPermission() =>
        Drawer.Open
            ? TerminalData.DataApi.StoreUser.HasAnyPermissions(Permission.DrawerEditClosed)
            : TerminalData.DataApi.StoreUser.HasAnyPermissions(Permission.DrawerEditOpen);

    public void Dispose()
    {
        if (BusyState != null)
            BusyState.StateChanged -= BusyStateChanged;
    }

    /// <summary>
    /// Validates the Cashier state model.
    /// </summary>
    /// <returns>True if the model is valid; otherwise, false.</returns>
    private bool Validate()
    {

        var validationResult = _cashierStateValidatior.Validate(CashierState);

        if (validationResult == null)
            return false;

        if (!validationResult.IsValid)
        {
            _reasonForChangeError = validationResult.GetErrorForProperty(nameof(CashierState.ReasonForChange));
        }

        return validationResult.IsValid;
    }

    #region Helpers

    /// <summary>
    /// Gets the default dialog options for the event dialog.
    /// </summary>
    /// <returns>The default <see cref="DialogOptions"/>.</returns>
    public static DialogOptions DefaultDialogOptions()
    {
        return new DialogOptions
        {
            NoHeader = true,
            CloseButton = false,
            BackdropClick = false,
            CloseOnEscapeKey = false,
            MaxWidth = MaxWidth.Large,
            BackgroundClass = "background-blur-class"
        };
    }

    /// <summary>
    /// Shows a dialog with the specified parameters.
    /// </summary>
    /// <param name="title">The dialog title.</param>
    /// <param name="contentText">The dialog content text.</param>
    /// <param name="showNegativeButton">Whether to show the negative button.</param>
    /// <param name="positiveBtnText">The positive button text.</param>
    /// <param name="negativeBtnText">The negative button text.</param>
    /// <returns>True if the positive button was clicked; otherwise, false.</returns>
    private async Task<bool> ShowDialog(string title, string contentText, bool showNegativeButton,
        string positiveBtnText, string? negativeBtnText)
    {
        if (DialogService == null)
            return false;

        var parameters = new DialogParameters<StoreGeneralDialog>
        {
            { dialog => dialog.ContentText, contentText },
            { dialog => dialog.PositiveBtnTxt, positiveBtnText },
            { dialog => dialog.NegativeBtnTxt, negativeBtnText ?? Strings.Cancel },
            { dialog => dialog.IsShowNegativeButton, showNegativeButton },
            { dialog => dialog.DialogTitle, title },
            { dialog => dialog.VariantData, Variant.Text }
        };

        var confirmationDialog =
            await DialogService.ShowAsync<StoreGeneralDialog>(null, parameters, StoreGeneralDialog.GetDialogOptions());

        var result = await confirmationDialog.Result;
        return result is { Canceled: false };
    }

    /// <summary>
    /// Displays a dialog to warn the user about unsaved changes and provides options to discard or keep editing.
    /// </summary>
    private async Task ShowUnsavedChangesDialog()
    {
        var parameters = new DialogParameters<StoreGeneralDialog>
        {
            { dialog => dialog.ContentText, AppStrings.ChangesNotSavedMsg },
            { dialog => dialog.PositiveBtnTxt, AppStrings.KeepEditing },
            { dialog => dialog.NegativeBtnTxt, AppStrings.DiscardChanges },
            { dialog => dialog.Color, Color.Error },
            { dialog => dialog.IsShowNegativeButton, true },
            { dialog => dialog.DialogTitle, AppStrings.ChangesNotSavedTitle },
            { dialog => dialog.VariantData, Variant.Text }
        };

        var confirmationDialog =
            await DialogService!.ShowAsync<StoreGeneralDialog>(null, parameters, StoreGeneralDialog.GetDialogOptions());
        var result = await confirmationDialog.Result;

        if (result is { Canceled: true })
        {
            confirmationDialog.Close();
            MudDialog?.Cancel();
        }
        else
        {
            confirmationDialog.Close();
        }
    }

    #endregion

}