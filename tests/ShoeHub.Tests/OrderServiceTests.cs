using Microsoft.EntityFrameworkCore;
using ShoeHub.Web.Models;
using ShoeHub.Web.Services;

namespace ShoeHub.Tests;

public class OrderServiceTests
{
    private static OrderService NewService(TestDb t) => new(t.Db, TestData.Pricing(fee: 5m, freeFrom: 150m));

    [Fact]
    public async Task PlaceOrder_CreatesOrderAndPayment_ReducesStock_AndClearsCart()
    {
        using var t = new TestDb();
        var (user, address, product) = TestData.SeedBasics(t.Db, stock: 10, price: 40m);
        TestData.AddToCart(t.Db, user.Id, product, 3);

        var result = await NewService(t).PlaceOrderAsync(user.Id, address.Id);

        Assert.True(result.Succeeded, result.Error);
        t.Db.ChangeTracker.Clear();

        var order = await t.Db.Orders.Include(o => o.Items).Include(o => o.Payment).SingleAsync();
        Assert.Equal(OrderStatus.Pending, order.Status);
        Assert.Equal(120m, order.SubTotal);
        Assert.Equal(5m, order.ShippingFee);
        Assert.Equal(125m, order.TotalAmount);
        Assert.Single(order.Items);
        Assert.Equal(PaymentMethod.CashOnDelivery, order.Payment!.Method);
        Assert.Equal(PaymentStatus.Pending, order.Payment.Status);
        Assert.StartsWith("SH-", order.OrderNumber);

        Assert.Equal(7, (await t.Db.Products.SingleAsync()).StockQuantity);
        Assert.Empty(t.Db.CartItems);
    }

    [Fact]
    public async Task PlaceOrder_SavesAddressSnapshot()
    {
        using var t = new TestDb();
        var (user, address, product) = TestData.SeedBasics(t.Db);
        TestData.AddToCart(t.Db, user.Id, product, 1);

        var result = await NewService(t).PlaceOrderAsync(user.Id, address.Id);

        Assert.True(result.Succeeded);
        Assert.Equal("Tester", result.Value!.ShippingRecipient);
        Assert.Contains("Street 1", result.Value.ShippingAddress);
    }

    [Fact]
    public async Task PlaceOrder_FreeShipping_WhenSubtotalAtThreshold()
    {
        using var t = new TestDb();
        var (user, address, product) = TestData.SeedBasics(t.Db, stock: 10, price: 75m);
        TestData.AddToCart(t.Db, user.Id, product, 2); // 150

        var result = await NewService(t).PlaceOrderAsync(user.Id, address.Id);

        Assert.Equal(0m, result.Value!.ShippingFee);
        Assert.Equal(150m, result.Value.TotalAmount);
    }

    [Fact]
    public async Task PlaceOrder_InsufficientStock_FailsAndCreatesNothing()
    {
        using var t = new TestDb();
        var (user, address, product) = TestData.SeedBasics(t.Db, stock: 5);
        TestData.AddToCart(t.Db, user.Id, product, 2);
        product.StockQuantity = 1; // stock dropped after the item was added to the cart
        t.Db.SaveChanges();

        var result = await NewService(t).PlaceOrderAsync(user.Id, address.Id);

        Assert.False(result.Succeeded);
        Assert.Empty(t.Db.Orders);
        t.Db.ChangeTracker.Clear();
        Assert.Equal(1, (await t.Db.Products.SingleAsync()).StockQuantity);
    }

    [Fact]
    public async Task PlaceOrder_EmptyCart_Fails()
    {
        using var t = new TestDb();
        var (user, address, _) = TestData.SeedBasics(t.Db);

        var result = await NewService(t).PlaceOrderAsync(user.Id, address.Id);

        Assert.False(result.Succeeded);
    }

    [Fact]
    public async Task PlaceOrder_WithSomeoneElsesAddress_Fails()
    {
        using var t = new TestDb();
        var (user, _, product) = TestData.SeedBasics(t.Db);
        var (_, otherAddress, _) = TestData.SeedBasics(t.Db, email: "other@shoehub.test");
        TestData.AddToCart(t.Db, user.Id, product, 1);

        var result = await NewService(t).PlaceOrderAsync(user.Id, otherAddress.Id);

        Assert.False(result.Succeeded);
    }

