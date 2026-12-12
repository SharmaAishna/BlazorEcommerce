using BlazorEcommerce_Business.Mapper;
using BlazorEcommerce_Business.Repository;
using BlazorEcommerce_Common;
using BlazorEcommerce_DataAccessLayer;
using BlazorEcommerce_DataAccessLayer.Data;
using EcommerceModel;
using Microsoft.Data.Sqlite;
using System.Data.Common;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Diagnostics;

namespace BlazorEcommerce.Tests;

/// <summary>
/// Order rules that protect payments, run against a real SQLite database in memory.
/// </summary>
public class OrderRepositoryTests : IDisposable
{
    private readonly SqliteConnection _connection;
    private readonly ApplicationDbContext _db;
    private readonly OrderRespository _repository;

    public OrderRepositoryTests()
    {
        _connection = new SqliteConnection("Data Source=:memory:");
        _connection.Open();
        _db = new ApplicationDbContext(new DbContextOptionsBuilder<ApplicationDbContext>().UseSqlite(_connection).Options);
        _db.Database.EnsureCreated();

        var category = new Category { Name = "Women's Dresses", CreateDate = DateTime.Now };
        var dress = new Product
        {
            Name = "Orange dress", Description = "Test", Color = "Orange", ImageUrl = "/images/dress.jpg", Category = category,
            ProductPrices = new List<ProductPrice> { new() { Size = "M", Price = 5 }, new() { Size = "L", Price = null } }
        };
        _db.Products.Add(dress);
        _db.SaveChanges();

        _repository = new OrderRespository(_db);
    }

    public void Dispose()
    {
        _db.Dispose();
        _connection.Dispose();
    }

    private int DressId => _db.Products.Single().Id;

    private OrderDTO OrderFromBrowser(string size, int count, double price) => new()
    {
        OrderHeader = new OrderHeaderDTO { OrderTotal = price * count },
        OrderDetails = new List<OrderDetailDTO>
        {
            new() { ProductId = DressId, Size = size, Count = count, Price = price, ProductName = "Changed in the browser" }
        }
    };

    private OrderHeader SavePendingOrder(string sessionId)
    {
        var header = new OrderHeader
        {
            UserId = "customer-1", OrderTotal = 5, OrderDate = DateTime.Now, ShippingDate = DateTime.Now,
            Status = StaticDetails.Status_Pending, SessionId = sessionId, Name = "Test Customer", PhoneNumber = "07000000000",
            StreetAddress = "1 Test Street", City = "London", State = "England", PostalCode = "SW1A 1AA", Email = "customer@example.test"
        };
        _db.OrderHeaders.Add(header);
        _db.SaveChanges();
        return header;
    }

    [Fact]
    public async Task UseDatabasePrices_ReplacesPricesAndNamesSentByTheBrowser()
    {
        var order = OrderFromBrowser("M", count: 2, price: 0.01);

        Assert.True(await _repository.UseDatabasePrices(order));

        var item = Assert.Single(order.OrderDetails);
        Assert.Equal(5, item.Price);
        Assert.Equal("Orange dress", item.ProductName);
        Assert.Equal(10, order.OrderHeader.OrderTotal);
    }

    [Theory]
    [InlineData("XL", 1)] // size that does not exist
    [InlineData("L", 1)]  // size without a price
    [InlineData("M", 0)]  // nothing ordered
    [InlineData("M", -1)] // negative amount
    public async Task UseDatabasePrices_RefusesItemsThatCannotBeSold(string size, int count)
    {
        Assert.False(await _repository.UseDatabasePrices(OrderFromBrowser(size, count, price: 5)));
    }

    [Fact]
    public async Task UseDatabasePrices_RefusesAnEmptyOrder()
    {
        var order = new OrderDTO { OrderHeader = new OrderHeaderDTO(), OrderDetails = new List<OrderDetailDTO>() };

        Assert.False(await _repository.UseDatabasePrices(order));
    }

    [Fact]
    public async Task MarkPaymentSuccessful_ConfirmsAnOrderOnlyOnce()
    {
        var header = SavePendingOrder("cs_test_once");

        var first = await _repository.MarkPaymentSuccessful(header.Id, "pi_test_1");
        var second = await _repository.MarkPaymentSuccessful(header.Id, "pi_test_2");

        Assert.Equal(StaticDetails.Status_Confirmed, first.Status);
        Assert.Equal("pi_test_1", first.PaymentInternId);
        Assert.Null(second.Status);
        var saved = await _db.OrderHeaders.AsNoTracking().SingleAsync(o => o.Id == header.Id);
        Assert.Equal("pi_test_1", saved.PaymentInternId);
    }

    [Fact]
    public async Task MarkPaymentSuccessful_DoesNotConfirmACancelledOrder()
    {
        var header = SavePendingOrder("cs_test_cancelled");
        header.Status = StaticDetails.Status_Cancelled;
        _db.SaveChanges();

        var result = await _repository.MarkPaymentSuccessful(header.Id, "pi_test");

        Assert.Null(result.Status);
    }

    [Fact]
    public async Task GetBySessionId_FindsTheOrderOfAStripeSession()
    {
        var header = SavePendingOrder("cs_test_find");

        Assert.Equal(header.Id, (await _repository.GetBySessionId("cs_test_find"))?.OrderHeader.Id);
        Assert.Null(await _repository.GetBySessionId("cs_test_other"));
        Assert.True(await _repository.IsSessionUsed("cs_test_find"));
        Assert.False(await _repository.IsSessionUsed("cs_test_other"));
    }

