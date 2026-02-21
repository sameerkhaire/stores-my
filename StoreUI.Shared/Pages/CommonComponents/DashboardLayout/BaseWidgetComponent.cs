using System.ComponentModel.DataAnnotations;
using Common.Utility.Models.ScreenLayoutModels;
using Microsoft.AspNetCore.Components;
using StoreApi;
using StoreInterface.Enums;

namespace StoreUI.Pages.Pages.CommonComponents.DashboardLayout;

/// <summary>
/// Represents a base component for widgets, providing common functionality
/// </summary>
public abstract class BaseWidgetComponent : ComponentBase
{
    /// <summary>
    /// Gets or sets the widget state service for managing widget state.
    /// </summary>
    [Inject] protected IWidgetState? WidgetState { get; set; }
    
    private ScreenLayoutDetailsModel _screenLayoutData = new();

    /// <summary>
    /// Gets or sets the screen layout details for the widget.
    /// When set, it triggers the change events <see cref="OnScreenLayoutDetailModelChanging"/> and <see cref="OnScreenLayoutDetailModelChanged"/>.
    /// </summary>
    [Parameter, Required]
    public ScreenLayoutDetailsModel ScreenLayoutData
    {
        get => _screenLayoutData;
        set
        {
            OnScreenLayoutDetailModelChanging(oldValue: _screenLayoutData, newValue: value);
            _screenLayoutData = value;
            OnScreenLayoutDetailModelChanged(value);
        }
    }

    /// <summary>
    /// Event callback triggered when the widget configuration needs to be updated.
    /// The event passes a tuple containing the widget's identifier and widget ID.
    /// </summary>
    [Parameter]
    public EventCallback<Tuple<string, int>> WidgetConfigurationCallback { get; set; }
    
    private bool _isLoading;

    /// <summary>
    /// Indicates whether the widget is currently loading data or performing operations.
    /// Setting this value triggers a Loader into UI.
    /// </summary>
    protected bool IsLoading
    {
        get => _isLoading;
        set
        {
            _isLoading = value;
            _ = InvokeAsync(StateHasChanged);
        }
    }

    /// <summary>
    /// Invokes the <see cref="WidgetConfigurationCallback"/> event asynchronously.
    /// </summary>
    protected async Task ToggleWidgetConfiguration()
    {
        if (TerminalData.DataApi.StoreUser.HasAllPermissions([Permission.DashboardEdit]) && WidgetConfigurationCallback.HasDelegate)
        {
            await WidgetConfigurationCallback.InvokeAsync(new Tuple<string, int>(ScreenLayoutData.Identifier,
                ScreenLayoutData.WidgetId));
        }
    }

    /// <summary>
    /// Called before the <see cref="ScreenLayoutData"/> property is updated.
    /// This method can be overridden by derived components to handle pre-update logic.
    /// </summary>
    /// <param name="oldValue">The current (old) screen layout data.</param>
    /// <param name="newValue">The new screen layout data being assigned.</param>
    protected virtual void OnScreenLayoutDetailModelChanging(ScreenLayoutDetailsModel oldValue,
        ScreenLayoutDetailsModel newValue)
    {
    }

    /// <summary>
    /// Called after the <see cref="ScreenLayoutData"/> property has been updated.
    /// This method can be overridden by derived components to handle post-update logic.
    /// </summary>
    /// <param name="newValue">The new screen layout data that has been assigned.</param>
    protected virtual void OnScreenLayoutDetailModelChanged(ScreenLayoutDetailsModel newValue)
    {
    }
}