using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace EcommerceModel
{
    public class OrderDTO
    {
        public OrderHeaderDTO OrderHeader { get; set; } = null!;
        public List<OrderDetailDTO> OrderDetails { get; set; } = null!;
    }
}
