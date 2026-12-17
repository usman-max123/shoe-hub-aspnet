using System.Diagnostics;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using ShoeHub.Web.Data;
using ShoeHub.Web.ViewModels;

namespace ShoeHub.Web.Controllers;

public class HomeController : Controller
{
    private readonly ApplicationDbContext _db;

    public HomeController(ApplicationDbContext db) => _db = db;

    public async Task<IActionResult> Index()
    {
        var vm = new HomeViewModel
        {
            NewArrivals = await _db.Products.AsNoTracking()
                .Include(p => p.Category)
                .Where(p => p.IsAvailable)
                .OrderByDescending(p => p.CreatedAt).ThenByDescending(p => p.Id)
                .Take(8).ToListAsync(),
            Categories = await _db.Categories.AsNoTracking().OrderBy(c => c.Name).ToListAsync(),
            ProductCount = await _db.Products.CountAsync(p => p.IsAvailable)
        };
        return View(vm);
    }

    public IActionResult About() => View();

    [ResponseCache(Duration = 0, Location = ResponseCacheLocation.None, NoStore = true)]
    public IActionResult Error() =>
        View("Error", new ErrorViewModel { RequestId = Activity.Current?.Id ?? HttpContext.TraceIdentifier });

    /// <summary>Friendly pages for 403 / 404 etc. (wired up with UseStatusCodePagesWithReExecute).</summary>
    public IActionResult HttpStatus(int code)
    {
        var vm = code switch
        {
            404 => new ErrorViewModel { StatusCode = 404, Title = "Page not found", Message = "The page you are looking for does not exist or has moved." },
            403 => new ErrorViewModel { StatusCode = 403, Title = "Access denied", Message = "You do not have permission to view this page." },
            _ => new ErrorViewModel { StatusCode = code, Title = "Something went wrong", Message = "Please try again later." }
        };
        Response.StatusCode = code;
        return View("Error", vm);
    }
}
