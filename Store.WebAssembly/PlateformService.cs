using StoreUI.Pages.Interfaces;

namespace Store.WebAssembly
{
    public class PlateformService : IPlateformIdentificationService
    {
        public int GetPlateformOnWhichAppIsRunning()
        {
            return 1;
        }
    }
}
