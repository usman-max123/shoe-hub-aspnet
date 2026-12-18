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
public class CustomersController : Controller
{
    private readonly ApplicationDbContext _db;
    private readonly UserManager<ApplicationUser> _users;

    public CustomersController(ApplicationDbContext db, UserManager<ApplicationUser> users)
    {
        _db = db;
        _users = users;
    }

    public async Task<IActionResult> Index(string? q)
    {
        var customerList = await _users.GetUsersInRoleAsync(AppRoles.Customer);
        var ids = customerList.Select(u => u.Id).ToList();

        var profiles = await _db.CustomerProfiles.AsNoTracking().Where(p => ids.Contains(p.UserId)).ToListAsync();
        var orderCounts = await _db.Orders.AsNoTracking().Where(o => ids.Contains(o.UserId))
            .GroupBy(o => o.UserId).Select(g => new { UserId = g.Key, Count = g.Count() }).ToListAsync();

        var rows = customerList.Select(u => new CustomerRowViewModel
        {
            Id = u.Id,
            Email = u.Email ?? string.Empty,
            FullName = profiles.FirstOrDefault(p => p.UserId == u.Id)?.FullName ?? "-",
            PhoneNumber = profiles.FirstOrDefault(p => p.UserId == u.Id)?.PhoneNumber,
            JoinedAt = u.CreatedAt,
            IsActive = u.IsActive,
            OrderCount = orderCounts.FirstOrDefault(c => c.UserId == u.Id)?.Count ?? 0
        });

        if (!string.IsNullOrWhiteSpace(q))
        {
            var term = q.Trim();
            rows = rows.Where(r => r.FullName.Contains(term, StringComparison.OrdinalIgnoreCase)
                                   || r.Email.Contains(term, StringComparison.OrdinalIgnoreCase));
        }

        ViewData["Search"] = q;
        return View(rows.OrderByDescending(r => r.JoinedAt).ToList());
    }

    public async Task<IActionResult> Details(string id)
    {
        var user = await _users.FindByIdAsync(id);
        if (user is null) return NotFound();

        var profile = await _db.CustomerProfiles.AsNoTracking().FirstOrDefaultAsync(p => p.UserId == id);
        var vm = new CustomerDetailsViewModel
        {
            Customer = new CustomerRowViewModel
            {
                Id = user.Id, Email = user.Email ?? string.Empty, FullName = profile?.FullName ?? "-",
                PhoneNumber = profile?.PhoneNumber, JoinedAt = user.CreatedAt, IsActive = user.IsActive,
                IsAdmin = await _users.IsInRoleAsync(user, AppRoles.Admin)
            },
            Addresses = await _db.Addresses.AsNoTracking().Where(a => a.UserId == id).ToListAsync(),
            Orders = await _db.Orders.AsNoTracking().Where(o => o.UserId == id).OrderByDescending(o => o.CreatedAt).ToListAsync()
        };
        vm.Customer.OrderCount = vm.Orders.Count;
        return View(vm);
    }

    [HttpPost]
    public async Task<IActionResult> ToggleActive(string id)
    {
        var user = await _users.FindByIdAsync(id);
        if (user is null) return NotFound();

        if (await _users.IsInRoleAsync(user, AppRoles.Admin))
        {
            TempData["Error"] = "Administrator accounts cannot be deactivated here.";
            return RedirectToAction(nameof(Index));
        }

        user.IsActive = !user.IsActive;
        await _users.UpdateAsync(user);
        TempData["Success"] = $"{user.Email} is now {(user.IsActive ? "active" : "deactivated")}.";
        return RedirectToAction(nameof(Index));
    }
}
