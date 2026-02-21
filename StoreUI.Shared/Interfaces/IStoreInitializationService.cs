using Common.Utility.Utils;

namespace StoreUI.Pages.Interfaces;

/// <summary>
/// Defines methods for store initialization.
/// </summary>
public interface IStoreInitializationService
{
    /// <summary>
    /// Gets a value indicating whether the store is initialized.
    /// </summary>
    bool IsInitialized { get; }
    
    /// <summary>
    /// Initializes the store asynchronously.
    /// </summary>
    /// <returns>
    /// A <see cref="Result{T}"/> indicating success or failure of initialization.
    /// </returns>
    Task<Result<bool>> InitializeAsync();
}