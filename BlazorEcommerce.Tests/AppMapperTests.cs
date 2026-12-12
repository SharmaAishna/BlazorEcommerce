using BlazorEcommerce_Business.Mapper;
using BlazorEcommerce_DataAccessLayer;
using BlazorEcommerce_DataAccessLayer.ViewModel;
using EcommerceModel;

namespace BlazorEcommerce.Tests;

/// <summary>
/// The mapper must copy every field, and must not crash on links a query did not load.
/// </summary>
public class AppMapperTests
{
    [Fact]
    public void Product_without_loaded_category_or_prices_maps_safely()
    {
        var product = new Product { Id = 3, Name = "Orange dress", Category = null!, ProductPrices = null! };

        var dto = product.ToDto();

        Assert.Equal("Orange dress", dto.Name);
        Assert.Null(dto.Category);
        Assert.Empty(dto.ProductPrices);
    }

    [Fact]
    public void Product_with_category_and_prices_is_copied_in_full()
    {
        var product = new Product
        {
            Id = 3, Name = "Orange dress", Description = "Silk", Color = "Orange", ImageUrl = "/images/d.jpg",
            ShopFavorites = true, CustomerFavorite = true, CategoryId = 1,
            Category = new Category { Id = 1, Name = "Dresses" },
            ProductPrices = new List<ProductPrice> { new() { Id = 7, ProductId = 3, Size = "M", Price = 5 } },
        };

        var dto = product.ToDto();

        Assert.Equal(("Silk", "Orange", "/images/d.jpg", true, true, 1), (dto.Description, dto.Color, dto.ImageUrl, dto.ShopFavorites, dto.CustomerFavorite, dto.CategoryId));
        Assert.Equal("Dresses", dto.Category.Name);
        Assert.Equal(("M", 5.0, 7), (dto.ProductPrices.Single().Size, dto.ProductPrices.Single().Price, dto.ProductPrices.Single().Id));
    }

    [Fact]
    public void Product_from_a_form_without_category_or_prices_maps_safely()
    {
        var dto = new ProductDTO { Id = 3, Name = "Orange dress", CategoryId = 1, Category = null!, ProductPrices = null! };

        var entity = dto.ToEntity();

        Assert.Equal(("Orange dress", 1), (entity.Name, entity.CategoryId));
        Assert.Null(entity.Category);
        Assert.Empty(entity.ProductPrices);
    }

    [Fact]
    public void Size_without_a_price_shows_as_zero()
    {
        Assert.Equal(0, new ProductPrice { Size = "L", Price = null }.ToDto().Price);
    }

    [Fact]
    public void Order_line_from_the_browser_never_carries_a_product_to_insert()
    {
        var line = new OrderDetailDTO { ProductId = 3, Count = 2, Price = 5, Size = "M", ProductName = "Orange dress", Product = new ProductDTO { Id = 3 } };

        var entity = line.ToEntity();

        Assert.Null(entity.Product);
        Assert.Equal((3, 2, 5.0, "M", "Orange dress"), (entity.ProductId, entity.Count, entity.Price, entity.Size, entity.ProductName));
    }

    [Fact]
    public void Order_that_was_not_found_maps_to_empty_parts()
    {
        var dto = new Order { OrderHeader = null!, OrderDetails = null! }.ToDto();

        Assert.Null(dto.OrderHeader);
        Assert.Empty(dto.OrderDetails);
    }

    [Fact]
    public void Order_header_keeps_every_field_both_ways()
    {
        var header = new OrderHeader
        {
            Id = 9, UserId = "u1", OrderTotal = 11.98, OrderDate = new DateTime(2026, 12, 12), ShippingDate = new DateTime(2026, 12, 14),
            Status = "Confirmed", SessionId = "cs_1", PaymentInternId = "pi_1", Name = "N", PhoneNumber = "+31 6", StreetAddress = "S",
            State = "ST", City = "C", PostalCode = "P", Email = "e@example.test", Tracking = "T", Carrier = "CA",
        };

        var back = header.ToDto().ToEntity();

        foreach (var property in typeof(OrderHeader).GetProperties())
        {
            Assert.Equal(property.GetValue(header), property.GetValue(back));
        }
    }
}
