
namespace Store.MAUI.Services
{
    public partial class FileSaverAndroid:StoreUI.Pages.Interfaces.IFileSaver
    {
        public async Task SaveFileAsync(string filename, byte[] data, string contentType = null)
        {
            //Nothing to do here.
        }
    }
}
