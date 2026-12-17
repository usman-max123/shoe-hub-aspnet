using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc;
using ShoeHub.Web.Constants;
using ShoeHub.Web.Data;
using ShoeHub.Web.Models;
using ShoeHub.Web.ViewModels;

namespace ShoeHub.Web.Controllers;

public class AccountController : Controller
{
    private readonly UserManager<ApplicationUser> _users;
    private readonly SignInManager<ApplicationUser> _signIn;
    private readonly ApplicationDbContext _db;

    public AccountController(UserManager<ApplicationUser> users, SignInManager<ApplicationUser> signIn, ApplicationDbContext db)
    {
        _users = users;
        _signIn = signIn;
        _db = db;
    }

    // ------------------------------------------------------------ Register
    [HttpGet, AllowAnonymous]
    public IActionResult Register() =>
        User.Identity?.IsAuthenticated == true ? RedirectToAction("Index", "Home") : View();

    [HttpPost, AllowAnonymous]
    public async Task<IActionResult> Register(RegisterViewModel model)
    {
        if (!ModelState.IsValid) return View(model);

        var user = new ApplicationUser { UserName = model.Email.Trim(), Email = model.Email.Trim() };
        var result = await _users.CreateAsync(user, model.Password); // password is hashed by Identity
        if (!result.Succeeded)
        {
            foreach (var error in result.Errors) ModelState.AddModelError(string.Empty, error.Description);
            return View(model);
        }

        await _users.AddToRoleAsync(user, AppRoles.Customer);
        _db.CustomerProfiles.Add(new CustomerProfile
        {
            UserId = user.Id,
            FullName = model.FullName.Trim(),
            PhoneNumber = model.PhoneNumber.Trim()
        });
        await _db.SaveChangesAsync();

        await _signIn.SignInAsync(user, isPersistent: false);
        TempData["Success"] = "Welcome to Shoe Hub! Your account has been created.";
        return RedirectToAction("Index", "Home");
    }

    // ------------------------------------------------------------ Login / Logout
    [HttpGet, AllowAnonymous]
    public IActionResult Login(string? returnUrl = null) =>
        User.Identity?.IsAuthenticated == true
            ? RedirectToAction("Index", "Home")
            : View(new LoginViewModel { ReturnUrl = returnUrl });

    [HttpPost, AllowAnonymous]
    public async Task<IActionResult> Login(LoginViewModel model)
    {
        if (!ModelState.IsValid) return View(model);

        var user = await _users.FindByEmailAsync(model.Email.Trim());
        if (user is null || !user.IsActive)
        {
            // Same message for "no such user" and "inactive": never reveal which accounts exist.
            ModelState.AddModelError(string.Empty, "Invalid email or password.");
            return View(model);
        }

        var result = await _signIn.PasswordSignInAsync(user, model.Password, model.RememberMe, lockoutOnFailure: true);
        if (result.Succeeded)
        {
            if (!string.IsNullOrEmpty(model.ReturnUrl) && Url.IsLocalUrl(model.ReturnUrl))
                return LocalRedirect(model.ReturnUrl);

            if (await _users.IsInRoleAsync(user, AppRoles.Admin))
                return RedirectToAction("Index", "Dashboard", new { area = "Admin" });

            return RedirectToAction("Index", "Home");
        }

        ModelState.AddModelError(string.Empty,
            result.IsLockedOut ? "Too many failed attempts. Your account is locked for 5 minutes." : "Invalid email or password.");
        return View(model);
    }

    [HttpPost, Authorize]
    public async Task<IActionResult> Logout()
    {
        await _signIn.SignOutAsync();
        TempData["Success"] = "You have been logged out.";
        return RedirectToAction("Index", "Home");
    }

    [AllowAnonymous]
    public IActionResult AccessDenied() => View();
}
