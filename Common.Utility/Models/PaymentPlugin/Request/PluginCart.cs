using Common.Utility.Attributes;
using Newtonsoft.Json;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace Common.Utility.Models.PaymentPlugin.Request
{
    public class PluginCart : StandardRequest
    {
        /// <summary>
        /// Pass User Bearer Token used for authorization for API calls. It Should be liken Bearer "Token
        /// </summary>
        [ToHeader(Name = "Authorization")]
        [JsonIgnore]
        public string Token { get; set; } = "";

        public List<PluginCartItem> Items { get; set; } = new List<PluginCartItem>();

        public PluginCart()
        {
        }

        public PluginCart(string token, List<PluginCartItem> pluginCartItems)
        {
            this.Token = token;
            this.Items = pluginCartItems;
        }

        public override bool Equals(object obj)
        {
            if (obj == null || GetType() != obj.GetType())
            {
                return false;
            }

            PluginCart other = (PluginCart)obj;
            return Token == other.Token && Items.SequenceEqual(other.Items);
        }

        public override int GetHashCode()
        {
            return HashCode.Combine(Token, Items);
        }

        public override string ToString()
        {
            return $"Token: {Token}, Items: {string.Join(", ", Items)}";
        }
    }
}
