using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using ShoeHub.Web.Constants;
using ShoeHub.Web.Data;
using ShoeHub.Web.Models;
using ShoeHub.Web.ViewModels;

namespace ShoeHub.Web.Areas.Admin.Controllers;

/// <summary>Sales report, product-wise sales and order-status report for a date range.</summary>
[Area("Admin")]
[Authorize(Roles = AppRoles.Admin)]
public class ReportsController : Controller
{
    private readonly ApplicationDbContext _db;

    public ReportsController(ApplicationDbContext db) => _db = db;

    public async Task<IActionResult> Index(DateTime? from, DateTime? to)
    {
        var end = (to ?? DateTime.UtcNow).Date;
        var start = (from ?? end.AddDays(-29)).Date;
        if (start > end) (start, end) = (end, start);
        var endExclusive = end.AddDays(1);

        // Load only the columns we need, then group in memory (small data, simple and provider-independent).
        var orders = await _db.Orders.AsNoTracking()
            .Where(o => o.CreatedAt >= start && o.CreatedAt < endExclusive)
            .Select(o => new { o.CreatedAt, o.Status, o.TotalAmount })
            .ToListAsync();

        var sold = orders.Where(o => o.Status != OrderStatus.Cancelled).ToList();

        var items = await _db.OrderItems.AsNoTracking()
            .Where(i => i.Order!.CreatedAt >= start && i.Order.CreatedAt < endExclusive && i.Order.Status != OrderStatus.Cancelled)
            .Select(i => new { i.ProductName, i.UnitPrice, i.Quantity })
            .ToListAsync();

        var vm = new ReportsViewModel
        {
            From = start,
            To = end,
            TotalOrders = sold.Count,
            TotalRevenue = sold.Sum(o => o.TotalAmount),
            AverageOrderValue = sold.Count == 0 ? 0 : sold.Sum(o => o.TotalAmount) / sold.Count,
            SalesByDay = sold.GroupBy(o => o.CreatedAt.Date)
                .Select(g => new SalesByDayRow { Day = g.Key, Orders = g.Count(), Revenue = g.Sum(x => x.TotalAmount) })
                .OrderByDescending(r => r.Day).ToList(),
            ProductSales = items.GroupBy(i => i.ProductName)
                .Select(g => new ProductSalesRow
                {
                    ProductName = g.Key,
                    UnitsSold = g.Sum(x => x.Quantity),
                    Revenue = g.Sum(x => x.UnitPrice * x.Quantity)
                })
                .OrderByDescending(r => r.Revenue).ToList(),
            StatusReport = Enum.GetValues<OrderStatus>()
                .Select(s => new StatusCountRow
                {
                    Status = s,
                    Count = orders.Count(o => o.Status == s),
                    Amount = orders.Where(o => o.Status == s).Sum(o => o.TotalAmount)
                }).ToList()
        };
        return View(vm);
    }
}
