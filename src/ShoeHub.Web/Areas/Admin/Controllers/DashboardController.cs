using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using ShoeHub.Web.Constants;
using ShoeHub.Web.Data;
using ShoeHub.Web.Models;
using ShoeHub.Web.ViewModels;

namespace ShoeHub.Web.Areas.Admin.Controllers;

[Area("Admin")]
[Authorize(Roles = AppRoles.Admin)]
public class DashboardController : Controller
{
    private readonly ApplicationDbContext _db;
    private readonly UserManager<ApplicationUser> _users;

    public DashboardController(ApplicationDbContext db, UserManager<ApplicationUser> users)
    {
        _db = db;
        _users = users;
    }

    public async Task<IActionResult> Index()
    {
        var customers = await _users.GetUsersInRoleAsync(AppRoles.Customer);

        var vm = new DashboardViewModel
        {
            TotalCustomers = customers.Count,
            TotalProducts = await _db.Products.CountAsync(),
            TotalOrders = await _db.Orders.CountAsync(),
            // Sales = value of all orders that were not cancelled.
            TotalSales = await _db.Orders.Where(o => o.Status != OrderStatus.Cancelled).SumAsync(o => (decimal?)o.TotalAmount) ?? 0m,
            PendingOrders = await _db.Orders.CountAsync(o => o.Status == OrderStatus.Pending),
            RecentOrders = await _db.Orders.AsNoTracking().Include(o => o.User).ThenInclude(u => u!.Profile)
                .OrderByDescending(o => o.CreatedAt).Take(6).ToListAsync(),
            LowStock = await _db.Products.AsNoTracking().Where(p => p.StockQuantity <= 5)
                .OrderBy(p => p.StockQuantity).Take(6).ToListAsync()
        };
        return View(vm);
    }
}
