using System.Security.Claims;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using ShoeHub.Web.Data;
using ShoeHub.Web.Services;

namespace ShoeHub.Web.Controllers;

/// <summary>Customer order history, details, status tracking and cancellation.</summary>
[Authorize]
public class OrdersController : Controller
{
    private readonly ApplicationDbContext _db;
    private readonly IOrderService _orders;

    public OrdersController(ApplicationDbContext db, IOrderService orders)
    {
        _db = db;
        _orders = orders;
    }

    private string UserId => User.FindFirstValue(ClaimTypes.NameIdentifier)!;

    public async Task<IActionResult> Index()
    {
        var orders = await _db.Orders.AsNoTracking()
            .Where(o => o.UserId == UserId)
            .Include(o => o.Items)
            .Include(o => o.Payment)
            .OrderByDescending(o => o.CreatedAt)
            .ToListAsync();
        return View(orders);
    }

    public async Task<IActionResult> Details(int id)
    {
        // The UserId filter guarantees customers can only open THEIR OWN orders.
        var order = await _db.Orders.AsNoTracking()
            .Include(o => o.Items).ThenInclude(i => i.Product)
            .Include(o => o.Payment)
            .FirstOrDefaultAsync(o => o.Id == id && o.UserId == UserId);
        return order is null ? NotFound() : View(order);
    }

    [HttpPost]
    public async Task<IActionResult> Cancel(int id)
    {
        var result = await _orders.CancelAsync(id, UserId, isAdmin: false);
        TempData[result.Succeeded ? "Success" : "Error"] = result.Succeeded ? "Your order has been cancelled." : result.Error;
        return RedirectToAction(nameof(Details), new { id });
    }
}
