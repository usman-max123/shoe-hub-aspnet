using Microsoft.EntityFrameworkCore;
using ShoeHub.Web.Data;
using ShoeHub.Web.Models;

namespace ShoeHub.Web.Services;

public class OrderService : IOrderService
{
    private readonly ApplicationDbContext _db;
    private readonly PricingCalculator _pricing;

    public OrderService(ApplicationDbContext db, PricingCalculator pricing)
    {
        _db = db;
        _pricing = pricing;
    }

    public async Task<ServiceResult<Order>> PlaceOrderAsync(string userId, int addressId)
    {
        var address = await _db.Addresses.FirstOrDefaultAsync(a => a.Id == addressId && a.UserId == userId);
        if (address is null) return ServiceResult<Order>.Fail("Please select a valid delivery address.");

        var cart = await _db.Carts
            .Include(c => c.Items).ThenInclude(i => i.Product)
            .FirstOrDefaultAsync(c => c.UserId == userId);
        if (cart is null || cart.Items.Count == 0) return ServiceResult<Order>.Fail("Your cart is empty.");

        // 1) Validate stock BEFORE creating anything.
        foreach (var item in cart.Items)
        {
            var product = item.Product!;
            if (!product.IsAvailable)
                return ServiceResult<Order>.Fail($"'{product.Name}' is no longer available. Please remove it from your cart.");
            if (item.Quantity > product.StockQuantity)
                return ServiceResult<Order>.Fail($"Only {product.StockQuantity} unit(s) of '{product.Name}' left in stock.");
        }

        // 2) Build the order with price snapshots.
        var subTotal = cart.Items.Sum(i => i.Product!.Price * i.Quantity);
        var shipping = _pricing.CalculateShipping(subTotal);
        var total = subTotal + shipping;

        var order = new Order
        {
            OrderNumber = await GenerateOrderNumberAsync(),
            UserId = userId,
            Status = OrderStatus.Pending,
            SubTotal = subTotal,
            ShippingFee = shipping,
            TotalAmount = total,
            ShippingRecipient = address.RecipientName,
            ShippingPhone = address.PhoneNumber,
            ShippingAddress = address.ToSingleLine(),
            Payment = new Payment
            {
                Method = PaymentMethod.CashOnDelivery,
                Status = PaymentStatus.Pending,
                Amount = total
            }
        };

        foreach (var item in cart.Items)
        {
            order.Items.Add(new OrderItem
            {
                ProductId = item.ProductId,
                ProductName = item.Product!.Name,
                UnitPrice = item.Product.Price,
                Quantity = item.Quantity
            });
            // 3) Reduce stock.
            item.Product.StockQuantity -= item.Quantity;
        }

        _db.Orders.Add(order);
        _db.CartItems.RemoveRange(cart.Items);

        try
        {
            // One SaveChanges = one database transaction: order, payment, stock and cart succeed or fail together.
            await _db.SaveChangesAsync();
        }
        catch (DbUpdateConcurrencyException)
        {
            return ServiceResult<Order>.Fail("Stock changed while you were checking out. Please review your cart and try again.");
        }

        return ServiceResult<Order>.Ok(order);
    }

    public async Task<ServiceResult> CancelAsync(int orderId, string? userId, bool isAdmin)
    {
        var order = await _db.Orders
            .Include(o => o.Items)
            .Include(o => o.Payment)
            .FirstOrDefaultAsync(o => o.Id == orderId && (isAdmin || o.UserId == userId));
        if (order is null) return ServiceResult.Fail("Order not found.");

        if (order.Status == OrderStatus.Cancelled) return ServiceResult.Fail("This order is already cancelled.");
        if (order.Status == OrderStatus.Delivered) return ServiceResult.Fail("A delivered order cannot be cancelled.");
        if (!isAdmin && !order.CanBeCancelledByCustomer)
            return ServiceResult.Fail("This order is already being processed and can no longer be cancelled online. Please contact support.");

        return await ApplyCancellationAsync(order);
    }

    public async Task<ServiceResult> UpdateStatusAsync(int orderId, OrderStatus newStatus)
    {
        var order = await _db.Orders
            .Include(o => o.Items)
            .Include(o => o.Payment)
            .FirstOrDefaultAsync(o => o.Id == orderId);
        if (order is null) return ServiceResult.Fail("Order not found.");

        if (order.Status is OrderStatus.Delivered or OrderStatus.Cancelled)
            return ServiceResult.Fail($"A {order.Status} order cannot be changed.");

        if (newStatus == OrderStatus.Cancelled)
            return await ApplyCancellationAsync(order);

        if ((int)newStatus <= (int)order.Status)
            return ServiceResult.Fail("An order status can only move forward.");

        order.Status = newStatus;
        order.UpdatedAt = DateTime.UtcNow;

        // Cash on Delivery: the money is collected when the parcel is delivered.
        if (newStatus == OrderStatus.Delivered && order.Payment is not null)
        {
            order.Payment.Status = PaymentStatus.Paid;
            order.Payment.PaidAt = DateTime.UtcNow;
        }

        await _db.SaveChangesAsync();
        return ServiceResult.Ok();
    }

    // ---------- helpers ----------

    private async Task<ServiceResult> ApplyCancellationAsync(Order order)
    {
        var productIds = order.Items.Select(i => i.ProductId).ToList();
        var products = await _db.Products.Where(p => productIds.Contains(p.Id)).ToListAsync();

        // Return the stock.
        foreach (var item in order.Items)
        {
            var product = products.FirstOrDefault(p => p.Id == item.ProductId);
            if (product is not null) product.StockQuantity += item.Quantity;
        }

        order.Status = OrderStatus.Cancelled;
        order.UpdatedAt = DateTime.UtcNow;
        if (order.Payment is not null) order.Payment.Status = PaymentStatus.Cancelled;

        try
        {
            await _db.SaveChangesAsync();
        }
        catch (DbUpdateConcurrencyException)
        {
            return ServiceResult.Fail("The stock was modified at the same time. Please try again.");
        }

        return ServiceResult.Ok();
    }

    private async Task<string> GenerateOrderNumberAsync()
    {
        for (var attempt = 0; attempt < 5; attempt++)
        {
            var number = $"SH-{DateTime.UtcNow:yyyyMMdd}-{Guid.NewGuid().ToString("N")[..6].ToUpperInvariant()}";
            if (!await _db.Orders.AnyAsync(o => o.OrderNumber == number)) return number;
        }
        // Extremely unlikely; fall back to a longer random part (the unique index still protects us).
        return $"SH-{DateTime.UtcNow:yyyyMMdd}-{Guid.NewGuid().ToString("N")[..10].ToUpperInvariant()}";
    }
}
