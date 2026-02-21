using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace Store.MAUI
{
    using System;
    using System.Threading;

    public class TransactionIdentifierGenerator
    {
        private const int ReferenceNumberLength = 16;
        private const int TicketNumberLength = 6;
        private static int ticketCounter = 1;
        private static readonly Random random = new Random();

        public static string GenerateReferenceNumber()
        {
            char[] referenceNumber = new char[ReferenceNumberLength];

            for (int i = 0; i < ReferenceNumberLength; i++)
            {
                referenceNumber[i] = (char)('0' + random.Next(10)); // Append a random digit (0-9)
            }

            return new string(referenceNumber);
        }

        public static string GenerateTicketNumber()
        {
            int ticketNumber = Interlocked.Increment(ref ticketCounter);

            if (ticketNumber > 999999)
            {
                Interlocked.Exchange(ref ticketCounter, 1); // Reset the counter when exceeding 999999
                ticketNumber = Interlocked.Increment(ref ticketCounter);
            }

            return ticketNumber.ToString("D6"); // Format the number to ensure it's 6 digits long
        }
    }

}
