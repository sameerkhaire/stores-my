#if ANDROID
using NewBinding = NewBindingAndroid.DotNetBinding;
#endif
using Microsoft.AspNetCore.Components.WebView;
using Store.MAUI.Services;
using StoreApi;
using StoreInterface.Enums;
using StoresUI.Shared.Utils;

namespace Store.MAUI
{
    public partial class MainPage : ContentPage
    {
        public string AccountId = "";
        public string ApplicationId = "";
        public string AcceptorId = "";
        public string Token = "";
        public string TransactionId = "";
        public string TerminalId = "";
        public string Amount = "";
        public string TicketNumber = string.Empty;
        public int PORT = 49153;

        public MainPage()
        {
            InitializeComponent();

        }

        public void OnUrlLoading(object sender, UrlLoadingEventArgs e)
        {
            e.UrlLoadingStrategy = UrlLoadingStrategy.OpenInWebView;
        }

#if ANDROID
        NewBinding MobyBindingInstance;
        
        private void InitData()
        {
            var activity = Platform.CurrentActivity;
            var callBack = new DotNetBindingCallback();
            MobyBindingInstance = new NewBinding(activity, callBack);

            DataTransfer.Instance.cartHandler += CartReceived;
        }

        public void CartReceived(object sender, Dictionary<string, object>? data)
        {
            try
            {
                if (data is null) return;

                AccountId = GetValue("accountId", data);
                ApplicationId = GetValue("applicationId", data);
                AcceptorId = GetValue("acceptorId", data);
                Token = GetValue("token", data);
                TransactionId = GetValue("transactionId", data);
                Amount = GetValue("amount", data);
                TicketNumber = GetValue("ticketNumber", data);
                TerminalId = TerminalData.DataApi.StoreUser.TerminalId;

                // Always apply configuration (safe after dispose or context changes)
                MobyBindingInstance?.SetConfiguration(
                    AccountId,
                    ApplicationId,
                    AcceptorId,
                    Token,
                    "i3Store",
                    "1.0.0.0",
                    TerminalId,
                    "", // Identifier resolved after scan
                    "", // IP (unused for BT)
                    PORT
                );

                // Start the transaction (Bluetooth path)
                MobyBindingInstance?.StartTransactionAuto(
                    Amount,
                    TicketNumber,
                    TransactionId
                );
            }
            catch (Exception ex)
            {
                DataTransfer.Instance?.SendLog("CartReceived.Error", ex.ToString());
            }
        }

        private static string GetValue(string key, Dictionary<string, object>? data)
            => string.IsNullOrWhiteSpace(key) || data is null
                ? string.Empty
                : (data.TryGetValue(key, out var value) ? value?.ToString() ?? string.Empty : string.Empty);

       /* private void ScanDeviceReceived(object sender, string[] data)
        {
            if (data.Length == 0) return;

            var amt = data.Length > 1 ? data[1] : "10";

            // Apply configuration each time (keeps logic simple)
            TerminalId = TerminalData.DataApi.StoreUser.TerminalId;
            MobyBindingInstance?.SetConfiguration(
                AccountId,
                ApplicationId,
                AcceptorId,
                Token,
                "i3Store",
                "1.0.0.0",
                TerminalId,
                "",
                "",
                PORT
            );

            MobyBindingInstance?.StartTransactionAuto(
                amt,
                TicketNumber,
                TransactionId
            );
        }*/

        private static string GenerateFallbackTicket()
        {
            var rnd = new Random();
            return rnd.Next(0, 999999).ToString("D6");
        }

        public class DotNetBindingCallback : Java.Lang.Object, NewBindingAndroid.DotNetBinding.ICallback
        {
            public void OnSendStatus(string? status, IDictionary<string, string>? data)
                => DataTransfer.Instance?.SendStatus(status, data);

            public void Log(string? tag, string? message)
                => DataTransfer.Instance?.SendLog(tag, message);

         
        }
#endif

        protected override void OnAppearing()
        {
            base.OnAppearing();
#if ANDROID
            InitData();
#endif

        }

        protected override void OnDisappearing()
        {
            base.OnDisappearing();
#if ANDROID
            try
            {
                MobyBindingInstance?.Dispose();
                DataTransfer.Instance.cartHandler -= CartReceived;
            }
            catch (Exception ex)
            {
                DataTransfer.Instance?.SendLog("OnDisappearing.DisposeError", ex.ToString());
            }
#endif
        }
    }
}