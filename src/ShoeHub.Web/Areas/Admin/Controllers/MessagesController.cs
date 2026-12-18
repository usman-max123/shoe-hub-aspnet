using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using ShoeHub.Web.Constants;
using ShoeHub.Web.Data;

namespace ShoeHub.Web.Areas.Admin.Controllers;

/// <summary>Inbox for messages sent from the Contact page.</summary>
[Area("Admin")]
[Authorize(Roles = AppRoles.Admin)]
public class MessagesController : Controller
{
    private readonly ApplicationDbContext _db;

    public MessagesController(ApplicationDbContext db) => _db = db;

    public async Task<IActionResult> Index() =>
        View(await _db.ContactMessages.AsNoTracking()
            .Include(m => m.User).ThenInclude(u => u!.Profile)
            .OrderBy(m => m.IsRead).ThenByDescending(m => m.CreatedAt).ToListAsync());

    [HttpPost]
    public async Task<IActionResult> ToggleRead(int id)
    {
        var m = await _db.ContactMessages.FirstOrDefaultAsync(x => x.Id == id);
        if (m is null) return NotFound();
        m.IsRead = !m.IsRead;
        await _db.SaveChangesAsync();
        return RedirectToAction(nameof(Index));
    }

    [HttpPost]
    public async Task<IActionResult> Delete(int id)
    {
        var m = await _db.ContactMessages.FirstOrDefaultAsync(x => x.Id == id);
        if (m is null) return NotFound();
        _db.ContactMessages.Remove(m);
        await _db.SaveChangesAsync();
        TempData["Success"] = "Message deleted.";
        return RedirectToAction(nameof(Index));
    }
}
