using Blazor_Ecommerce_WebAPI.Helper;
using BlazorEcommerce_Business.Repository.IRepository;
using BlazorEcommerce_Common;
using EcommerceModel;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Stripe;
using Stripe.Checkout;


namespace Blazor_Ecommerce_WebAPI.Controllers
{
    [Route("api/[controller]/[action]")]
    [ApiController]
    public class StripePaymentController : Controller
    {
        private readonly IConfiguration _configuration;
        private readonly IOrderRepository _orderRepository;
        private readonly ExchangeRateService _exchangeRates;
        public StripePaymentController(IConfiguration configuration, IOrderRepository orderRepository, ExchangeRateService exchangeRates)
        {
            _exchangeRates = exchangeRates;
            _orderRepository = orderRepository;
            _configuration = configuration;
        }
        [HttpPost]
        [ActionName("Create")]
        [Authorize]
        public async Task<IActionResult> Create([FromBody] StripePaymentDTO stripePaymentDTO, CancellationToken ct)
        {
            //No real key yet, only the <StripeKey> placeholder
            if (StripeConfiguration.ApiKey?.StartsWith("sk_") != true && StripeConfiguration.ApiKey?.StartsWith("rk_") != true)
            {
                return StatusCode(StatusCodes.Status503ServiceUnavailable, new ErrorModelDTO()
                {
                    ErrorMessage = "This is a demo shop, so online payment is switched off. Your order was not placed."
                });
            }
            //The browser can send any price, so charge the one in the database
            if (!await _orderRepository.UseDatabasePrices(stripePaymentDTO.Order, ct))
            {
                return BadRequest(new ErrorModelDTO()
                {
                    ErrorMessage = "A product in your basket is no longer for sale. Please check your basket."
                });
            }
            // Convert with the server's own rate, never one sent by the browser
            var currency = Currencies.Normalize(stripePaymentDTO.Currency);
            var rate = currency == null ? null : await _exchangeRates.GetRate(currency);
            if (rate == null)
            {
                return BadRequest(new ErrorModelDTO()
                {
                    ErrorMessage = "Payment in this currency is not available right now. Please choose GBP at the top of the page."
                });
            }
            try
            {
                var domain = _configuration.GetValue<string>("Client_Url");
                var options = new SessionCreateOptions
                {
                    SuccessUrl = domain + stripePaymentDTO.SuccessUrl,
                    CancelUrl = domain + stripePaymentDTO.CancelUrl,
                    LineItems = new List<SessionLineItemOptions>(),
                   // {
                    //    new SessionLineItemOptions()
                        //{
                        //    Price = "price_1MotwRLkdIwHu7ixYcPLm5uZ",
                        //    Quantity = 2,
                        //},
                 //   },
                    Mode = "payment",
                    PaymentMethodTypes = new List<string> { "card" },
                    // The order total in GBP, so a payment can only confirm the order it was made for
                    Metadata = new Dictionary<string, string>
                    {
                        ["base_total_minor"] = Currencies.ToMinorUnits(stripePaymentDTO.Order.OrderHeader.OrderTotal).ToString()
                    }
                };
                foreach (var item in stripePaymentDTO.Order.OrderDetails)
                {
                    var sessionLineItem = new SessionLineItemOptions
                    {
                        PriceData = new SessionLineItemPriceDataOptions
                        {
                            //Stripe counts in the smallest unit: 20.00->2000
                            UnitAmount = Currencies.ToMinorUnits(Currencies.Convert(item.Price, rate.Value)),
                            Currency = currency!.ToLowerInvariant(),
                            ProductData = new SessionLineItemPriceDataProductDataOptions
                            {
                                Name = item.ProductName
                            }

                        },
                        Quantity = item.Count
                    };
                    options.LineItems.Add(sessionLineItem);
                }
                    var service = new SessionService();
                    Session session = service.Create(options);
                    return Ok(new SuccessModelDTO()
                    {
                        Data = session.Id,
                        RedirectUrl = session.Url
                    });
                                
            }
            catch (Exception ex)
            {
                return BadRequest(new ErrorModelDTO()
                {
                    ErrorMessage = ex.Message
                });
            }

        }
    }
}
