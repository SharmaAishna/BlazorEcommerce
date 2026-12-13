using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace EcommerceModel
{
    public class StripePaymentDTO
    {
        public StripePaymentDTO()
        {
            SuccessUrl = "OrderConfirmation";
            CancelUrl= "Summary";
        }
        public OrderDTO Order { get; set; } = null!;
        public string SuccessUrl { get; set; }
        public string CancelUrl { get; set; }
        //Currency the customer sees in the shop, such as EUR. Prices are converted from GBP on the server
        public string Currency { get; set; } = "GBP";
    }
}
