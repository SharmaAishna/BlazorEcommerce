using BlazorEcommerce_Business.Repository;
using BlazorEcommerce_DataAccessLayer;
using BlazorEcommerce_DataAccessLayer.Data;
using EcommerceModel;
using Microsoft.Data.Sqlite;
using Microsoft.EntityFrameworkCore;

namespace BlazorEcommerce.Tests;

/// <summary>
/// Creating a product, run against a real SQLite database in memory.
/// </summary>
public class ProductRepositoryTests : IDisposable
{
    private readonly SqliteConnection _connection;
    private readonly ApplicationDbContext _db;
    private readonly ProductRepository _repository;
    private readonly int _categoryId;

    public ProductRepositoryTests()
    {
        _connection = new SqliteConnection("Data Source=:memory:");
        _connection.Open();
        _db = new ApplicationDbContext(new DbContextOptionsBuilder<ApplicationDbContext>().UseSqlite(_connection).Options);
        _db.Database.EnsureCreated();
        var category = new Category { Name = "Women's Dresses", CreateDate = DateTime.Now };
        _db.Categories.Add(category);
        _db.SaveChanges();
        _db.ChangeTracker.Clear();
        _categoryId = category.Id;
        _repository = new ProductRepository(_db);
    }

    public void Dispose()
    {
        _db.Dispose();
        _connection.Dispose();
    }

    private ProductDTO NewDress() => new()
    {
        Name = "Blue dress", Description = "Cotton", Color = "Blue", ImageUrl = "/images/blue.jpg", CategoryId = _categoryId,
        Category = new CategoryDTO { Id = _categoryId, Name = "Women's Dresses" },
        ProductPrices = new List<ProductPriceDTO>(),
    };

    [Fact]
    public async Task Create_links_the_existing_category_without_inserting_it_again()
    {
        var saved = await _repository.Create(NewDress());

        Assert.True(saved.Id > 0);
        Assert.Equal(1, await _db.Categories.CountAsync());
        Assert.Equal(_categoryId, (await _db.Products.SingleAsync()).CategoryId);
    }

    [Fact]
    public async Task Create_adds_only_new_prices()
    {
        var dress = NewDress();
        dress.ProductPrices.Add(new ProductPriceDTO { Size = "M", Price = 8 });

        await _repository.Create(dress);

        var price = await _db.ProductPrices.SingleAsync();
        Assert.Equal(("M", 8.0), (price.Size, price.Price!.Value));
    }
}