    [Fact]
    public async Task Cancel_ReturnsStock_AndCancelsPayment()
    {
        using var t = new TestDb();
        var (user, address, product) = TestData.SeedBasics(t.Db, stock: 10);
        TestData.AddToCart(t.Db, user.Id, product, 4);
        var service = NewService(t);
        var order = (await service.PlaceOrderAsync(user.Id, address.Id)).Value!;

        var result = await service.CancelAsync(order.Id, user.Id, isAdmin: false);

        Assert.True(result.Succeeded, result.Error);
        t.Db.ChangeTracker.Clear();
        Assert.Equal(10, (await t.Db.Products.SingleAsync()).StockQuantity);
        var saved = await t.Db.Orders.Include(o => o.Payment).SingleAsync();
        Assert.Equal(OrderStatus.Cancelled, saved.Status);
        Assert.Equal(PaymentStatus.Cancelled, saved.Payment!.Status);
    }

    [Fact]
    public async Task Cancel_ByAnotherCustomer_IsRejected()
    {
        using var t = new TestDb();
        var (user, address, product) = TestData.SeedBasics(t.Db);
        TestData.AddToCart(t.Db, user.Id, product, 1);
        var service = NewService(t);
        var order = (await service.PlaceOrderAsync(user.Id, address.Id)).Value!;

        var result = await service.CancelAsync(order.Id, "some-other-user-id", isAdmin: false);

        Assert.False(result.Succeeded);
    }

    [Fact]
    public async Task Cancel_AlreadyShipped_IsRejectedForCustomer()
    {
        using var t = new TestDb();
        var (user, address, product) = TestData.SeedBasics(t.Db);
        TestData.AddToCart(t.Db, user.Id, product, 1);
        var service = NewService(t);
        var order = (await service.PlaceOrderAsync(user.Id, address.Id)).Value!;
        await service.UpdateStatusAsync(order.Id, OrderStatus.Shipped);

        var result = await service.CancelAsync(order.Id, user.Id, isAdmin: false);

        Assert.False(result.Succeeded);
    }

    [Fact]
    public async Task UpdateStatus_Delivered_MarksPaymentPaid()
    {
        using var t = new TestDb();
        var (user, address, product) = TestData.SeedBasics(t.Db);
        TestData.AddToCart(t.Db, user.Id, product, 1);
        var service = NewService(t);
        var order = (await service.PlaceOrderAsync(user.Id, address.Id)).Value!;

        var result = await service.UpdateStatusAsync(order.Id, OrderStatus.Delivered);

        Assert.True(result.Succeeded, result.Error);
        t.Db.ChangeTracker.Clear();
        var saved = await t.Db.Orders.Include(o => o.Payment).SingleAsync();
        Assert.Equal(OrderStatus.Delivered, saved.Status);
        Assert.Equal(PaymentStatus.Paid, saved.Payment!.Status);
        Assert.NotNull(saved.Payment.PaidAt);
    }

    [Fact]
    public async Task UpdateStatus_CannotMoveBackwards()
    {
        using var t = new TestDb();
        var (user, address, product) = TestData.SeedBasics(t.Db);
        TestData.AddToCart(t.Db, user.Id, product, 1);
        var service = NewService(t);
        var order = (await service.PlaceOrderAsync(user.Id, address.Id)).Value!;
        await service.UpdateStatusAsync(order.Id, OrderStatus.Shipped);

        var result = await service.UpdateStatusAsync(order.Id, OrderStatus.Confirmed);

        Assert.False(result.Succeeded);
    }

    [Fact]
    public async Task UpdateStatus_DeliveredOrder_CannotBeChanged()
    {
        using var t = new TestDb();
        var (user, address, product) = TestData.SeedBasics(t.Db);
        TestData.AddToCart(t.Db, user.Id, product, 1);
        var service = NewService(t);
        var order = (await service.PlaceOrderAsync(user.Id, address.Id)).Value!;
        await service.UpdateStatusAsync(order.Id, OrderStatus.Delivered);

        var result = await service.UpdateStatusAsync(order.Id, OrderStatus.Cancelled);

        Assert.False(result.Succeeded);
    }
}
