using System.Security.Claims;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using ShoeHub.Web.Data;
using ShoeHub.Web.Services;
using ShoeHub.Web.ViewModels;

namespace ShoeHub.Web.Controllers;

[Authorize]
public class CheckoutController : Controller
{
    private readonly ICartService _cart;
    private readonly IOrderService _orders;
    private readonly ApplicationDbContext _db;

    public CheckoutController(ICartService cart, IOrderService orders, ApplicationDbContext db)
    {
        _cart = cart;
        _orders = orders;
        _db = db;
    }

    private string UserId => User.FindFirstValue(ClaimTypes.NameIdentifier)!;

    [HttpGet]
    public async Task<IActionResult> Index()
    {
        var cart = await _cart.GetCartAsync(UserId);
        if (cart.IsEmpty)
        {
            TempData["Error"] = "Your cart is empty.";
            return RedirectToAction("Index", "Cart");
        }
        if (cart.HasStockIssues)
        {
            TempData["Error"] = "Some items in your cart are no longer available in the requested quantity.";
            return RedirectToAction("Index", "Cart");
        }

        var addresses = await _db.Addresses.AsNoTracking().Where(a => a.UserId == UserId)
            .OrderByDescending(a => a.IsDefault).ThenBy(a => a.Id).ToListAsync();
        if (addresses.Count == 0)
        {
            TempData["Error"] = "Please add a delivery address to continue.";
            return RedirectToAction("AddAddress", "Profile", new { returnUrl = Url.Action("Index", "Checkout") });
        }

        return View(new CheckoutViewModel
        {
            Cart = cart,
            Addresses = addresses,
            SelectedAddressId = addresses.First().Id
        });
    }

    [HttpPost]
    public async Task<IActionResult> Place(int addressId)
    {
        var result = await _orders.PlaceOrderAsync(UserId, addressId);
        if (!result.Succeeded)
        {
            TempData["Error"] = result.Error;
            return RedirectToAction(nameof(Index));
        }
        return RedirectToAction(nameof(Success), new { id = result.Value!.Id });
    }

    [HttpGet]
    public async Task<IActionResult> Success(int id)
    {
        var order = await _db.Orders.AsNoTracking()
            .Include(o => o.Items).Include(o => o.Payment)
            .FirstOrDefaultAsync(o => o.Id == id && o.UserId == UserId);
        return order is null ? NotFound() : View(order);
    }
}