    [Fact]
    public async Task UseDatabasePrices_ReadsTheWholeBasketInOneQuery()
    {
        var counter = new QueryCounter();
        using var db = new ApplicationDbContext(new DbContextOptionsBuilder<ApplicationDbContext>()
            .UseSqlite(_connection).AddInterceptors(counter).Options);
        var repository = new OrderRespository(db);
        var order = OrderFromBrowser("M", 1, 0.01);
        for (int i = 0; i < 4; i++)
        {
            order.OrderDetails.Add(new() { ProductId = DressId, Size = "M", Count = 1, Price = 0.01 });
        }

        Assert.True(await repository.UseDatabasePrices(order));
        Assert.Equal(25, order.OrderHeader.OrderTotal);
        Assert.Equal(1, counter.Queries);
    }

    [Fact]
    public async Task Create_SavesTheOrderWithAllItsLines()
    {
        var header = SavePendingOrder("cs_test_create");
        _db.OrderHeaders.Remove(header);
        _db.SaveChanges();
        var order = OrderFromBrowser("M", 2, 5);
        order.OrderHeader = AppMapper.ToDto(new OrderHeader
        {
            UserId = header.UserId, OrderTotal = 10, OrderDate = DateTime.Now, ShippingDate = DateTime.Now, Status = StaticDetails.Status_Pending,
            Name = header.Name, PhoneNumber = header.PhoneNumber, StreetAddress = header.StreetAddress, City = header.City,
            State = header.State, PostalCode = header.PostalCode, Email = header.Email
        });

        var saved = await _repository.Create(order);

        var lines = await _db.OrderDetails.Where(d => d.OrderHeaderId == saved.OrderHeader.Id).ToListAsync();
        Assert.Single(lines);
        Assert.Equal(2, lines[0].Count);
        Assert.Equal(1, await _db.OrderHeaders.CountAsync());
    }

    [Fact]
    public async Task Reads_StopWhenTheVisitorHasLeft()
    {
        using var left = new CancellationTokenSource();
        left.Cancel();

        await Assert.ThrowsAnyAsync<OperationCanceledException>(() => _repository.GetAll(ct: left.Token));
        await Assert.ThrowsAnyAsync<OperationCanceledException>(() => _repository.UseDatabasePrices(OrderFromBrowser("M", 1, 5), left.Token));
    }

    [Fact]
    public async Task CancelOrder_RefundsAPaidOrderOnceWithAPerOrderKey()
    {
        var header = SavePendingOrder("cs_test_refund");
        header.Status = StaticDetails.Status_Confirmed;
        header.PaymentInternId = "pi_test_refund";
        _db.SaveChanges();
        var stripe = new FakeStripe();
        var previous = Stripe.StripeConfiguration.StripeClient;
        Stripe.StripeConfiguration.StripeClient = new Stripe.StripeClient("sk_test_unit_only",
            httpClient: new Stripe.SystemNetHttpClient(new HttpClient(stripe)));
        try
        {
            var first = await _repository.CancelOrder(header.Id);
            var again = await _repository.CancelOrder(header.Id);

            Assert.Equal(StaticDetails.Status_Refunded, first.Status);
            Assert.Equal(StaticDetails.Status_Refunded, again.Status);
            var request = Assert.Single(stripe.Requests);
            Assert.Equal($"refund-order-{header.Id}", request.IdempotencyKey);
            Assert.Contains("payment_intent=pi_test_refund", request.Body);
        }
        finally
        {
            Stripe.StripeConfiguration.StripeClient = previous;
        }
    }

    [Fact]
    public async Task CancelOrder_CancelsAnUnpaidOrderWithoutARefund()
    {
        var header = SavePendingOrder("cs_test_unpaid");

        var result = await _repository.CancelOrder(header.Id);

        Assert.Equal(StaticDetails.Status_Cancelled, result.Status);
    }

    /// <summary>Stands in for api.stripe.com and records each request it receives.</summary>
    private sealed class FakeStripe : HttpMessageHandler
    {
        public List<(string? IdempotencyKey, string Body)> Requests { get; } = new();

        protected override async Task<HttpResponseMessage> SendAsync(HttpRequestMessage request, CancellationToken cancellationToken)
        {
            var body = request.Content == null ? "" : Uri.UnescapeDataString(await request.Content.ReadAsStringAsync(cancellationToken));
            Requests.Add((request.Headers.TryGetValues("Idempotency-Key", out var keys) ? keys.Single() : null, body));
            return new HttpResponseMessage(System.Net.HttpStatusCode.OK)
            {
                Content = new StringContent("""{"id":"re_test","object":"refund","status":"succeeded"}""", System.Text.Encoding.UTF8, "application/json"),
            };
        }
    }

    private sealed class QueryCounter : DbCommandInterceptor
    {
        public int Queries { get; private set; }

        public override ValueTask<InterceptionResult<DbDataReader>> ReaderExecutingAsync(
            DbCommand command, CommandEventData eventData, InterceptionResult<DbDataReader> result, CancellationToken cancellationToken = default)
        {
            Queries++;
            return base.ReaderExecutingAsync(command, eventData, result, cancellationToken);
        }
    }
}
