using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using ShoeHub.Web.Constants;
using ShoeHub.Web.Data;
using ShoeHub.Web.Models;
using ShoeHub.Web.Services;
using ShoeHub.Web.ViewModels;

namespace ShoeHub.Web.Areas.Admin.Controllers;

[Area("Admin")]
[Authorize(Roles = AppRoles.Admin)]
public class ProductsController : Controller
{
    private readonly ApplicationDbContext _db;
    private readonly IImageService _images;

    public ProductsController(ApplicationDbContext db, IImageService images)
    {
        _db = db;
        _images = images;
    }

    public async Task<IActionResult> Index(string? q)
    {
        var query = _db.Products.AsNoTracking().Include(p => p.Category).AsQueryable();
        if (!string.IsNullOrWhiteSpace(q)) query = query.Where(p => p.Name.Contains(q.Trim()));
        ViewData["Search"] = q;
        return View(await query.OrderBy(p => p.Id).ToListAsync());
    }

    [HttpGet]
    public async Task<IActionResult> Create() =>
        View("Form", new ProductFormViewModel { Categories = await LoadCategoriesAsync() });

    [HttpPost]
    public async Task<IActionResult> Create(ProductFormViewModel model)
    {
        model.Categories = await LoadCategoriesAsync();
        if (!ModelState.IsValid) return View("Form", model);

        var product = new Product();
        if (!await ApplyAsync(model, product)) return View("Form", model);

        _db.Products.Add(product);
        await _db.SaveChangesAsync();
        TempData["Success"] = $"Product '{product.Name}' created.";
        return RedirectToAction(nameof(Index));
    }

    [HttpGet]
    public async Task<IActionResult> Edit(int id)
    {
        var p = await _db.Products.AsNoTracking().FirstOrDefaultAsync(x => x.Id == id);
        if (p is null) return NotFound();

        return View("Form", new ProductFormViewModel
        {
            Id = p.Id, Name = p.Name, Description = p.Description, Price = p.Price,
            StockQuantity = p.StockQuantity, IsAvailable = p.IsAvailable, CategoryId = p.CategoryId,
            ExistingImagePath = p.ImagePath, Categories = await LoadCategoriesAsync()
        });
    }

    [HttpPost]
    public async Task<IActionResult> Edit(ProductFormViewModel model)
    {
        model.Categories = await LoadCategoriesAsync();
        var product = await _db.Products.FirstOrDefaultAsync(x => x.Id == model.Id);
        if (product is null) return NotFound();

        model.ExistingImagePath = product.ImagePath;
        if (!ModelState.IsValid) return View("Form", model);

        var oldImage = product.ImagePath;
        if (!await ApplyAsync(model, product)) return View("Form", model);

        try
        {
            await _db.SaveChangesAsync();
        }
        catch (DbUpdateConcurrencyException)
        {
            ModelState.AddModelError(string.Empty, "The stock was changed by a customer order while you were editing. Reload the page and try again.");
            return View("Form", model);
        }

        if (oldImage != product.ImagePath) _images.DeleteIfUploaded(oldImage);
        TempData["Success"] = $"Product '{product.Name}' updated.";
        return RedirectToAction(nameof(Index));
    }

    [HttpPost]
    public async Task<IActionResult> Delete(int id)
    {
        var product = await _db.Products.FirstOrDefaultAsync(x => x.Id == id);
        if (product is null) return NotFound();

        if (await _db.OrderItems.AnyAsync(i => i.ProductId == id))
        {
            // Foreign key (Restrict) would block the delete anyway; explain and offer the safe alternative.
            TempData["Error"] = $"'{product.Name}' has order history and cannot be deleted. Hide it from the shop instead.";
            return RedirectToAction(nameof(Index));
        }

        _db.Products.Remove(product);
        await _db.SaveChangesAsync();
        _images.DeleteIfUploaded(product.ImagePath);
        TempData["Success"] = $"Product '{product.Name}' deleted.";
        return RedirectToAction(nameof(Index));
    }

    [HttpPost]
    public async Task<IActionResult> ToggleAvailability(int id)
    {
        var product = await _db.Products.FirstOrDefaultAsync(x => x.Id == id);
        if (product is null) return NotFound();

        product.IsAvailable = !product.IsAvailable;
        await _db.SaveChangesAsync();
        TempData["Success"] = $"'{product.Name}' is now {(product.IsAvailable ? "visible" : "hidden")}.";
        return RedirectToAction(nameof(Index));
    }

    // ---------------- helpers ----------------
    private Task<List<Category>> LoadCategoriesAsync() =>
        _db.Categories.AsNoTracking().OrderBy(c => c.Name).ToListAsync();

    /// <summary>Copies form values to the entity and saves the uploaded image. Returns false if the image is invalid.</summary>
    private async Task<bool> ApplyAsync(ProductFormViewModel model, Product product)
    {
        if (model.Image is { Length: > 0 })
        {
            var saved = await _images.SaveProductImageAsync(model.Image);
            if (!saved.Succeeded)
            {
                ModelState.AddModelError(nameof(model.Image), saved.Error!);
                return false;
            }
            product.ImagePath = saved.Value;
        }
        else if (product.Id == 0)
        {
            ModelState.AddModelError(nameof(model.Image), "Please upload a product image.");
            return false;
        }

        product.Name = model.Name.Trim();
        product.Description = model.Description.Trim();
        product.Price = model.Price;
        product.StockQuantity = model.StockQuantity;
        product.IsAvailable = model.IsAvailable;
        product.CategoryId = model.CategoryId;
        return true;
    }
}
