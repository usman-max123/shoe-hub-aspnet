using Microsoft.Data.Sqlite;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Options;
using ShoeHub.Web.Configuration;
using ShoeHub.Web.Data;
using ShoeHub.Web.Models;
using ShoeHub.Web.Services;

namespace ShoeHub.Tests;

/// <summary>
/// A throw-away in-memory SQLite database created from the real EF model.
/// SQLite enforces foreign keys, unique indexes and CHECK constraints, so these tests exercise the schema rules.
/// </summary>
public sealed class TestDb : IDisposable
{
    private readonly SqliteConnection _connection;
    public ApplicationDbContext Db { get; }

    public TestDb()
    {
        _connection = new SqliteConnection("DataSource=:memory:;Foreign Keys=True");
        _connection.Open();
        var options = new DbContextOptionsBuilder<ApplicationDbContext>().UseSqlite(_connection).Options;
        Db = new ApplicationDbContext(options);
        Db.Database.EnsureCreated();
    }

    public void Dispose()
    {
        Db.Dispose();
        _connection.Dispose();
    }
}

internal static class TestData
{
    public static PricingCalculator Pricing(decimal fee = 5m, decimal freeFrom = 150m) =>
        new(Options.Create(new ShopOptions { ShippingFee = fee, FreeShippingThreshold = freeFrom }));

    public static (ApplicationUser User, Address Address, Product Product) SeedBasics(
        ApplicationDbContext db, int stock = 10, decimal price = 100m, string email = "tester@shoehub.test")
    {
        var user = new ApplicationUser { UserName = email, Email = email };
        var category = new Category { Name = "Cat-" + Guid.NewGuid().ToString("N")[..6] };
        var product = new Product
        {
            Name = "Test Shoe", Description = "Test description", Price = price,
            StockQuantity = stock, Category = category, ImagePath = "/images/x.png"
        };
        var address = new Address
        {
            User = user, Label = "Home", RecipientName = "Tester", PhoneNumber = "03001234567",
            Line1 = "Street 1", City = "Lahore", PostalCode = "54000"
        };
        db.AddRange(user, category, product, address);
        db.SaveChanges();
        return (user, address, product);
    }

    public static void AddToCart(ApplicationDbContext db, string userId, Product product, int quantity)
    {
        var cart = db.Carts.FirstOrDefault(c => c.UserId == userId);
        if (cart is null)
        {
            cart = new Cart { UserId = userId };
            db.Carts.Add(cart);
        }
        cart.Items.Add(new CartItem { Product = product, Quantity = quantity });
        db.SaveChanges();
    }
}
