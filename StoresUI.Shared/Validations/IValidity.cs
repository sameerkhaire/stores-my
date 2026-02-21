namespace StoresUI.Shared.Validations;

/// <summary>
/// Represents an interface for checking the validity state of an object.
/// </summary>
public interface IValidity
{
    /// <summary>
    /// Gets a value indicating whether the object is valid.
    /// </summary>
    bool IsValid { get; }
}