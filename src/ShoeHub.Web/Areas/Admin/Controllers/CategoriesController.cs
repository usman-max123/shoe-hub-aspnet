using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using ShoeHub.Web.Constants;
using ShoeHub.Web.Data;
using ShoeHub.Web.Models;
using ShoeHub.Web.ViewModels;

namespace ShoeHub.Web.Areas.Admin.Controllers;

[Area("Admin")]
[Authorize(Roles = AppRoles.Admin)]
public class CategoriesController : Controller
{
    private readonly ApplicationDbContext _db;

    public CategoriesController(ApplicationDbContext db) => _db = db;

    public async Task<IActionResult> Index() =>
        View(await _db.Categories.AsNoTracking().Include(c => c.Products).OrderBy(c => c.Name).ToListAsync());

    [HttpGet]
    public IActionResult Create() => View("Form", new CategoryFormViewModel());

    [HttpPost]
    public async Task<IActionResult> Create(CategoryFormViewModel model)
    {
        if (!ModelState.IsValid) return View("Form", model);
        if (await NameExistsAsync(model.Name, null))
        {
            ModelState.AddModelError(nameof(model.Name), "A category with this name already exists.");
            return View("Form", model);
        }

        _db.Categories.Add(new Category { Name = model.Name.Trim(), Description = model.Description?.Trim() });
        await _db.SaveChangesAsync();
        TempData["Success"] = "Category created.";
        return RedirectToAction(nameof(Index));
    }

    [HttpGet]
    public async Task<IActionResult> Edit(int id)
    {
        var c = await _db.Categories.AsNoTracking().FirstOrDefaultAsync(x => x.Id == id);
        if (c is null) return NotFound();
        return View("Form", new CategoryFormViewModel { Id = c.Id, Name = c.Name, Description = c.Description });
    }

    [HttpPost]
    public async Task<IActionResult> Edit(CategoryFormViewModel model)
    {
        if (!ModelState.IsValid) return View("Form", model);

        var category = await _db.Categories.FirstOrDefaultAsync(x => x.Id == model.Id);
        if (category is null) return NotFound();

        if (await NameExistsAsync(model.Name, model.Id))
        {
            ModelState.AddModelError(nameof(model.Name), "A category with this name already exists.");
            return View("Form", model);
        }

        category.Name = model.Name.Trim();
        category.Description = model.Description?.Trim();
        await _db.SaveChangesAsync();
        TempData["Success"] = "Category updated.";
        return RedirectToAction(nameof(Index));
    }

    [HttpPost]
    public async Task<IActionResult> Delete(int id)
    {
        var category = await _db.Categories.Include(c => c.Products).FirstOrDefaultAsync(x => x.Id == id);
        if (category is null) return NotFound();

        if (category.Products.Count > 0)
        {
            TempData["Error"] = $"'{category.Name}' still has {category.Products.Count} product(s). Move or delete them first.";
            return RedirectToAction(nameof(Index));
        }

        _db.Categories.Remove(category);
        await _db.SaveChangesAsync();
        TempData["Success"] = "Category deleted.";
        return RedirectToAction(nameof(Index));
    }

    private Task<bool> NameExistsAsync(string name, int? exceptId)
    {
        var n = name.Trim();
        return _db.Categories.AnyAsync(c => c.Name == n && c.Id != exceptId);
    }
}
