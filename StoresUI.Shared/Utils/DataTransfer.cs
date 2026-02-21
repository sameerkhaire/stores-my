using StoreInterface.Models.Trans;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace StoresUI.Shared.Utils
{
    public class DataTransfer
    {
        public static readonly Lazy<DataTransfer> instance = new Lazy<DataTransfer>(() => new DataTransfer());

        public static DataTransfer Instance => instance.Value;

        public DataTransfer()
        {
            // Private constructor to prevent instantiation from outside
        }

        public event EventHandler<Dictionary<string,object>> cartHandler;

        public event EventHandler<Dictionary<string, string>> dataHandler;

        public event EventHandler<Tuple<string,IDictionary<string,string>?>> receiveStatus;

        public event EventHandler<(string tag, string message)> LogReceiver;

        public void SendCart(Dictionary<string,object> cart)
        {
            cartHandler?.Invoke(this, cart);
        }

      
        public void SendStatus(string text,IDictionary<string,string>? paymentData)
        {
            receiveStatus?.Invoke(this, Tuple.Create(text,paymentData));
        }

        public void SendLog(string tag, string message)
        {
            LogReceiver?.Invoke(this, (tag, message));
        }

        public void OnDataReceived(Dictionary<string, string> data)
        {
            dataHandler?.Invoke(this, data);
        }

    }
}
