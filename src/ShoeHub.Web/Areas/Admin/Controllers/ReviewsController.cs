using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using ShoeHub.Web.Constants;
using ShoeHub.Web.Data;

namespace ShoeHub.Web.Areas.Admin.Controllers;

/// <summary>Review moderation: hide or delete inappropriate reviews.</summary>
[Area("Admin")]
[Authorize(Roles = AppRoles.Admin)]
public class ReviewsController : Controller
{
    private readonly ApplicationDbContext _db;

    public ReviewsController(ApplicationDbContext db) => _db = db;

    public async Task<IActionResult> Index() =>
        View(await _db.Reviews.AsNoTracking()
            .Include(r => r.Product)
            .Include(r => r.User).ThenInclude(u => u!.Profile)
            .OrderByDescending(r => r.CreatedAt).ToListAsync());

    [HttpPost]
    public async Task<IActionResult> ToggleHidden(int id)
    {
        var review = await _db.Reviews.FirstOrDefaultAsync(r => r.Id == id);
        if (review is null) return NotFound();

        review.IsHidden = !review.IsHidden;
        await _db.SaveChangesAsync();
        TempData["Success"] = review.IsHidden ? "Review hidden from the shop." : "Review is visible again.";
        return RedirectToAction(nameof(Index));
    }

    [HttpPost]
    public async Task<IActionResult> Delete(int id)
    {
        var review = await _db.Reviews.FirstOrDefaultAsync(r => r.Id == id);
        if (review is null) return NotFound();

        _db.Reviews.Remove(review);
        await _db.SaveChangesAsync();
        TempData["Success"] = "Review deleted.";
        return RedirectToAction(nameof(Index));
    }
}
