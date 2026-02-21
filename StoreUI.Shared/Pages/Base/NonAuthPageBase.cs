using Microsoft.AspNetCore.Components;
using StoreUI.Pages.Interfaces;

namespace StoreUI.Pages.Pages.Base;

/// <summary>
/// Provides a base class for non-authentication related pages
/// </summary>
public abstract class NonAuthPageBase : StorePageBase
{
    #region Properties

    /// <summary>
    /// Determines whether the AppBar should be displayed on the page.
    /// </summary>
    /// <remarks>
    /// Default is <c>false</c> for non-authentication pages.
    /// </remarks>
    protected sealed override bool ShowAppBar => false;
    
    /// <summary>
    /// Determines whether the Header should be displayed on the page.
    /// </summary>
    /// <remarks>
    /// Default is <c>false</c> for non-authentication pages.
    /// </remarks>
    protected sealed override bool ShowHeader => false;

    /// <summary>
    /// Provides access to the authentication state service.
    /// </summary>
    [Inject] protected IResetPasswordState? AuthState { get; set; }

    #endregion
}