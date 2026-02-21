using Common.Utility.Models;
using StoreInterface.Models.Screen;

namespace StoreUI.Pages.Services
{
    public interface IButtonLayoutsRepository
    {
        Task<IReadOnlyList<ButtonLayoutInfoModel>> SearchAllAsync(CancellationToken ct = default);
        Task<ButtonLayoutModel<ButtonLayoutConfigModel>?> GetAsync(string buttonLayoutId, CancellationToken ct = default);
        Task UpdateAsync(ButtonLayoutDetailModel detail, CancellationToken ct = default);
    }
}
