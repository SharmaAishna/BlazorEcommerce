using EcommerceModel;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace BlazorEcommerce_Business.Repository.IRepository
{
    public interface IOrderRepository
    {
        public Task<OrderDTO> GetById(int id, CancellationToken ct = default);
        public Task<IEnumerable<OrderDTO>> GetAll(string? userId = null, string? status = null, CancellationToken ct = default);
        public Task<OrderDTO> Create(OrderDTO orderDTO);
        /// <summary>Sets names, prices and the total from the database. False if a product or size is not for sale</summary>
        public Task<bool> UseDatabasePrices(OrderDTO orderDTO, CancellationToken ct = default);
        public Task<bool> IsSessionUsed(string sessionId, CancellationToken ct = default);
        public Task<OrderDTO?> GetBySessionId(string sessionId);
        public Task<int> DeleteById(int id);
        public Task<OrderHeaderDTO> UpdateHeader(OrderHeaderDTO orderHeaderDTO);
        public Task<OrderHeaderDTO> MarkPaymentSuccessful(int id,string paymentIntentId);
        public Task<bool> UpdateOrderStatus(int orderId, string status);
        public Task<OrderHeaderDTO> CancelOrder(int Id);
    }
}
