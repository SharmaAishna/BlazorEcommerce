
 using AutoMapper;
using BlazorEcommerce_Business.Repository.IRepository;
using BlazorEcommerce_Common;
using BlazorEcommerce_DataAccessLayer;
using BlazorEcommerce_DataAccessLayer.Data;
using BlazorEcommerce_DataAccessLayer.ViewModel;
using EcommerceModel;
using Microsoft.EntityFrameworkCore;
using Stripe;


namespace BlazorEcommerce_Business.Repository
{
    public class OrderRespository : IOrderRepository
    {
        private readonly ApplicationDbContext _db;
        private readonly IMapper _mapper;

        public OrderRespository(ApplicationDbContext db, IMapper mapper)
        {
            _db = db;
            _mapper = mapper;
        }

        public async Task<OrderHeaderDTO> CancelOrder(int Id)
        {
           var OrderHeader=await _db.OrderHeaders.FindAsync(Id);
            if(OrderHeader == null)
            {
                return new OrderHeaderDTO();
            }
            if (OrderHeader.Status == StaticDetails.Status_Pending)
            {
                OrderHeader.Status= StaticDetails.Status_Cancelled;
                await _db.SaveChangesAsync();
            }
            if(OrderHeader.Status == StaticDetails.Status_Confirmed)
            {
                //refund
                var options = new RefundCreateOptions
                { 
                   Reason=RefundReasons.RequestedByCustomer,
                   //not providing amount as it will return complete payment based on paymentIntentID
                   PaymentIntent=OrderHeader.PaymentInternId
                };
                var service = new RefundService();
                Refund refund=service.Create(options);
                OrderHeader.Status = StaticDetails.Status_Refunded;
                await _db.SaveChangesAsync();

            }
            return _mapper.Map<OrderHeader,OrderHeaderDTO>(OrderHeader);
        }

        public async Task<OrderDTO> Create(OrderDTO orderDTO)
        {
            try
            {
                var obj = _mapper.Map<OrderDTO, Order>(orderDTO);
                if(obj.OrderHeader != null && obj.OrderDetails!=null)
                {
                    // Header and lines are saved together, or not at all
                    await using var transaction = await _db.Database.BeginTransactionAsync();
                    _db.OrderHeaders.Add(obj.OrderHeader);
                    await _db.SaveChangesAsync();

                    foreach (var details in obj.OrderDetails)
                    {
                        details.OrderHeaderId = obj.OrderHeader.Id;

                    }
                    _db.OrderDetails.AddRange(obj.OrderDetails);
                    await _db.SaveChangesAsync();
                    await transaction.CommitAsync();

                    return new OrderDTO()
                    {
                        OrderHeader = _mapper.Map<OrderHeader, OrderHeaderDTO>(obj.OrderHeader),
                        OrderDetails = _mapper.Map<IEnumerable<OrderDetail>, IEnumerable<OrderDetailDTO>>(obj.OrderDetails).ToList()
                    };

                }

            }
            catch (Exception ex)
            {
               throw new Exception(ex.ToString());
            }
            return orderDTO;

        }

        public async Task<bool> UseDatabasePrices(OrderDTO orderDTO, CancellationToken ct = default)
        {
            if (orderDTO?.OrderHeader == null || orderDTO.OrderDetails == null || orderDTO.OrderDetails.Count == 0)
            {
                return false;
            }
            // One query for every product in the basket, then match each line in memory
            var productIds = orderDTO.OrderDetails.Select(d => d.ProductId).Distinct().ToList();
            var prices = await _db.ProductPrices.AsNoTracking().Include(p => p.Product)
                .Where(p => productIds.Contains(p.ProductId))
                .ToListAsync(ct);
            double total = 0;
            foreach (var item in orderDTO.OrderDetails)
            {
                var price = prices.FirstOrDefault(p => p.ProductId == item.ProductId && p.Size == item.Size);
                if (price?.Product == null || price.Price is not double unitPrice || unitPrice <= 0 || item.Count < 1)
                {
                    return false;
                }
                item.Price = unitPrice;
                item.ProductName = price.Product.Name;
                total += unitPrice * item.Count;
            }
            orderDTO.OrderHeader.OrderTotal = Math.Round(total, 2);
            return true;
        }

        public async Task<bool> IsSessionUsed(string sessionId, CancellationToken ct = default)
        {
            return await _db.OrderHeaders.AnyAsync(o => o.SessionId == sessionId, ct);
        }

        public async Task<OrderDTO?> GetBySessionId(string sessionId)
        {
            var header = await _db.OrderHeaders.AsNoTracking().FirstOrDefaultAsync(o => o.SessionId == sessionId);
            return header == null ? null : await GetById(header.Id);
        }

