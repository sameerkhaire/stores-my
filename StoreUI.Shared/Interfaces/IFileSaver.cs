namespace StoreUI.Pages.Interfaces
{
    public interface IFileSaver
{
    Task SaveFileAsync(string filename, byte[] data, string contentType = null);
}
    }