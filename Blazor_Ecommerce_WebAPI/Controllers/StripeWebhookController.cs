using Blazor_Ecommerce_WebAPI.Helper;
using BlazorEcommerce_Business.Repository.IRepository;
using Microsoft.AspNetCore.Mvc;
using Stripe;
using Stripe.Checkout;

namespace Blazor_Ecommerce_WebAPI.Controllers
{
    /// <summary>
    /// Stripe calls this after a payment, so an order is confirmed even when
    /// the customer closes the page before coming back to the shop.
    /// </summary>
    [Route("api/stripewebhook")]
    [ApiController]
    public class StripeWebhookController : ControllerBase
    {
        private readonly IOrderRepository _orderRepository;
        private readonly PaymentConfirmation _paymentConfirmation;
        private readonly IConfiguration _configuration;
        private readonly ILogger<StripeWebhookController> _logger;

        public StripeWebhookController(IOrderRepository orderRepository, PaymentConfirmation paymentConfirmation,
            IConfiguration configuration, ILogger<StripeWebhookController> logger)
        {
            _orderRepository = orderRepository;
            _paymentConfirmation = paymentConfirmation;
            _configuration = configuration;
            _logger = logger;
        }

        [HttpPost]
        public async Task<IActionResult> Receive()
        {
            var secret = _configuration["Stripe:WebhookSecret"];
            if (string.IsNullOrEmpty(secret) || !secret.StartsWith("whsec_"))
            {
                _logger.LogWarning("Stripe webhook received, but Stripe:WebhookSecret is not set");
                return StatusCode(StatusCodes.Status503ServiceUnavailable);
            }
            var signature = Request.Headers["Stripe-Signature"].ToString();
            if (string.IsNullOrEmpty(signature))
            {
                return BadRequest();
            }
            var json = await new StreamReader(Request.Body).ReadToEndAsync();
            Event stripeEvent;
            try
            {
                // Proves the message really comes from Stripe.
                // The account may use a newer Stripe version than this library, which is fine here.
                stripeEvent = EventUtility.ConstructEvent(json, signature, secret,
                    throwOnApiVersionMismatch: false);
            }
            catch (StripeException)
            {
                return BadRequest();
            }

            if (stripeEvent.Type == "checkout.session.completed" && stripeEvent.Data.Object is Session session)
            {
                // No cancellation here: Stripe reports a payment, so the order is always confirmed in full
                var order = await _orderRepository.GetBySessionId(session.Id);
                if (order == null)
                {
                    // Not one of this shop's orders, for example a payment made in the Stripe dashboard
                    return Ok();
                }
                if (await _paymentConfirmation.ConfirmIfPaid(order) == null)
                {
                    _logger.LogWarning("Stripe says session {SessionId} is complete, but order {OrderId} is not paid in full",
                        session.Id, order.OrderHeader.Id);
                }
            }
            return Ok();
        }
    }
}
