using Common.Utility.Utils.Busy;
using Microsoft.AspNetCore.Components;
using Microsoft.JSInterop;
using MudBlazor;
using StoresUI.Shared;
using StoresUI.Shared.Resources;
using StoreUI.Pages.App;
using StoreUI.Pages.Interfaces;
using StoreUI.Pages.Interfaces.Session;
using StoreUI.Pages.Layouts;
using StoreUI.Pages.Navigation;
using StoreUI.Pages.Navigation.State;
using StoreUI.Pages.Pages.CommonComponents;
using StoreUI.Pages.Services;
using StoreUI.Pages.Services.Deferred;

namespace StoreUI.Pages.Pages.Base;

/// <summary>
/// Provides a base Blazor page component for store-related pages.
/// Handles authentication, loading states, dialog display, navigation, and common page functionality.
/// </summary>
public abstract class StorePageBase : ComponentBase, IDisposable
{
    #region Injections

    /// <summary>
    /// Service for initializing the store.
    /// </summary>
    [Inject]
    private IStoreInitializationService? StoreInitService { get; set; }

    /// <summary>
    /// Service for handling page navigation within the application.
    /// </summary>
    [Inject]
    protected NavigationManager? NavigationManager { get; set; }

    /// <summary>
    /// Service for managing navigation state across pages.
    /// </summary>
    [Inject]
    protected NavigationState? NavigationState { get; set; }

    /// <summary>
    /// Service for showing dialogs.
    /// </summary>
    [Inject]
    protected IDialogService? DialogService { get; set; }

    /// <summary>
    /// Application state service for tracking UI state and events.
    /// </summary>
    [Inject]
    protected IAppState? AppState { get; set; }

    /// <summary>
    /// JavaScript runtime for JS interop.
    /// </summary>
    [Inject]
    protected IJSRuntime? JS { get; set; }

    /// <summary>
    /// Service for launching URLs.
    /// </summary>
    [Inject]
    protected IUrlService? UrlService { get; set; }

    /// <summary>
    /// Service for managing shared header state.
    /// </summary>
    [Inject]
    protected SharedHeaderStateService? SharedHeaderStateService { get; set; }

    /// <summary>
    /// Service for application storage.
    /// </summary>
    [Inject]
    public IAppStorageService? AppStorageService { get; set; }

    /// <summary>
    /// Service for application persistent storage.
    /// </summary>
    [Inject]
    public IAppPersistentStorageService? AppPersistentStorageService { get; set; }

    /// <summary>
    /// Service for showing snackbars.
    /// </summary>
    [Inject]
    protected ISnackbar? Snackbar { get; set; }

    /// <summary>
    /// Injected BusyState service used to coordinate and track busy/loading state for the component.
    /// </summary>
    [Inject]
    private BusyState? BusyState { get; set; }

    /// <summary>
    /// Service for tracking the session lifecycle (login/logout/expiration).
    /// </summary>
    [Inject]
    protected ISessionLifecycleService? SessionLifecycleService { get; set; }

    /// <summary>
    /// Service responsible for store authentication.
    /// </summary>
    [Inject]
    protected IAuthenticationService? AuthenticationService { get; set; }

    #endregion

    #region Deferred Infrastructure

    private readonly IDeferredWorkScheduler _deferred = new DeferredWorkScheduler();

    /// <summary>
    /// Gets a value indicating whether the page is ready.
    /// When <c>true</c>, any work enqueued via <see cref="ExecuteWhenReady(Func{Task})"/> may run.
    /// </summary>
    protected bool IsPageReady => _deferred.IsReady;

    /// <summary>
    /// A <see cref="Task"/> that completes when the page becomes ready.
    /// Await this to run logic after the deferred scheduler signals readiness. The task will complete
    /// when <see cref="MarkReady"/> is called or will fault/cancel if the scheduler is cancelled.
    /// </summary>
    protected Task WhenPageReady => _deferred.WhenReady;

    #endregion

    #region Properties

    /// <summary>
    /// Indicates whether the page is currently busy (i.e., performing an operation).
    /// </summary>
    /// <returns>
    /// Returns <c>true</c> if any busy operation is in progress.
    /// </returns>
    protected bool IsBusy => BusyState?.IsBusy ?? false;

    private bool _isLoading;

