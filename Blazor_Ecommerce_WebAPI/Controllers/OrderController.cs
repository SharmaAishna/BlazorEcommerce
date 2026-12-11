using BlazorEcommerce_Business.Repository.IRepository;
using BlazorEcommerce_Common;
using EcommerceModel;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Identity.UI.Services;
using Microsoft.AspNetCore.Mvc;
using Stripe.Checkout;


namespace Blazor_Ecommerce_WebAPI.Controllers
{
    [Route("api/[controller]/[action]")]
    [ApiController]
    [Authorize]
    public class OrderController : ControllerBase
    {
        private readonly IOrderRepository _orderRepository;
        private readonly IEmailSender _emailSender;
        private readonly ILogger<OrderController> _logger;
        public OrderController(IOrderRepository orderRepository, IEmailSender emailSender, ILogger<OrderController> logger)
        {
            _orderRepository = orderRepository;
            _emailSender = emailSender;
            _logger = logger;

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
            var service = new SessionService();
            // Use the payment session saved with the order, not the one sent by the browser
            var sessionDetails = service.Get(order.OrderHeader.SessionId);
            // The amount paid must match the order
            if (sessionDetails.PaymentStatus == "paid" &&
                sessionDetails.AmountTotal == (long)Math.Round(order.OrderHeader.OrderTotal * 100))
            {
                var result = await _orderRepository.MarkPaymentSuccessful(order.OrderHeader.Id,
                    sessionDetails.PaymentIntentId);
                if (result == null)
                {
                    return BadRequest(new ErrorModelDTO()
                    {
                        ErrorMessage = "Can't mark payment as successfull"
                    });

                }
                // Only the first time: opening the page again does not confirm the order again
                if (result.Status == StaticDetails.Status_Confirmed)
                {
                    await SendConfirmation(order);
                }
                return Ok(result);
            }
            return BadRequest();
        }

        // The order is already paid, so a mail problem is logged and never shown as a failed order
        private async Task SendConfirmation(OrderDTO order)
        {
            try
            {
                var pounds = System.Globalization.CultureInfo.GetCultureInfo("en-GB");
                string Safe(string? text) => System.Net.WebUtility.HtmlEncode(text ?? "");
                var items = string.Concat(order.OrderDetails.Select(d =>
                    $"<li>{Safe(d.ProductName)}, size {Safe(d.Size)}, {d.Count} x {d.Price.ToString("c", pounds)}</li>"));
                await _emailSender.SendEmailAsync(order.OrderHeader.Email!, $"Viva Clothing: order {order.OrderHeader.Id} confirmed",
                    $"<p>Hello {Safe(order.OrderHeader.Name)},</p><p>Thank you for your order {order.OrderHeader.Id}.</p>" +
                    $"<ul>{items}</ul><p>Total: {order.OrderHeader.OrderTotal.ToString("c", pounds)}</p>");
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Confirmation email for order {OrderId} was not sent", order.OrderHeader.Id);
            }
        }
    }
}
