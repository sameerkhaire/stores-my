using Microsoft.AspNetCore.Components;
using MudBlazor.Utilities;
using StoreUI.Pages.Interfaces;

namespace StoreUI.Pages.Components;

public partial class VerificationCodeField : ComponentBase, IDisposable
{
    #region Fields

    private bool _disposed;

    /// <summary>
    /// Number of seconds remaining for the timer.
    /// </summary>
    private int _remainingSeconds;

    // <summary>
    /// Subscription id returned by the shared timer service.
    /// </summary>
    private Guid? _timerSubscriptionId;

    /// <summary>
    /// Tracks previous CanResend value to detect changes.
    /// </summary>
    private bool _lastCanResend;

    [Inject] private ITimerService? TimerService { get; set; }

    #endregion

    #region Properties

    /// <summary>
    /// Gets or sets the label displaying the remaining timer in mm:ss format.
    /// </summary>
    private string TimerLabel { get; set; } = "00:00";

    /// <summary>
    /// Additional CSS classes to apply to the Verification Field container.
    /// </summary>
    [Parameter]
    public string Class { get; set; } = string.Empty;

    /// <summary>
    /// Additional CSS classes to apply to the Verification Field.
    /// </summary>
    [Parameter]
    public string TextFieldClass { get; set; } = string.Empty;

    /// <summary>
    /// Total seconds for the verification code timer.
    /// </summary>
    [Parameter]
    public int TimerSeconds { get; set; } = 60;

    /// <summary>
    /// Event callback triggered when the timer completes.
    /// </summary>
    [Parameter]
    public EventCallback OnTimerCompleted { get; set; }

    /// <summary>
    /// The current value of the verification code input.
    /// </summary>
    [Parameter]
    public string VerificationCode { get; set; } = string.Empty;

    /// <summary>
    /// Event callback triggered when the verification code changes.
    /// </summary>
    [Parameter]
    public EventCallback<string> VerificationCodeChanged { get; set; }

    /// <summary>
    /// Indicates whether the verification code input has an error.
    /// </summary>
    [Parameter]
    public bool HasError { get; set; }

    /// <summary>
    /// The error message to display if there is an error.
    /// </summary>
    [Parameter]
    public string ErrorMessage { get; set; } = string.Empty;

    /// <summary>
    /// Event callback triggered when the user clicks to resend the verification code.
    /// </summary>
    [Parameter]
    public EventCallback OnResendCodeClick { get; set; }

    /// <summary>
    /// Event callback triggered when the user clicks to change method.
    /// </summary>
    [Parameter]
    public EventCallback OnChangeMethod { get; set; }

    [Parameter]
    public string ChangeMethodText { get; set; } = string.Empty;

    /// <summary>
    /// Gets or sets a value indicating whether the resend action is currently allowed.
    /// </summary>
    [Parameter]
    public bool CanResend { get; set; }

    /// <summary>
    /// Indicates whether the timer is currently active.
    /// </summary>
    public bool IsTimerActive => _timerSubscriptionId.HasValue && _remainingSeconds > 0;

    /// <summary>
    /// Gets the CSS class for the container element.
    /// </summary>
    private string ContainerClass => new CssBuilder("field-container")
        .AddClass(Class)
        .ToString();

    /// <summary>
    /// Gets the CSS class for the text field element.
    /// </summary>
    private string FieldClass => new CssBuilder("field-text-style")
        .AddClass(TextFieldClass)
        .ToString();

    /// <summary>
    /// Gets the CSS class for the resend code link.
    /// </summary>
    private string ResendCodeClass => new CssBuilder("resend-code-text-style")
        .AddClass("disabled", IsTimerActive)
        .ToString();

    #endregion

    /// <summary>
    /// Initializes the component and starts the timer.
    /// </summary>
    protected override void OnInitialized()
    {
        base.OnInitialized();
        _lastCanResend = CanResend;
        if (CanResend)
            StartTimer();
    }

    protected override void OnParametersSet()
    {
        // Detect change in CanResend.
        if (CanResend != _lastCanResend)
        {
            _lastCanResend = CanResend;

            if (CanResend)
            {
                RestartTimer();
            }
            else
            {
                // stop timer when CanResend becomes false.
                StopTimer();
            }
        }
    }

    /// <summary>
    /// Starts the verification code timer.
    /// </summary>
    private void StartTimer()
    {
        // Cancel existing subscription if any.
        if (_timerSubscriptionId.HasValue && TimerService != null)
        {
            TimerService.Unsubscribe(_timerSubscriptionId.Value);
            _timerSubscriptionId = null;
        }

        _remainingSeconds = TimerSeconds;
        _ = UpdateTimerLabel();

        if (TimerService == null)
            return; // Service not available; silently skip.

        // Subscribe to 1-second ticks.
        _timerSubscriptionId = TimerService.Subscribe(TimeSpan.FromSeconds(1), OnTimerTickAsync, fireImmediately: false);
    }

    /// <summary>
    /// Stops the active timer and resets the remaining time to zero.
    /// </summary>
    private void StopTimer()
    {
        if (_timerSubscriptionId.HasValue && TimerService != null)
        {
            TimerService.Unsubscribe(_timerSubscriptionId.Value);
            _timerSubscriptionId = null;
        }
        _remainingSeconds = 0;
        _ = UpdateTimerLabel();
    }

    /// <summary>
    /// Handles each tick from the timer service.
    /// </summary>
    private async Task OnTimerTickAsync()
    {
        if (_remainingSeconds > 0)
        {
            _remainingSeconds--;
            await UpdateTimerLabel();
            if (_remainingSeconds == 0)
                await CompleteTimerAsync();
        }
        else
        {
            await CompleteTimerAsync();
        }
    }

    /// <summary>
    /// Performs completion logic: unsubscribe and fire the completion callback.
    /// </summary>
    private async Task CompleteTimerAsync()
    {
        if (_timerSubscriptionId.HasValue && TimerService != null)
        {
            TimerService.Unsubscribe(_timerSubscriptionId.Value);
            _timerSubscriptionId = null;
        }

        if (OnTimerCompleted.HasDelegate)
            await OnTimerCompleted.InvokeAsync();
    }

    /// <summary>
    /// Updates the timer label to reflect the remaining time.
    /// </summary>
    private async Task UpdateTimerLabel()
    {
        TimerLabel = TimeSpan.FromSeconds(_remainingSeconds).ToString(@"mm\:ss");
        await InvokeAsync(StateHasChanged);
    }

    /// <summary>
    /// Restarts the verification code timer.
    /// </summary>
    public void RestartTimer() => StartTimer();

    /// <summary>
    /// Handles the resend code action when the user clicks the resend link.
    /// </summary>
    private async Task OnResendCode()
    {
        if (OnResendCodeClick.HasDelegate && !IsTimerActive)
        {
            await OnResendCodeClick.InvokeAsync();
        }
    }

    /// <summary>
    /// Handles the change email action when the user clicks the change method link.
    /// </summary>
    private async Task OnChangeMethodClick()
    {
        if (OnChangeMethod.HasDelegate)
        {
            await OnChangeMethod.InvokeAsync();
        }
    }

    /// <summary>
    /// Disposes the timer and releases resources.
    /// </summary>
    public void Dispose()
    {
        if (_disposed)
            return;

        _disposed = true;

        // Ensure shared subscription cleanup.
        if (_timerSubscriptionId.HasValue && TimerService != null)
            TimerService.Unsubscribe(_timerSubscriptionId.Value);
    }
}