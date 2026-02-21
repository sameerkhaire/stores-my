using StoreApi;
using StoresUI.Shared.Resources;
using StoreUI.Pages.Interfaces;

namespace StoreUI.Pages.Services;

/// <summary>
/// Provides version information for the application and API.
/// </summary>
public class VersionService : IVersionService
{
    private readonly IPlatformService _platformService;

    /// <summary>
    /// Initializes a new instance of the <see cref="VersionService"/> class.
    /// </summary>
    /// <param name="platformService">The platform service used to retrieve the application version.</param>
    public VersionService(IPlatformService platformService)
    {
        _platformService = platformService;
        _ = GetApiVersion(); // Start fetching API version immediately
    }

    /// <summary>
    /// Gets the current application version.
    /// </summary>
    public string AppVersion => _platformService.AppVersion;

    /// <summary>
    /// Gets the current API version. Returns an empty string if not yet fetched, or "Unknown" if fetching failed.
    /// </summary>
    public string ApiVersion { get; private set; } = string.Empty;

    /// <summary>
    /// Retrieves the API version from the server asynchronously.
    /// </summary>
    /// <param name="cancellationToken">A token to cancel the operation.</param>
    /// <returns>A task representing the asynchronous operation.</returns>
    public async Task GetApiVersion(CancellationToken cancellationToken = default)
    {
        if (!(string.IsNullOrEmpty(ApiVersion) || ApiVersion == Strings.Unknown)) return;

        try
        {
            var responseWrapper = await TerminalData.DataApi.VersionGet(new());
            var responseData = responseWrapper.Data;
            if (responseWrapper.IsSuccess && responseData != null)
            {
                ApiVersion = responseData.Message;
            }
        }
        catch (Exception ex)
        {
            // Log the exception as needed
            ApiVersion = Strings.Unknown;
            Console.WriteLine($"Error fetching API version: {ex.Message}");
        }
    }
}