    /// <summary>
    /// Indicates whether the page is currently loading data or performing operations.
    /// Use this to control the visibility of loading indicators or spinner.
    /// Use <see cref="IsBusyFor"/> to set this property while performing async operations.
    /// </summary>
    protected bool IsLoading
    {
        get => _isLoading;
        private set
        {
            if (_isLoading == value)
                return;

            _isLoading = value;
            _ = InvokeAsync(StateHasChanged);
        }
    }

    /// <summary>
    /// The main layout cascading parameter.
    /// </summary>
    [CascadingParameter]
    protected MainLayout? MainLayout { get; set; }

    /// <summary>
    /// Determines whether the AppBar should be displayed on the page.
    /// </summary>
    protected virtual bool ShowAppBar => true;

    /// <summary>
    /// Determines whether the header should be displayed on the page.
    /// </summary>
    protected virtual bool ShowHeader => true;

    #endregion

    /// <summary>
    /// Sets the loading state for the page.
    /// </summary>
    /// <param name="isLoading"><c>true</c> to show loading, <c>false</c> to hide.</param>
    protected void SetLoading(bool isLoading = true)
    {
        if (isLoading)
            BusyState?.Enter();
        else
            BusyState?.Exit();

        IsLoading = IsBusy;
    }

    /// <summary>
    /// Called when the component is initialized.
    /// Sets the AppBar visibility in the main layout.
    /// </summary>
    protected override void OnInitialized()
    {
        if (MainLayout != null)
        {
            MainLayout.ShowAppBar = ShowAppBar;
        }

        base.OnInitialized();
    }

    /// <summary>
    /// Initializes the page by performing database setup.
    /// Triggers the <see cref="OnStoreInitializedAsync"/> on successful store initialization.
    /// If store initialization fails, displays an error dialog.
    /// </summary>
    protected override async Task OnInitializedAsync()
    {
        RegisterEvents();

        await base.OnInitializedAsync();

        await IsBusyFor(async () =>
        {
            var result = StoreInitService != null
                ? await StoreInitService.InitializeAsync()
                : null;

            if (result is { IsSuccess: false })
            {
                MarkCanceled();

                var dialogResult = await ShowDialog(Strings.Error, result.ErrorMessage ?? Strings.Error, false,
                    Strings.Ok, null);
                if (dialogResult)
                {
                    NavigateTo(Routes.Auth.DomainNotFound);
                }

                return;
            }

            await OnStoreInitializedAsync();
            MarkReady();
        });
    }

    /// <summary>
    /// Overridable method that runs after successful store initialization.
    /// </summary>
    /// <returns>A completed task by default.</returns>
    protected virtual Task OnStoreInitializedAsync() => Task.CompletedTask;

    /// <summary>
    /// Executes an async action while showing a loading indicator.
    /// Ensures the loading state is properly cleared after completion.
    /// </summary>
    /// <param name="action">The async action to execute.</param>
    protected async Task IsBusyFor(Func<Task> action)
    {
        try
        {
            SetLoading();
            await action();
        }
        finally
        {
            SetLoading(false);
        }
    }

    /// <summary>
    /// Executes an async function action while showing a loading indicator.
    /// Ensures the loading state is properly cleared after completion.
    /// </summary>
    /// <param name="action">The async function action to execute.</param>
    /// <typeparam name="T">The type of the result returned by the async function.</typeparam>
    /// <returns>The result of the async function.</returns>
    protected async Task<T> IsBusyFor<T>(Func<Task<T>> action)
    {
        try
        {
            SetLoading();
            return await action();
        }
        finally
        {
            SetLoading(false);
        }
    }

    /// <summary>
    /// Navigates to the login page, replacing the current history entry.
    /// Used for authentication-related redirects.
    /// </summary>
    protected void NavigateToLogin()
    {
        NavigateTo(Routes.Auth.Login, replace: true);
    }

    /// <summary>
    /// Navigates to the specified URL within the application.
    /// </summary>
    /// <param name="url">The destination URL to navigate to.</param>
    /// <param name="replace">
    /// If true, replaces the current entry in the browser history; otherwise, adds a new entry.
    /// </param>
    protected void NavigateTo(string url, bool replace = false)
    {
        if (string.IsNullOrWhiteSpace(url) || NavigationManager == null)
            return;

        NavigationManager.NavigateTo(url, forceLoad: false, replace: replace);
    }

