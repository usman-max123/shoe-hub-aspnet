using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using ShoeHub.Web.Constants;
using ShoeHub.Web.Data;
using ShoeHub.Web.Models;
using ShoeHub.Web.Services;

namespace ShoeHub.Web.Areas.Admin.Controllers;

[Area("Admin")]
[Authorize(Roles = AppRoles.Admin)]
public class OrdersController : Controller
{
    private readonly ApplicationDbContext _db;
    private readonly IOrderService _orders;

    public OrdersController(ApplicationDbContext db, IOrderService orders)
    {
        _db = db;
        _orders = orders;
    }

    public async Task<IActionResult> Index(OrderStatus? status)
    {
        var query = _db.Orders.AsNoTracking()
            .Include(o => o.User).ThenInclude(u => u!.Profile)
            .Include(o => o.Payment)
            .AsQueryable();
        if (status.HasValue) query = query.Where(o => o.Status == status.Value);

        ViewData["Status"] = status;
        return View(await query.OrderByDescending(o => o.CreatedAt).ToListAsync());
    }

    public async Task<IActionResult> Details(int id)
    {
        var order = await _db.Orders.AsNoTracking()
            .Include(o => o.User).ThenInclude(u => u!.Profile)
            .Include(o => o.Items)
            .Include(o => o.Payment)
            .FirstOrDefaultAsync(o => o.Id == id);
        return order is null ? NotFound() : View(order);
    }

    [HttpPost]
    public async Task<IActionResult> UpdateStatus(int id, OrderStatus status)
    {
        var result = await _orders.UpdateStatusAsync(id, status);
        TempData[result.Succeeded ? "Success" : "Error"] = result.Succeeded ? $"Order status changed to {status}." : result.Error;
        return RedirectToAction(nameof(Details), new { id });
    }
}
