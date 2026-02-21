using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace StoreUI.Pages.Services
{
    public class PendingBarcodeStore
    {
        private string? _pending;

        /// <summary>
        /// Stores the latest scanned barcode to be consumed later.
        /// </summary>
        public void Set(string barcode) => _pending = barcode;

        /// <summary>
        /// Returns the pending barcode once and clears it immediately.
        /// </summary>
        public bool TryConsume(out string? barcode)
        {
            barcode = _pending;
            _pending = null;
            return !string.IsNullOrWhiteSpace(barcode);
        }
    }
}