        public async Task<int> DeleteById(int id)
        {
            var objHeader = await _db.OrderHeaders.FirstOrDefaultAsync(u => u.Id == id);
            if (objHeader != null)
            {
                var objDetail = await _db.OrderDetails.Where(u => u.OrderHeaderId == id).ToListAsync();
                _db.OrderDetails.RemoveRange(objDetail);
                _db.OrderHeaders.Remove(objHeader);
                return await _db.SaveChangesAsync();
            }
            return 0;
        }

        public async Task<IEnumerable<OrderDTO>> GetAll(string? userId = null, string? status = null, CancellationToken ct = default)
        {
            List<Order> OrderFromDb = new List<Order>();
            IQueryable<OrderHeader> orderHeaders = _db.OrderHeaders;
            if (userId != null)
            {
                orderHeaders = orderHeaders.Where(u => u.UserId == userId);
            }
            if (status != null)
            {
                orderHeaders = orderHeaders.Where(u => u.Status == status);
            }
            List<OrderHeader> orderHeaderList = await orderHeaders.ToListAsync(ct);
            List<OrderDetail> orderDetailList = await _db.OrderDetails
                .Where(u => orderHeaders.Select(h => h.Id).Contains(u.OrderHeaderId))
                .ToListAsync(ct);
            foreach (OrderHeader header in orderHeaderList)
            {
                Order order = new()
                {
                    OrderHeader = header,
                    OrderDetails = orderDetailList.Where(u => u.OrderHeaderId == header.Id),
                };
                OrderFromDb.Add(order);
            }

            return _mapper.Map<IEnumerable<Order>, IEnumerable<OrderDTO>>(OrderFromDb);
        }

        public async Task<OrderDTO> GetById(int id, CancellationToken ct = default)
        {
            Order order = new()
            {

                OrderHeader = await _db.OrderHeaders.FirstOrDefaultAsync(u => u.Id == id, ct),
                OrderDetails = await _db.OrderDetails.Where(u => u.OrderHeaderId == id).ToListAsync(ct),
            };
            if (order != null)
            {
                return _mapper.Map<Order, OrderDTO>(order);
            }
            return new OrderDTO();

        }

        public async Task<OrderHeaderDTO> MarkPaymentSuccessful(int id, string paymentIntentId)
        {
            // One step in the database, so the webhook and the return page cannot both confirm it
            var changed = await _db.OrderHeaders
                .Where(o => o.Id == id && o.Status == StaticDetails.Status_Pending)
                .ExecuteUpdateAsync(s => s
                    .SetProperty(o => o.PaymentInternId, paymentIntentId)
                    .SetProperty(o => o.Status, StaticDetails.Status_Confirmed));
            if (changed == 0)
            {
                return new OrderHeaderDTO();
            }
            var data = await _db.OrderHeaders.AsNoTracking().FirstAsync(o => o.Id == id);
            return _mapper.Map<OrderHeader, OrderHeaderDTO>(data);
        }

        public async Task<OrderHeaderDTO> UpdateHeader(OrderHeaderDTO orderHeaderDTO)
        {
            if (orderHeaderDTO != null)
            {
                //Normal update method
                //var OrderHeader = _mapper.Map<OrderHeaderDTO, OrderHeader>(orderHeaderDTO);
                //_db.OrderHeaders.Update(OrderHeader);
                var orderHeaderFromDb = await _db.OrderHeaders.FirstOrDefaultAsync(u => u.Id == orderHeaderDTO.Id);
                if (orderHeaderFromDb != null)
                {
                    orderHeaderFromDb.Name = orderHeaderDTO.Name;
                    orderHeaderFromDb.PhoneNumber = orderHeaderDTO.PhoneNumber;
                    orderHeaderFromDb.Carrier = orderHeaderDTO.Carrier;
                    orderHeaderFromDb.Tracking = orderHeaderDTO.Tracking;
                    orderHeaderFromDb.StreetAddress = orderHeaderDTO.StreetAddress;
                    orderHeaderFromDb.City = orderHeaderDTO.City;
                    orderHeaderFromDb.State = orderHeaderDTO.State;
                    orderHeaderFromDb.PostalCode = orderHeaderDTO.PostalCode;
                    orderHeaderFromDb.Status = orderHeaderDTO.Status;
                    await _db.SaveChangesAsync();
                    return _mapper.Map<OrderHeader, OrderHeaderDTO>(orderHeaderFromDb);

                }
            }
            return new OrderHeaderDTO();
        }

        public async Task<bool> UpdateOrderStatus(int orderId, string status)
        {
            var data = await _db.OrderHeaders.FindAsync(orderId);
            if (data == null)
            {
                return false;
            }
            data.Status = status;
            if (status == StaticDetails.Status_Shipped)
            {
                data.ShippingDate = DateTime.Now;
            }
            await _db.SaveChangesAsync();
            return true;

        }

    }
}
