using CommunityToolkit.Maui.Storage;
using StoreUI.Pages.Interfaces;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading;
using System.Threading.Tasks;

namespace Store.MAUI.Services
{
    public partial class FileSaverAndroid:StoreUI.Pages.Interfaces.IFileSaver
    {
        public async Task SaveFileAsync(string filename, byte[] data, string contentType = null)
        {
            using var stream = new MemoryStream(data);
            var fileSaverResult = await FileSaver.Default.SaveAsync(filename, stream);
            if (fileSaverResult.IsSuccessful)
            {
                //TODO this is not working on Android, needs to fix the same.
                try { 
               await  Share.Default.RequestAsync(new ShareFileRequest
                {
                    Title = "Analysis Report",
                    File = new ShareFile(fileSaverResult.FilePath)
                });
                }catch (Exception ex)
                {
                    Console.WriteLine($"Error sharing file: {ex.Message}");
                    // Handle the exception as needed
                }
                // var isReturned =   await Launcher.Default.OpenAsync(fileSaverResult.FilePath);
                Console.WriteLine($"The file was saved successfully to location: {fileSaverResult.FilePath}");
                //await Toast.Make($"The file was saved successfully to location: {fileSaverResult.FilePath}").Show();
            }
            else
            {
                Console.WriteLine($"The file was not saved successfully with error: {fileSaverResult.Exception.Message}");
                //  await Toast.Make($"The file was not saved successfully with error: {fileSaverResult.Exception.Message}").Show();
            }
        }
    }
}