    /// <summary>
    /// Navigates back in browser history.
    /// </summary>
    /// <remarks>
    /// Important: This method relies on the browser's history API.
    /// </remarks>
    protected async Task NavigateBack()
    {
        if (JS == null)
            return;

        await JS.InvokeVoidAsync("history.back");
    }

    protected void NavigateTo(string route)
    {
        NavigationManager?.NavigateTo(route);
    }

    /// <summary>
    /// Displays a store's general dialog.
    /// </summary>
    /// <param name="title">The title text displayed in the dialog header.</param>
    /// <param name="contentText">The main message content of the dialog.</param>
    /// <param name="showNegativeButton">Whether to show the negative (cancel) button.</param>
    /// <param name="positiveBtnText">Text for the positive (confirm) button.</param>
    /// <param name="negativeBtnText">Optional text for the negative button.</param>
    /// <returns>
    /// True if the user confirms the action (clicks positive button);
    /// False if the user cancels (clicks negative button or closes the dialog).
    /// </returns>
    protected async Task<bool> ShowDialog(string title, string contentText, bool showNegativeButton,
        string positiveBtnText, string? negativeBtnText)
    {
        // Prepare dialog parameters
        var parameters = new DialogParameters<StoreGeneralDialog>
        {
            { dialog => dialog.ContentText, contentText },
            { dialog => dialog.PositiveBtnTxt, positiveBtnText },
            { dialog => dialog.NegativeBtnTxt, negativeBtnText ?? Strings.Cancel },
            { dialog => dialog.IsShowNegativeButton, showNegativeButton },
            { dialog => dialog.DialogTitle, title },
            { dialog => dialog.VariantData, Variant.Text }
        };

        // Show dialog and await result
        var confirmationDialog =
            await DialogService!.ShowAsync<StoreGeneralDialog>(null, parameters, StoreGeneralDialog.GetDialogOptions());

        var result = await confirmationDialog.Result;
        return result is { Canceled: false };
    }

    /// <summary>
    /// Registers the event handlers for application state changes.
    /// </summary>
    protected virtual void RegisterEvents()
    {
        if (AppState != null)
        {
            AppState.StateChanged -= OnAppStateChanged;
            AppState.StateChanged += OnAppStateChanged;
        }
    }

    /// <summary>
    /// Unregisters the event handlers for application state changes.
    /// </summary>
    /// <remarks>
    /// Must call base.UnregisterEvents() in derived classes to ensure proper cleanup.
    /// </remarks>
    protected virtual void UnregisterEvents()
    {
        if (AppState != null)
        {
            AppState.StateChanged -= OnAppStateChanged;
        }
    }

    /// <summary>
    /// Handles the <see cref="AppState.StateChanged"/> event.
    /// This method is triggered when a property in the <see cref="AppState"/> changes.
    /// </summary>
    /// <param name="sender">The source of the event.</param>
    /// <param name="eventArgs">The event data containing the changed property key.</param>
    protected virtual async void OnAppStateChanged(object? sender, StateChangedEventArgs eventArgs)
    {
        // Override in derived classes to handle state changes
    }

    /// <summary>
    /// Enqueues an asynchronous action to be executed when the page's becomes ready.
    /// </summary>
    /// <param name="action">The asynchronous action to enqueue.</param>
    /// <returns>A <see cref="Task"/> representing the scheduling operation.</returns>
    protected Task ExecuteWhenReady(Func<Task> action) => _deferred.Enqueue(action);

    /// <summary>
    /// Signals the deferred scheduler that the page is ready, allowing any enqueued work to run.
    /// </summary>
    protected void MarkReady() => _deferred.SignalReady();

    /// <summary>
    /// Cancels any pending deferred work and marks the scheduler as canceled.
    /// </summary>
    protected void MarkCanceled() => _deferred.Cancel();

    /// <summary>
    /// Resets the deferred scheduler to its initial state so readiness can be re-evaluated.
    /// </summary>
    protected void ResetPageReadyState() => _deferred.Reset();

    /// <summary>
    /// Disposes the component and unregisters event handlers.
    /// </summary>
    public void Dispose()
    {
        UnregisterEvents();
    }

    /// <summary>
    /// Returns inline style for delete icon color used in the UI.
    /// </summary>
    /// <returns>A CSS style string representing the delete icon color.</returns>
    public string GetDeleteIconStyle()
    {
        return $"color:{AppColors.DeleteIconColor};";
    }
}