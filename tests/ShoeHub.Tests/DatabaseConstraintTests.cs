using Microsoft.EntityFrameworkCore;
using ShoeHub.Web.Models;

namespace ShoeHub.Tests;

/// <summary>Proves that the DATABASE itself protects the data: foreign keys, unique indexes and CHECK constraints.</summary>
public class DatabaseConstraintTests
{
    [Fact]
    public async Task Product_WithMissingCategory_ViolatesForeignKey()
    {
        using var t = new TestDb();
        t.Db.Products.Add(new Product { Name = "Orphan", Description = "d", Price = 10m, StockQuantity = 1, CategoryId = 9999 });

        await Assert.ThrowsAsync<DbUpdateException>(() => t.Db.SaveChangesAsync());
    }

    [Fact]
    public async Task Category_DuplicateName_ViolatesUniqueIndex()
    {
        using var t = new TestDb();
        t.Db.Categories.Add(new Category { Name = "Running" });
        await t.Db.SaveChangesAsync();

        t.Db.Categories.Add(new Category { Name = "Running" });
        await Assert.ThrowsAsync<DbUpdateException>(() => t.Db.SaveChangesAsync());
    }

    [Fact]
    public async Task Product_NegativePrice_ViolatesCheckConstraint()
    {
        using var t = new TestDb();
        var category = new Category { Name = "C" };
        t.Db.Products.Add(new Product { Name = "Bad", Description = "d", Price = -5m, StockQuantity = 1, Category = category });

        await Assert.ThrowsAsync<DbUpdateException>(() => t.Db.SaveChangesAsync());
    }

    [Fact]
    public async Task Product_NegativeStock_ViolatesCheckConstraint()
    {
        using var t = new TestDb();
        var category = new Category { Name = "C" };
        t.Db.Products.Add(new Product { Name = "Bad", Description = "d", Price = 5m, StockQuantity = -1, Category = category });

        await Assert.ThrowsAsync<DbUpdateException>(() => t.Db.SaveChangesAsync());
    }

    [Fact]
    public async Task CartItem_ZeroQuantity_ViolatesCheckConstraint()
    {
        using var t = new TestDb();
        var (user, _, product) = TestData.SeedBasics(t.Db);
        var cart = new Cart { UserId = user.Id };
        cart.Items.Add(new CartItem { ProductId = product.Id, Quantity = 0 });
        t.Db.Carts.Add(cart);

        await Assert.ThrowsAsync<DbUpdateException>(() => t.Db.SaveChangesAsync());
    }

    [Fact]
    public async Task CartItem_SameProductTwice_ViolatesUniqueIndex()
    {
        using var t = new TestDb();
        var (user, _, product) = TestData.SeedBasics(t.Db);
        var cart = new Cart { UserId = user.Id };
        cart.Items.Add(new CartItem { ProductId = product.Id, Quantity = 1 });
        cart.Items.Add(new CartItem { ProductId = product.Id, Quantity = 2 });
        t.Db.Carts.Add(cart);

        await Assert.ThrowsAsync<DbUpdateException>(() => t.Db.SaveChangesAsync());
    }

    [Fact]
    public async Task Order_DuplicateOrderNumber_ViolatesUniqueIndex()
    {
        using var t = new TestDb();
        var (user, _, _) = TestData.SeedBasics(t.Db);
        t.Db.Orders.Add(new Order { OrderNumber = "SH-1", UserId = user.Id });
        await t.Db.SaveChangesAsync();

        t.Db.Orders.Add(new Order { OrderNumber = "SH-1", UserId = user.Id });
        await Assert.ThrowsAsync<DbUpdateException>(() => t.Db.SaveChangesAsync());
    }

    [Fact]
    public async Task Review_SecondReviewBySameUser_ViolatesUniqueIndex()
    {
        using var t = new TestDb();
        var (user, _, product) = TestData.SeedBasics(t.Db);
        t.Db.Reviews.Add(new Review { ProductId = product.Id, UserId = user.Id, Rating = 5, Comment = "Great" });
        await t.Db.SaveChangesAsync();

        t.Db.Reviews.Add(new Review { ProductId = product.Id, UserId = user.Id, Rating = 4, Comment = "Again" });
        await Assert.ThrowsAsync<DbUpdateException>(() => t.Db.SaveChangesAsync());
    }

    [Fact]
    public async Task Review_RatingSix_ViolatesCheckConstraint()
    {
        using var t = new TestDb();
        var (user, _, product) = TestData.SeedBasics(t.Db);
        t.Db.Reviews.Add(new Review { ProductId = product.Id, UserId = user.Id, Rating = 6, Comment = "Too good" });

        await Assert.ThrowsAsync<DbUpdateException>(() => t.Db.SaveChangesAsync());
    }

    [Fact]
    public async Task Product_WithOrderHistory_CannotBeDeleted()
    {
        using var t = new TestDb();
        var (user, _, product) = TestData.SeedBasics(t.Db);
        var order = new Order { OrderNumber = "SH-2", UserId = user.Id };
        order.Items.Add(new OrderItem { ProductId = product.Id, ProductName = product.Name, UnitPrice = 10m, Quantity = 1 });
        t.Db.Orders.Add(order);
        await t.Db.SaveChangesAsync();

        t.Db.ChangeTracker.Clear();
        var toDelete = await t.Db.Products.SingleAsync();
        t.Db.Products.Remove(toDelete);
        await Assert.ThrowsAsync<DbUpdateException>(() => t.Db.SaveChangesAsync());
    }

    [Fact]
    public async Task Category_WithProducts_CannotBeDeleted()
    {
        using var t = new TestDb();
        TestData.SeedBasics(t.Db);
        t.Db.ChangeTracker.Clear();
        var category = await t.Db.Categories.SingleAsync();

        t.Db.Categories.Remove(category);
        await Assert.ThrowsAsync<DbUpdateException>(() => t.Db.SaveChangesAsync());
    }

    [Fact]
    public async Task DeletingOrder_RemovesItsItemsAndPayment()
    {
        using var t = new TestDb();
        var (user, _, product) = TestData.SeedBasics(t.Db);
        var order = new Order { OrderNumber = "SH-3", UserId = user.Id, Payment = new Payment { Amount = 10m } };
        order.Items.Add(new OrderItem { ProductId = product.Id, ProductName = "x", UnitPrice = 10m, Quantity = 1 });
        t.Db.Orders.Add(order);
        await t.Db.SaveChangesAsync();

        t.Db.Orders.Remove(order);
        await t.Db.SaveChangesAsync();

        Assert.Empty(t.Db.OrderItems);
        Assert.Empty(t.Db.Payments);
    }
}
