using Microsoft.EntityFrameworkCore;
using ShoeHub.Web.Data;
using ShoeHub.Web.Models;
using ShoeHub.Web.ViewModels;

namespace ShoeHub.Web.Services;

public class CartService : ICartService
{
    private readonly ApplicationDbContext _db;
    private readonly PricingCalculator _pricing;

    public CartService(ApplicationDbContext db, PricingCalculator pricing)
    {
        _db = db;
        _pricing = pricing;
    }

    public async Task<CartViewModel> GetCartAsync(string userId)
    {
        var items = await _db.CartItems.AsNoTracking()
            .Where(i => i.Cart!.UserId == userId)
            .Include(i => i.Product)
            .OrderBy(i => i.Id)
            .ToListAsync();

        var lines = items.Select(i => new CartLineViewModel
        {
            ProductId = i.ProductId,
            Name = i.Product!.Name,
            ImageUrl = i.Product.ImageUrl,
            UnitPrice = i.Product.Price,
            Quantity = i.Quantity,
            StockQuantity = i.Product.StockQuantity,
            IsAvailable = i.Product.IsAvailable
        }).ToList();

        var subTotal = lines.Sum(l => l.LineTotal);
        return new CartViewModel
        {
            Lines = lines,
            SubTotal = subTotal,
            ShippingFee = _pricing.CalculateShipping(subTotal),
            Total = _pricing.CalculateTotal(subTotal),
            FreeShippingThreshold = _pricing.FreeShippingThreshold
        };
    }

    public async Task<int> CountAsync(string userId) =>
        await _db.CartItems.Where(i => i.Cart!.UserId == userId).SumAsync(i => i.Quantity);

    public async Task<ServiceResult> AddAsync(string userId, int productId, int quantity)
    {
        if (quantity < 1) return ServiceResult.Fail("Quantity must be at least 1.");

        var product = await _db.Products.FirstOrDefaultAsync(p => p.Id == productId);
        if (product is null || !product.IsAvailable) return ServiceResult.Fail("This product is not available.");
        if (product.StockQuantity <= 0) return ServiceResult.Fail($"'{product.Name}' is out of stock.");

        var cart = await GetOrCreateCartAsync(userId);
        var item = cart.Items.FirstOrDefault(i => i.ProductId == productId);
        var newQuantity = (item?.Quantity ?? 0) + quantity;

        if (newQuantity > product.StockQuantity)
            return ServiceResult.Fail($"Only {product.StockQuantity} unit(s) of '{product.Name}' are in stock.");

        if (item is null) cart.Items.Add(new CartItem { ProductId = productId, Quantity = quantity });
        else item.Quantity = newQuantity;

        await _db.SaveChangesAsync();
        return ServiceResult.Ok();
    }

    public async Task<ServiceResult> UpdateQuantityAsync(string userId, int productId, int quantity)
    {
        if (quantity < 1) return ServiceResult.Fail("Quantity must be at least 1. Use Remove to delete an item.");

        var item = await _db.CartItems.Include(i => i.Product)
            .FirstOrDefaultAsync(i => i.Cart!.UserId == userId && i.ProductId == productId);
        if (item is null) return ServiceResult.Fail("Item not found in your cart.");

        if (quantity > item.Product!.StockQuantity)
            return ServiceResult.Fail($"Only {item.Product.StockQuantity} unit(s) of '{item.Product.Name}' are in stock.");

        item.Quantity = quantity;
        await _db.SaveChangesAsync();
        return ServiceResult.Ok();
    }

    public async Task<ServiceResult> RemoveAsync(string userId, int productId)
    {
        var item = await _db.CartItems.FirstOrDefaultAsync(i => i.Cart!.UserId == userId && i.ProductId == productId);
        if (item is null) return ServiceResult.Fail("Item not found in your cart.");

        _db.CartItems.Remove(item);
        await _db.SaveChangesAsync();
        return ServiceResult.Ok();
    }

    private async Task<Cart> GetOrCreateCartAsync(string userId)
    {
        var cart = await _db.Carts.Include(c => c.Items).FirstOrDefaultAsync(c => c.UserId == userId);
        if (cart is not null) return cart;

        cart = new Cart { UserId = userId };
        _db.Carts.Add(cart);
        await _db.SaveChangesAsync();
        return cart;
    }
}
