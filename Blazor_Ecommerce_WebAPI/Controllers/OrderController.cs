using BlazorEcommerce_Business.Repository.IRepository;
using BlazorEcommerce_Common;
using EcommerceModel;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Http;
using Blazor_Ecommerce_WebAPI.Helper;
using Microsoft.AspNetCore.Mvc;


namespace Blazor_Ecommerce_WebAPI.Controllers
{
    [Route("api/[controller]/[action]")]
    [ApiController]
    [Authorize]
    public class OrderController : ControllerBase
    {
        private readonly IOrderRepository _orderRepository;
        private readonly PaymentConfirmation _paymentConfirmation;
        public OrderController(IOrderRepository orderRepository, PaymentConfirmation paymentConfirmation)
        {
            _orderRepository = orderRepository;
            _paymentConfirmation = paymentConfirmation;

        }

        // The id of the signed-in customer, taken from the login token and never from the request
        private string? CurrentUserId => User.FindFirst("Id")?.Value;

        private bool CanSee(OrderHeaderDTO? orderHeader) =>
            orderHeader != null && (User.IsInRole(StaticDetails.Role_Admin) ||
                (CurrentUserId != null && orderHeader.UserId == CurrentUserId));

        /// <summary>
        /// Get All: customers get their own orders, an admin gets every order
        /// </summary>
        /// <returns></returns>

        [HttpGet]

        public async Task<IActionResult> GetAll()
        {
            if (User.IsInRole(StaticDetails.Role_Admin))
            {
                return Ok(await _orderRepository.GetAll());
            }
            if (CurrentUserId == null)
            {
                return Forbid();
            }
            return Ok(await _orderRepository.GetAll(CurrentUserId));
        }

        /// <summary>
        /// Get By Id
        /// </summary>
        /// <param name="orderHeaderId"></param>
        /// <returns></returns>

        [HttpGet("{orderHeaderId}")]
        public async Task<IActionResult> GetById(int? orderHeaderId)
        {
            if (orderHeaderId == null || orderHeaderId == 0)
            {
                return BadRequest(new ErrorModelDTO()
                {
                    ErrorMessage = "Invalid Id",
                    StatusCode = StatusCodes.Status400BadRequest
                });

            }
            var orderHeader = await _orderRepository.GetById(orderHeaderId.Value);
            // Same answer for "not found" and "not yours", so order numbers cannot be guessed
            if (!CanSee(orderHeader?.OrderHeader))
            {
                return NotFound(new ErrorModelDTO()
                {
                    ErrorMessage = "Invalid Id",
                    StatusCode = StatusCodes.Status404NotFound
                });
            }
            return Ok(orderHeader);
        }

        [HttpPost]
        [ActionName("Create")]
        public async Task<IActionResult> Create([FromBody] StripePaymentDTO paymentDTO)
        {
            if (CurrentUserId == null)
            {
                return Forbid();
            }
            var orderHeader = paymentDTO.Order.OrderHeader;
            if (!await _orderRepository.UseDatabasePrices(paymentDTO.Order) ||
                string.IsNullOrEmpty(orderHeader.SessionId) || await _orderRepository.IsSessionUsed(orderHeader.SessionId))
            {
                return BadRequest(new ErrorModelDTO()
                {
                    ErrorMessage = "Your order could not be saved. Please check your basket and try again.",
                    StatusCode = StatusCodes.Status400BadRequest
                });
            }
            orderHeader.Id = 0;
            orderHeader.UserId = CurrentUserId;
            orderHeader.Status = StaticDetails.Status_Pending;
            orderHeader.PaymentInternId = null;
            orderHeader.OrderDate = DateTime.Now;
            var result = await _orderRepository.Create(paymentDTO.Order);
            return Ok(result);
        }

        [HttpPost]
        [ActionName("paymentsuccessful")]
        public async Task<IActionResult> PaymentSuccessful([FromBody] OrderHeaderDTO orderHeaderDTO)
        {
            var order = await _orderRepository.GetById(orderHeaderDTO.Id);
            if (!CanSee(order?.OrderHeader) || string.IsNullOrEmpty(order!.OrderHeader.SessionId))
            {
                return NotFound(new ErrorModelDTO()
                {
                    ErrorMessage = "Invalid Id",
                    StatusCode = StatusCodes.Status404NotFound
                });
            }
            var result = await _paymentConfirmation.ConfirmIfPaid(order);
            if (result == null)
            {
                return BadRequest(new ErrorModelDTO()
                {
                    ErrorMessage = "Stripe has no full payment for this order yet."
                });
            }
            return Ok(result);
        }
    }
}
