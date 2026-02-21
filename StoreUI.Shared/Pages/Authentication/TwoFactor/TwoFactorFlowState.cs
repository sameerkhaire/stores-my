using StoreInterface.Enums;
using StoreInterface.Models.Auth;
using StoreUI.Pages.Interfaces;

namespace StoreUI.Pages.Pages.Authentication.TwoFactor;

/// <summary>
/// Holds the runtime state for an active two-factor authentication flow.
/// </summary>
public class TwoFactorFlowState
{
    /// <summary>
    /// Providers participating in the current flow (already constructed / optionally pre-initialized).
    /// </summary>
    public IReadOnlySet<ITwoFactorProvider> Providers { get; init; } = new HashSet<ITwoFactorProvider>();

    public IReadOnlySet<ITwoFactorProvider> RequiresSetupFor { get; init; } = new HashSet<ITwoFactorProvider>();

    /// <summary>
    /// Login information for the current user session.
    /// </summary>
    public required LoginInfo? LoginInfo { get; init; }

    /// <summary>
    /// The currently selected two-factor provider source.
    /// </summary>
    public TwoFactorAuthSources SelectedTwoFactorAuthSource { get; set; }

    /// <summary>
    /// Gets the currently selected two-factor authentication provider based on the <see cref="SelectedTwoFactorAuthSource"/>.
    /// </summary>
    public ITwoFactorProvider? SelectedProvider =>
        Providers.FirstOrDefault(p => p.TwoFactorAuthSources == SelectedTwoFactorAuthSource);

    /// <summary>
    /// Number of failed verification attempts so far.
    /// </summary>
    public int FailedAttempts { get; set; } = 0;

    /// <summary>
    /// Maximum allowed failed attempts before lockout.
    /// </summary>
    public int MaxAttempts { get; init; } = 3;

    /// <summary>
    /// True if the user has exceeded the allowed number of failed attempts.
    /// </summary>
    public bool IsLockedOut => FailedAttempts >= MaxAttempts;
}
