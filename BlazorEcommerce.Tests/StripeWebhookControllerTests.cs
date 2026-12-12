using Blazor_Ecommerce_WebAPI.Controllers;
using Blazor_Ecommerce_WebAPI.Helper;
using BlazorEcommerce_Business.Repository.IRepository;
using EcommerceModel;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Identity.UI.Services;
using Microsoft.AspNetCore.Mvc;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.Logging.Abstractions;
using System.Security.Cryptography;
using System.Text;

namespace BlazorEcommerce.Tests;

/// <summary>
/// The webhook must only act on messages that Stripe really signed.
/// </summary>
public class StripeWebhookControllerTests
{
    private const string Secret = "whsec_unit_test_only";

    private readonly FakeOrderRepository _orders = new();

    private static string CompletedEvent(string sessionId, string type = "checkout.session.completed") =>
        "{\"id\":\"evt_test\",\"object\":\"event\",\"api_version\":\"2026-11-17.clover\",\"created\":1765500000,\"pending_webhooks\":1,\"request\":{\"id\":null,\"idempotency_key\":null}," +
        $"\"livemode\":false,\"type\":\"{type}\",\"data\":{{\"object\":{{\"id\":\"{sessionId}\"," +
        "\"object\":\"checkout.session\",\"payment_status\":\"paid\",\"amount_total\":500}}}";

    // Builds the Stripe-Signature header the same way Stripe does
    private static string Sign(string body, string secret = Secret, DateTimeOffset? time = null)
    {
        var timestamp = (time ?? DateTimeOffset.UtcNow).ToUnixTimeSeconds();
        using var hmac = new HMACSHA256(Encoding.UTF8.GetBytes(secret));
        var hash = hmac.ComputeHash(Encoding.UTF8.GetBytes($"{timestamp}.{body}"));
        return $"t={timestamp},v1={Convert.ToHexString(hash).ToLowerInvariant()}";
    }

    private async Task<int> Send(string body, string? signature, string? secret = Secret)
    {
        var settings = new Dictionary<string, string?> { ["Stripe:WebhookSecret"] = secret };
        var configuration = new ConfigurationBuilder().AddInMemoryCollection(settings).Build();
        var confirmation = new PaymentConfirmation(_orders, new NoEmail(), NullLogger<PaymentConfirmation>.Instance);
        var controller = new StripeWebhookController(_orders, confirmation, configuration, NullLogger<StripeWebhookController>.Instance);

        var context = new DefaultHttpContext();
        context.Request.Body = new MemoryStream(Encoding.UTF8.GetBytes(body));
        if (signature != null)
        {
            context.Request.Headers["Stripe-Signature"] = signature;
        }
        controller.ControllerContext = new ControllerContext { HttpContext = context };

        var result = await controller.Receive();
        return result switch
        {
            StatusCodeResult status => status.StatusCode,
            ObjectResult value => value.StatusCode ?? 200,
            _ => throw new InvalidOperationException(result.GetType().Name)
        };
    }

    [Fact]
    public async Task AcceptsASignedPaymentAndLooksUpItsOrder()
    {
        var body = CompletedEvent("cs_test_123");

        Assert.Equal(200, await Send(body, Sign(body)));
        Assert.Equal(new[] { "cs_test_123" }, _orders.SessionsLookedUp);
    }

    [Fact]
    public async Task IgnoresOtherSignedEvents()
    {
        var body = CompletedEvent("cs_test_123", type: "checkout.session.expired");

        Assert.Equal(200, await Send(body, Sign(body)));
        Assert.Empty(_orders.SessionsLookedUp);
    }

    [Fact]
    public async Task RefusesAMessageWithoutASignature()
    {
        Assert.Equal(400, await Send(CompletedEvent("cs_test_123"), signature: null));
        Assert.Empty(_orders.SessionsLookedUp);
    }

    [Fact]
    public async Task RefusesAMessageSignedWithAnotherSecret()
    {
        var body = CompletedEvent("cs_test_123");

        Assert.Equal(400, await Send(body, Sign(body, secret: "whsec_someone_else")));
        Assert.Empty(_orders.SessionsLookedUp);
    }

    [Fact]
    public async Task RefusesAMessageChangedAfterSigning()
    {
        var body = CompletedEvent("cs_test_123");

        Assert.Equal(400, await Send(body.Replace("cs_test_123", "cs_test_999"), Sign(body)));
        Assert.Empty(_orders.SessionsLookedUp);
    }

    [Fact]
    public async Task RefusesAnOldMessageSentAgain()
    {
        var body = CompletedEvent("cs_test_123");

        Assert.Equal(400, await Send(body, Sign(body, time: DateTimeOffset.UtcNow.AddHours(-1))));
        Assert.Empty(_orders.SessionsLookedUp);
    }

    [Fact]
    public async Task ReportsMissingSetupWhenNoSecretIsConfigured()
    {
        var body = CompletedEvent("cs_test_123");

        Assert.Equal(503, await Send(body, Sign(body), secret: null));
    }

    private sealed class NoEmail : IEmailSender
    {
        public Task SendEmailAsync(string email, string subject, string htmlMessage) => Task.CompletedTask;
    }

    // Only the lookup by Stripe session is used by the webhook
    private sealed class FakeOrderRepository : IOrderRepository
    {
        public List<string> SessionsLookedUp { get; } = new();

        public Task<OrderDTO?> GetBySessionId(string sessionId)
        {
            SessionsLookedUp.Add(sessionId);
            return Task.FromResult<OrderDTO?>(null);
        }

        public Task<OrderDTO> GetById(int id, CancellationToken ct = default) => throw new NotSupportedException();
        public Task<IEnumerable<OrderDTO>> GetAll(string? userId = null, string? status = null, CancellationToken ct = default) => throw new NotSupportedException();
        public Task<OrderDTO> Create(OrderDTO orderDTO) => throw new NotSupportedException();
        public Task<bool> UseDatabasePrices(OrderDTO orderDTO, CancellationToken ct = default) => throw new NotSupportedException();
        public Task<bool> IsSessionUsed(string sessionId, CancellationToken ct = default) => throw new NotSupportedException();
        public Task<int> DeleteById(int id) => throw new NotSupportedException();
        public Task<OrderHeaderDTO> UpdateHeader(OrderHeaderDTO orderHeaderDTO) => throw new NotSupportedException();
        public Task<OrderHeaderDTO> MarkPaymentSuccessful(int id, string paymentIntentId) => throw new NotSupportedException();
        public Task<bool> UpdateOrderStatus(int orderId, string status) => throw new NotSupportedException();
        public Task<OrderHeaderDTO> CancelOrder(int Id) => throw new NotSupportedException();
    }
}
