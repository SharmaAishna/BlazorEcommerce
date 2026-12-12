using BlazorEcommerce_Business.Repository.IRepository;
using BlazorEcommerce_Common;
using EcommerceModel;
using Microsoft.AspNetCore.Identity.UI.Services;
using Stripe.Checkout;

namespace Blazor_Ecommerce_WebAPI.Helper
{
    /// <summary>
    /// Confirms a paid order. Used both when the customer comes back from Stripe
    /// and when Stripe sends its webhook, whichever comes first.
    /// </summary>
    public class PaymentConfirmation
    {
        private readonly IOrderRepository _orderRepository;
        private readonly IEmailSender _emailSender;
        private readonly ILogger<PaymentConfirmation> _logger;

        public PaymentConfirmation(IOrderRepository orderRepository, IEmailSender emailSender, ILogger<PaymentConfirmation> logger)
        {
            _orderRepository = orderRepository;
            _emailSender = emailSender;
            _logger = logger;
        }

        /// <summary>The order header when the order is confirmed, or null when Stripe has no matching payment</summary>
        public async Task<OrderHeaderDTO?> ConfirmIfPaid(OrderDTO order)
        {
            if (order.OrderHeader.Status == StaticDetails.Status_Confirmed)
            {
                return order.OrderHeader;
            }
            // Ask Stripe, using the payment session saved with the order
            var session = await new SessionService().GetAsync(order.OrderHeader.SessionId);
            // The payment must be for this order's total. The order is stored in GBP,
            // so the GBP total is kept on the Stripe session when it is created.
            var orderTotal = Currencies.ToMinorUnits(order.OrderHeader.OrderTotal);
            var paidFor = session.Metadata != null && session.Metadata.TryGetValue("base_total_minor", out var value)
                ? value
                : (session.Currency == "gbp" ? session.AmountTotal?.ToString() : null);
            if (session.PaymentStatus != "paid" || paidFor != orderTotal.ToString())
            {
                return null;
            }
            var result = await _orderRepository.MarkPaymentSuccessful(order.OrderHeader.Id, session.PaymentIntentId);
            if (result.Status == StaticDetails.Status_Confirmed)
            {
                // Only the call that confirmed the order sends the email
                await SendConfirmation(order, session);
                return result;
            }
            // Confirmed at the same moment by the other route
            var current = await _orderRepository.GetById(order.OrderHeader.Id);
            return current.OrderHeader?.Status == StaticDetails.Status_Confirmed ? current.OrderHeader : null;
        }

        // Shows what the card was charged when the customer paid in another currency
        private static string Charged(Session session, System.Globalization.CultureInfo culture)
        {
            var currency = session.Currency?.ToUpperInvariant();
            if (currency == null || currency == Currencies.Base || session.AmountTotal == null)
            {
                return "";
            }
            return $"<p>Charged: {Currencies.Format(session.AmountTotal.Value / 100.0, currency, culture)}</p>";
        }

        // The order is already paid, so a mail problem is logged and never shown as a failed order
        private async Task SendConfirmation(OrderDTO order, Session session)
        {
            try
            {
                var pounds = System.Globalization.CultureInfo.GetCultureInfo("en-GB");
                string Safe(string? text) => System.Net.WebUtility.HtmlEncode(text ?? "");
                var items = string.Concat(order.OrderDetails.Select(d =>
                    $"<li>{Safe(d.ProductName)}, size {Safe(d.Size)}, {d.Count} x {d.Price.ToString("c", pounds)}</li>"));
                await _emailSender.SendEmailAsync(order.OrderHeader.Email!, $"Viva Clothing: order {order.OrderHeader.Id} confirmed",
                    $"<p>Hello {Safe(order.OrderHeader.Name)},</p><p>Thank you for your order {order.OrderHeader.Id}.</p>" +
                    $"<ul>{items}</ul><p>Total: {order.OrderHeader.OrderTotal.ToString("c", pounds)}</p>" + Charged(session, pounds));
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Confirmation email for order {OrderId} was not sent", order.OrderHeader.Id);
            }
        }
    }
}
