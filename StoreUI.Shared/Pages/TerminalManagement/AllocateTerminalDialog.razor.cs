using Common.Utility.Models.GeneralModels;
using Microsoft.AspNetCore.Components;
using MudBlazor;
using StoreApi;
using StoreInterface.Models.Terminal;
using StoresUI.Shared.Resources;
using StoresUI.Shared.Utils;
using StoreUI.Pages.Interfaces;
using System.ComponentModel.DataAnnotations;
using StoreUI.Pages.Pages.Base;

namespace StoreUI.Pages.Pages.TerminalManagement
{
    /// <summary>
    /// Dialog component for allocating a terminal, guiding the user through a wizard process.
    /// </summary>
    public partial class AllocateTerminalDialog : AuthPageBase
    {
        /// <summary>
        /// Injected clipboard service for copying data to the clipboard.
        /// </summary>
        [Inject] public IClipboardService? ClipboardService { get; set; }

        /// <summary>
        /// Gets or sets the terminal to be allocated.
        /// </summary>
        [Parameter, Required]
        public TerminalModel Terminal { get; set; } = new();

        /// <summary>
        /// Gets or sets the MudBlazor dialog instance for controlling the dialog.
        /// </summary>
        [CascadingParameter]
        private MudDialogInstance? MudDialog { get; set; }

        /// <summary>
        /// Gets or sets the list of wizard steps to follow in the allocation process.
        /// </summary>
        private List<WizardStepModel> StepsToFollow { get; set; } = new();

        /// <summary>
        /// Stores the QR code data string for the terminal allocation.
        /// </summary>
        public string QrCodeData { get; set; } = string.Empty;

        /// <summary>
        /// Stores the base64 string representation of the QR code image.
        /// </summary>
        public string QRCodeBase64 { get; set; } = string.Empty;

        /// <summary>
        /// Initializes the wizard steps when the component is initialized.
        /// </summary>
        /// <returns>A task representing the asynchronous operation.</returns>
        protected override async Task OnAuthenticatedInitializedAsync()
        {
            // Add the first step to the wizard steps list
            StepsToFollow.Add(new()
            {
                WizardStepIndex = 1,
                WizardStepTitle = Strings.AllocateTerminalStep1,
                WizardStepStatus = (int)WizardStepStatusEnum.Pending,
            });
            // Add the second step to the wizard steps list
            StepsToFollow.Add(new()
            {
                WizardStepIndex = 2,
                WizardStepTitle = Strings.AllocateTerminalStep2,
                WizardStepStatus = (int)WizardStepStatusEnum.Pending,
            });
            // Start the terminal allocation process
            await AllocateTerminal();
            await base.OnAuthenticatedInitializedAsync();
        }

        /// <summary>
        /// Closes the dialog and returns a cancel result.
        /// </summary>
        private void OnCloseDailog(bool result = true) => MudDialog?.Close(DialogResult.Ok(result));

        /// <summary>
        /// Allocates the terminal by calling the API and fetches the QR code if successful.
        /// </summary>
        private async Task AllocateTerminal()
        {
            try
            {
                SetLoading();
                // Call the API to allocate the terminal
                var responseWrapper = await TerminalData.DataApi.TerminalAllocate(new()
                {
                    TerminalId = Terminal.TerminalId,
                });

                if (responseWrapper != null && responseWrapper.IsSuccess)
                {
                    // If allocation is successful, fetch the QR code
                    await FetchQRData(responseWrapper?.Data?.AllocationCode ?? string.Empty);
                }
                else
                {
                    // Show error dialog if allocation fails
                    await ShowDialog(Strings.Error, responseWrapper?.Error?.Message ?? string.Empty, false, Strings.Ok, null);
                    OnCloseDailog(false);
                }
            }
            catch (Exception ex)
            {
                // Show error dialog if an exception occurs
                await ShowDialog(Strings.Error, ex.Message, false, Strings.Ok, null);
            }
            finally
            {
                SetLoading(false);
                _ = InvokeAsync(StateHasChanged);
            }
        }

        /// <summary>
        /// Fetches the QR code data for the allocated terminal using the provided allocation code and sets the base64 string.
        /// </summary>
        /// <param name="allocationCode">The allocation code for the terminal.</param>
        private async Task FetchQRData(string allocationCode)
        {
            try
            {
                // Call the API to get the QR code for the terminal
                var responseWrapper = await TerminalData.DataApi.TerminalAllocateQrCode(new()
                {
                    AllocationCode = allocationCode,
                    TerminalId = Terminal.TerminalId,
                    UserToken = TerminalData.DataApi.BearerToken,
                });

                if (responseWrapper.IsSuccess && responseWrapper != null && responseWrapper.Data != null)
                {
                    // Convert the QR code bytes to a base64 string for display
                    var qrCodeBytes = responseWrapper.Data.GetBytes();
                    if (qrCodeBytes != null && qrCodeBytes.Length != 0)
                    {
                        QRCodeBase64 = $"data:image/png;base64,{Convert.ToBase64String(qrCodeBytes)}";
                        // Compose the QR code data string for display or copy
                        QrCodeData = $"{allocationCode.Replace("-", string.Empty)}|{Terminal.TerminalId}|{Terminal.TenantId}|{TerminalData.DataApi.BaseUrl.Substring(8)}";
                    }
                }
                else
                {
                    // Show error dialog if fetching QR code fails
                    await ShowDialog(Strings.Error, responseWrapper?.Error?.Message ?? string.Empty, false, Strings.Ok, null);
                }
            }
            catch (Exception ex)
            {
                // Show error dialog if an exception occurs
                await ShowDialog(Strings.Error, ex.Message, false, Strings.Ok, null);
            }
            finally
            {
                _ = InvokeAsync(StateHasChanged);
            }
        }

        /// <summary>
        /// Copies the QR code data string to the clipboard using the injected clipboard service.
        /// </summary>
        private async Task CopyQrCodeDataToClipboard()
        {
            if (ClipboardService != null)
            {
                await ClipboardService.SetTextAsync(QrCodeData);
            }
        }
    }
}