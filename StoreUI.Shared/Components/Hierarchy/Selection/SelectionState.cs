namespace StoreUI.Pages.Components.Hierarchy.Selection;

/// <summary>
/// Represents the selection state of a tree node.
/// </summary>
public enum SelectionState
{
    /// <summary>Node is not selected.</summary>
    Unselected,
    
    /// <summary>Node is fully selected.</summary>
    Selected,
    
    /// <summary>Node has some but not all descendants selected (tri-state).</summary>
    Indeterminate
}