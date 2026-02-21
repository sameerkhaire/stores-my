using Common.Utility.Models.Configs;
using Common.Utility.Utils;
using Microsoft.Extensions.Options;
using StoreApi;
using StoreUI.Pages.Interfaces;

namespace StoreUI.Pages.Services;

/// <summary>
/// Provides methods to initialize the store application, either via Web API or database.
/// </summary>
public class StoreInitializationService(
    IOptions<ApiSettings> apiSettings,
    IHostEnvironment hostEnvironment) : IStoreInitializationService
{
    /// <summary>
    /// Gets a value indicating whether the store is initialized.
    /// </summary>
    public bool IsInitialized { get; private set; }

    /// <summary>
    /// Initializes the store asynchronously.
    /// </summary>
    /// <returns>
    /// A <see cref="Result{T}"/> indicating success or failure of initialization.
    /// </returns>
    public async Task<Result<bool>> InitializeAsync()
    {
        if (TerminalData.StoreDataStatus.Initialized)
            return Result<bool>.Success(true);

        var result = await (OperatingSystem.IsBrowser()
            ? InitializeWebApiAsync()
            : InitializeDatabaseAsync());

        if (result.IsSuccess)
            IsInitialized = true;

        return result;
    }

    /// <summary>
    /// Initializes the store using the Web API asynchronously.
    /// </summary>
    /// <returns>
    /// A <see cref="Result{T}"/> indicating success or failure of Web API initialization.
    /// </returns>
    private async Task<Result<bool>> InitializeWebApiAsync()
    {
        var apiUrl = apiSettings.Value.BaseUrl;
        var baseUrl = hostEnvironment.BaseAddress;
        var subdomain = GetSubdomain(baseUrl);

#if DEBUG
        if (baseUrl.Contains("localhost", StringComparison.InvariantCultureIgnoreCase))
        {
            subdomain = "localhost";
        }
#endif

        if (string.IsNullOrEmpty(apiUrl) || string.IsNullOrEmpty(subdomain))
            return Result<bool>.Failure("API URL or subdomain is missing.");

        var (error, errorMessage) = await TerminalData.InitializeWebsite(subdomain, apiUrl);

        return !error ? Result<bool>.Success(true) : Result<bool>.Failure($"Website domain not found: {errorMessage}");
    }

    /// <summary>
    /// Initializes the store using the database asynchronously.
    /// </summary>
    /// <param name="filename">The database filename (optional).</param>
    /// <returns>
    /// A <see cref="Result{T}"/> indicating success of database initialization.
    /// </returns>
    private static async Task<Result<bool>> InitializeDatabaseAsync(string filename = "")
    {
        await TerminalData.InitializeDatabase(filename);
        return Result<bool>.Success(true);
    }

    /// <summary>
    /// Extracts the subdomain from the given base address.
    /// </summary>
    /// <param name="baseAddress">The base address URI as a string.</param>
    /// <returns>The subdomain if present; otherwise, an empty string.</returns>
    private static string GetSubdomain(string baseAddress)
    {
        var uri = new Uri(baseAddress);
        var hostParts = uri.Host.Split('.');
        var subdomain = hostParts[0];

        return hostParts.Length > 2
            ? subdomain.Contains("172") ? "localhost" : subdomain
            : string.Empty;
    }
}