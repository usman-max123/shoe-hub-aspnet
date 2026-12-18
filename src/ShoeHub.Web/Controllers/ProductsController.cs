using System.Security.Claims;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using ShoeHub.Web.Data;
using ShoeHub.Web.Models;
using ShoeHub.Web.ViewModels;

namespace ShoeHub.Web.Controllers;

/// <summary>Public product browsing: list, search, category filter, price sort, details.</summary>
public class ProductsController : Controller
{
    private const int PageSize = 12;
    private readonly ApplicationDbContext _db;

    public ProductsController(ApplicationDbContext db) => _db = db;

    public async Task<IActionResult> Index(string? q, int? categoryId, string? sort, int page = 1)
    {
        var query = _db.Products.AsNoTracking().Include(p => p.Category).Where(p => p.IsAvailable);

        if (!string.IsNullOrWhiteSpace(q))
        {
            var term = q.Trim();
            query = query.Where(p => p.Name.Contains(term));
        }
        if (categoryId.HasValue) query = query.Where(p => p.CategoryId == categoryId.Value);

        sort = sort is "price_asc" or "price_desc" ? sort : "newest";
        query = sort switch
        {
            "price_asc" => query.OrderBy(p => p.Price).ThenBy(p => p.Id),
            "price_desc" => query.OrderByDescending(p => p.Price).ThenBy(p => p.Id),
            _ => query.OrderByDescending(p => p.CreatedAt).ThenByDescending(p => p.Id)
        };

        var total = await query.CountAsync();
        var totalPages = Math.Max(1, (int)Math.Ceiling(total / (double)PageSize));
        page = Math.Clamp(page, 1, totalPages);

        var vm = new ProductListViewModel
        {
            Products = await query.Skip((page - 1) * PageSize).Take(PageSize).ToListAsync(),
            Categories = await _db.Categories.AsNoTracking().OrderBy(c => c.Name).ToListAsync(),
            Search = q,
            CategoryId = categoryId,
            Sort = sort,
            Page = page,
            TotalPages = totalPages,
            TotalCount = total
        };
        return View(vm);
    }

    public async Task<IActionResult> Details(int id)
    {
        var product = await _db.Products.AsNoTracking().Include(p => p.Category)
            .FirstOrDefaultAsync(p => p.Id == id && p.IsAvailable);
        if (product is null) return NotFound();

        var reviews = await _db.Reviews.AsNoTracking()
            .Where(r => r.ProductId == id && !r.IsHidden)
            .Include(r => r.User).ThenInclude(u => u!.Profile)
            .OrderByDescending(r => r.CreatedAt)
            .ToListAsync();

        var vm = new ProductDetailsViewModel
        {
            Product = product,
            Reviews = reviews,
            AverageRating = reviews.Count == 0 ? 0 : reviews.Average(r => r.Rating)
        };

        if (User.Identity?.IsAuthenticated == true)
        {
            var userId = User.FindFirstValue(ClaimTypes.NameIdentifier)!;
            vm.AlreadyReviewed = await _db.Reviews.AnyAsync(r => r.ProductId == id && r.UserId == userId);
            // Only customers who actually received this product may review it.
            vm.CanReview = !vm.AlreadyReviewed && await _db.OrderItems.AnyAsync(i =>
                i.ProductId == id && i.Order!.UserId == userId && i.Order.Status == OrderStatus.Delivered);
        }
        return View(vm);
    }
}
