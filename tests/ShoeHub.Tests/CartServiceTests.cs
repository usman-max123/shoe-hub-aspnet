using ShoeHub.Web.Services;

namespace ShoeHub.Tests;

public class CartServiceTests
{
    [Fact]
    public async Task Add_NewProduct_CreatesCartAndItem()
    {
        using var t = new TestDb();
        var (user, _, product) = TestData.SeedBasics(t.Db);
        var cart = new CartService(t.Db, TestData.Pricing());

        var result = await cart.AddAsync(user.Id, product.Id, 2);

        Assert.True(result.Succeeded);
        Assert.Equal(2, await cart.CountAsync(user.Id));
    }

    [Fact]
    public async Task Add_SameProductTwice_AccumulatesQuantity()
    {
        using var t = new TestDb();
        var (user, _, product) = TestData.SeedBasics(t.Db, stock: 10);
        var cart = new CartService(t.Db, TestData.Pricing());

        await cart.AddAsync(user.Id, product.Id, 2);
        await cart.AddAsync(user.Id, product.Id, 3);

        var view = await cart.GetCartAsync(user.Id);
        Assert.Single(view.Lines);
        Assert.Equal(5, view.Lines[0].Quantity);
    }

    [Fact]
    public async Task Add_MoreThanStock_IsRejected()
    {
        using var t = new TestDb();
        var (user, _, product) = TestData.SeedBasics(t.Db, stock: 3);
        var cart = new CartService(t.Db, TestData.Pricing());

        var result = await cart.AddAsync(user.Id, product.Id, 4);

        Assert.False(result.Succeeded);
        Assert.Equal(0, await cart.CountAsync(user.Id));
    }

    [Theory]
    [InlineData(0)]
    [InlineData(-2)]
    public async Task Add_InvalidQuantity_IsRejected(int quantity)
    {
        using var t = new TestDb();
        var (user, _, product) = TestData.SeedBasics(t.Db);
        var cart = new CartService(t.Db, TestData.Pricing());

        var result = await cart.AddAsync(user.Id, product.Id, quantity);

        Assert.False(result.Succeeded);
    }

    [Fact]
    public async Task Add_HiddenProduct_IsRejected()
    {
        using var t = new TestDb();
        var (user, _, product) = TestData.SeedBasics(t.Db);
        product.IsAvailable = false;
        t.Db.SaveChanges();
        var cart = new CartService(t.Db, TestData.Pricing());

        Assert.False((await cart.AddAsync(user.Id, product.Id, 1)).Succeeded);
    }

    [Fact]
    public async Task GetCart_CalculatesSubtotalShippingAndTotal()
    {
        using var t = new TestDb();
        var (user, _, product) = TestData.SeedBasics(t.Db, price: 40m);
        var cart = new CartService(t.Db, TestData.Pricing(fee: 5m, freeFrom: 150m));
        await cart.AddAsync(user.Id, product.Id, 2);

        var view = await cart.GetCartAsync(user.Id);

        Assert.Equal(80m, view.SubTotal);
        Assert.Equal(5m, view.ShippingFee);
        Assert.Equal(85m, view.Total);
    }

    [Fact]
    public async Task Remove_DeletesItem()
    {
        using var t = new TestDb();
        var (user, _, product) = TestData.SeedBasics(t.Db);
        var cart = new CartService(t.Db, TestData.Pricing());
        await cart.AddAsync(user.Id, product.Id, 1);

        var result = await cart.RemoveAsync(user.Id, product.Id);

        Assert.True(result.Succeeded);
        Assert.Equal(0, await cart.CountAsync(user.Id));
    }
}
