using System.Security.Claims;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using ShoeHub.Web.Data;
using ShoeHub.Web.Models;
using ShoeHub.Web.ViewModels;

namespace ShoeHub.Web.Controllers;

[Authorize]
public class ReviewsController : Controller
{
    private readonly ApplicationDbContext _db;

    public ReviewsController(ApplicationDbContext db) => _db = db;

    [HttpPost]
    public async Task<IActionResult> Create(CreateReviewViewModel model)
    {
        var userId = User.FindFirstValue(ClaimTypes.NameIdentifier)!;
        var back = RedirectToAction("Details", "Products", new { id = model.ProductId }, "reviews");

        if (!ModelState.IsValid)
        {
            TempData["Error"] = "Please choose a rating (1-5) and write a short comment.";
            return back;
        }

        // Rule: only customers who received (Delivered) this product can review it.
        var purchased = await _db.OrderItems.AnyAsync(i =>
            i.ProductId == model.ProductId && i.Order!.UserId == userId && i.Order.Status == OrderStatus.Delivered);
        if (!purchased)
        {
            TempData["Error"] = "You can only review products that you have purchased and received.";
            return back;
        }

        if (await _db.Reviews.AnyAsync(r => r.ProductId == model.ProductId && r.UserId == userId))
        {
            TempData["Error"] = "You have already reviewed this product.";
            return back;
        }

        _db.Reviews.Add(new Review
        {
            ProductId = model.ProductId,
            UserId = userId,
            Rating = model.Rating,
            Comment = model.Comment.Trim()
        });
        await _db.SaveChangesAsync();

        TempData["Success"] = "Thank you! Your review has been posted.";
        return back;
    }
}
