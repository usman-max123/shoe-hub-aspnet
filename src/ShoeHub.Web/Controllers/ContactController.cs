using System.Security.Claims;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using ShoeHub.Web.Data;
using ShoeHub.Web.Models;
using ShoeHub.Web.ViewModels;

namespace ShoeHub.Web.Controllers;

public class ContactController : Controller
{
    private readonly ApplicationDbContext _db;

    public ContactController(ApplicationDbContext db) => _db = db;

    // Anyone can OPEN the contact page. Guests see a "login to send" button instead of the form.
    [HttpGet]
    public IActionResult Index() => View(new ContactViewModel());

    // Sending a message is an action, so login is required here.
    [HttpPost, Authorize]
    public async Task<IActionResult> Index(ContactViewModel model)
    {
        if (!ModelState.IsValid) return View(model);

        _db.ContactMessages.Add(new ContactMessage
        {
            UserId = User.FindFirstValue(ClaimTypes.NameIdentifier)!,
            Subject = model.Subject.Trim(),
            Message = model.Message.Trim()
        });
        await _db.SaveChangesAsync();

        TempData["Success"] = "Thanks! Your message has been sent. We will get back to you soon.";
        return RedirectToAction(nameof(Index));
    }
}
