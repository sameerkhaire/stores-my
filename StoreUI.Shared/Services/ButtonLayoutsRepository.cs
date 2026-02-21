

using Common.Utility.Extensions;
using Common.Utility.Models;
using StoreApi;
using StoreInterface.Models.Screen;

namespace StoreUI.Pages.Services
{
    /// <summary>
    /// Concrete implementation of <see cref="IButtonLayoutsRepository"/> that handles API operations
    /// related to terminal button layouts such as retrieving, searching, and updating layouts.
    /// </summary>
    public sealed class ButtonLayoutsRepository : IButtonLayoutsRepository
    {
        /// <summary>
        /// Searches and retrieves all active button layouts from the terminal API.
        /// </summary>
        /// <param name="ct">Optional cancellation token for the async operation.</param>
        /// <returns>A list of <see cref="ButtonLayoutInfoModel"/> representing layout summaries.</returns>
        public async Task<IReadOnlyList<ButtonLayoutInfoModel>> SearchAllAsync(CancellationToken ct = default)
        {
            var resp = await TerminalData.DataApi.ButtonLayoutSearch(new ButtonLayoutSearchRequest
            {
                IncludeInactive = false,
                Limit = int.MaxValue,
                ReturnCount = true,
                Order = 1,
                Offset = 0
            });

            return resp?.Data ?? new List<ButtonLayoutInfoModel>();
        }

        /// <summary>
        /// Fetches the full button layout details by layout ID.
        /// </summary>
        /// <param name="buttonLayoutId">The unique identifier of the button layout.</param>
        /// <param name="ct">Optional cancellation token for the async operation.</param>
        /// <returns>
        /// A <see cref="ButtonLayoutModel{ButtonLayoutConfigModel}"/> containing full layout data, or <c>null</c> if not found.
        /// </returns>
        public async Task<ButtonLayoutModel<ButtonLayoutConfigModel>?> GetAsync(string buttonLayoutId, CancellationToken ct = default)
        {
            var wrapper = await TerminalData.DataApi.ButtonLayoutGet<ButtonLayoutConfigModel>(
                new ButtonLayoutIdRequest { ButtonLayoutId = buttonLayoutId });

            return (wrapper is { IsSuccess: true, Data: not null }) ? wrapper.Data : null;
        }

        /// <summary>
        /// Updates the specified button layout on the server.
        /// Throws an exception if the update fails.
        /// </summary>
        /// <param name="detail">The <see cref="ButtonLayoutDetailModel"/> containing updated layout data.</param>
        /// <param name="ct">Optional cancellation token for the async operation.</param>
        /// <exception cref="InvalidOperationException">Thrown if the update fails.</exception>
        public async Task UpdateAsync(ButtonLayoutDetailModel detail, CancellationToken ct = default)
        {
            var apiModel = detail.ToApiModel();
            var result = await TerminalData.DataApi.ButtonLayoutUpdate(
                new ButtonLayoutRequest<ButtonLayoutConfigModel>(apiModel));

            if (result is not { IsSuccess: true })
                throw new InvalidOperationException("ButtonLayoutUpdate failed.");
        }
    }
}
