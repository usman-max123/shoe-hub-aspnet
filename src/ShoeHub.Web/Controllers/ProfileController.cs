using System.Security.Claims;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using ShoeHub.Web.Data;
using ShoeHub.Web.Models;
using ShoeHub.Web.ViewModels;

namespace ShoeHub.Web.Controllers;

[Authorize]
public class ProfileController : Controller
{
    private readonly ApplicationDbContext _db;
    private readonly UserManager<ApplicationUser> _users;
    private readonly SignInManager<ApplicationUser> _signIn;

    public ProfileController(ApplicationDbContext db, UserManager<ApplicationUser> users, SignInManager<ApplicationUser> signIn)
    {
        _db = db;
        _users = users;
        _signIn = signIn;
    }

    private string UserId => User.FindFirstValue(ClaimTypes.NameIdentifier)!;

    // ------------------------------------------------------------ View profile
    public async Task<IActionResult> Index()
    {
        var user = await _users.GetUserAsync(User);
        if (user is null) return Challenge();

        var vm = new ProfileViewModel
        {
            Email = user.Email ?? string.Empty,
            MemberSince = user.CreatedAt,
            Profile = await GetOrCreateProfileAsync(user),
            Addresses = await _db.Addresses.AsNoTracking().Where(a => a.UserId == user.Id)
                .OrderByDescending(a => a.IsDefault).ThenBy(a => a.Id).ToListAsync(),
            OrderCount = await _db.Orders.CountAsync(o => o.UserId == user.Id)
        };
        return View(vm);
    }

    // ------------------------------------------------------------ Update personal info + contact details
    [HttpGet]
    public async Task<IActionResult> Edit()
    {
        var user = await _users.GetUserAsync(User);
        if (user is null) return Challenge();
        var profile = await GetOrCreateProfileAsync(user);

        return View(new EditProfileViewModel
        {
            Email = user.Email ?? string.Empty,
            FullName = profile.FullName,
            Gender = profile.Gender,
            DateOfBirth = profile.DateOfBirth,
            PhoneNumber = profile.PhoneNumber ?? string.Empty,
            AlternatePhone = profile.AlternatePhone
        });
    }

    [HttpPost]
    public async Task<IActionResult> Edit(EditProfileViewModel model)
    {
        var user = await _users.GetUserAsync(User);
        if (user is null) return Challenge();
        model.Email = user.Email ?? string.Empty;

        if (model.DateOfBirth.HasValue && model.DateOfBirth.Value.Date > DateTime.UtcNow.Date)
            ModelState.AddModelError(nameof(model.DateOfBirth), "Date of birth cannot be in the future.");
        if (!ModelState.IsValid) return View(model);

        var profile = await GetOrCreateProfileAsync(user);
        profile.FullName = model.FullName.Trim();
        profile.Gender = string.IsNullOrWhiteSpace(model.Gender) ? null : model.Gender;
        profile.DateOfBirth = model.DateOfBirth;
        profile.PhoneNumber = model.PhoneNumber.Trim();
        profile.AlternatePhone = string.IsNullOrWhiteSpace(model.AlternatePhone) ? null : model.AlternatePhone.Trim();
        await _db.SaveChangesAsync();

        TempData["Success"] = "Your profile has been updated.";
        return RedirectToAction(nameof(Index));
    }

    // ------------------------------------------------------------ Change password
    [HttpGet]
    public IActionResult ChangePassword() => View(new ChangePasswordViewModel());

    [HttpPost]
    public async Task<IActionResult> ChangePassword(ChangePasswordViewModel model)
    {
        if (!ModelState.IsValid) return View(model);

        var user = await _users.GetUserAsync(User);
        if (user is null) return Challenge();

        var result = await _users.ChangePasswordAsync(user, model.CurrentPassword, model.NewPassword);
        if (!result.Succeeded)
        {
            foreach (var error in result.Errors) ModelState.AddModelError(string.Empty, error.Description);
            return View(model);
        }

        await _signIn.RefreshSignInAsync(user); // keep the user logged in with the new security stamp
        TempData["Success"] = "Your password has been changed.";
        return RedirectToAction(nameof(Index));
    }

    // ------------------------------------------------------------ Delivery addresses
    [HttpGet]
    public IActionResult AddAddress(string? returnUrl = null)
    {
        return View("AddressForm", new AddressViewModel { ReturnUrl = returnUrl });
    }

    [HttpPost]
    public async Task<IActionResult> AddAddress(AddressViewModel model)
    {
        if (!ModelState.IsValid) return View("AddressForm", model);

        var hasAddresses = await _db.Addresses.AnyAsync(a => a.UserId == UserId);
        var address = new Address { UserId = UserId };
        Apply(model, address);
        address.IsDefault = model.IsDefault || !hasAddresses; // first address is always the default

        if (address.IsDefault) await ClearDefaultAsync();
        _db.Addresses.Add(address);
        await _db.SaveChangesAsync();

        TempData["Success"] = "Address added.";
        if (!string.IsNullOrEmpty(model.ReturnUrl) && Url.IsLocalUrl(model.ReturnUrl)) return LocalRedirect(model.ReturnUrl);
        return RedirectToAction(nameof(Index));
    }

    [HttpGet]
    public async Task<IActionResult> EditAddress(int id)
    {
        var a = await _db.Addresses.AsNoTracking().FirstOrDefaultAsync(x => x.Id == id && x.UserId == UserId);
        if (a is null) return NotFound();

        return View("AddressForm", new AddressViewModel
        {
            Id = a.Id, Label = a.Label, RecipientName = a.RecipientName, PhoneNumber = a.PhoneNumber,
            Line1 = a.Line1, City = a.City, PostalCode = a.PostalCode, IsDefault = a.IsDefault
        });
    }

    [HttpPost]
    public async Task<IActionResult> EditAddress(AddressViewModel model)
    {
        if (!ModelState.IsValid) return View("AddressForm", model);

        var address = await _db.Addresses.FirstOrDefaultAsync(x => x.Id == model.Id && x.UserId == UserId);
        if (address is null) return NotFound();

        Apply(model, address);
        if (model.IsDefault)
        {
            await ClearDefaultAsync(exceptId: address.Id);
            address.IsDefault = true;
        }
        await _db.SaveChangesAsync();

        TempData["Success"] = "Address updated.";
        return RedirectToAction(nameof(Index));
    }

    [HttpPost]
    public async Task<IActionResult> DeleteAddress(int id)
    {
        var address = await _db.Addresses.FirstOrDefaultAsync(x => x.Id == id && x.UserId == UserId);
        if (address is null) return NotFound();

        var wasDefault = address.IsDefault;
        _db.Addresses.Remove(address);
        await _db.SaveChangesAsync();

        if (wasDefault)
        {
            var next = await _db.Addresses.Where(a => a.UserId == UserId).OrderBy(a => a.Id).FirstOrDefaultAsync();
            if (next is not null) { next.IsDefault = true; await _db.SaveChangesAsync(); }
        }

        TempData["Success"] = "Address removed.";
        return RedirectToAction(nameof(Index));
    }

    [HttpPost]
    public async Task<IActionResult> SetDefaultAddress(int id)
    {
        var address = await _db.Addresses.FirstOrDefaultAsync(x => x.Id == id && x.UserId == UserId);
        if (address is null) return NotFound();

        await ClearDefaultAsync(exceptId: id);
        address.IsDefault = true;
        await _db.SaveChangesAsync();

        TempData["Success"] = "Default address changed.";
        return RedirectToAction(nameof(Index));
    }

    // ------------------------------------------------------------ helpers
    private async Task<CustomerProfile> GetOrCreateProfileAsync(ApplicationUser user)
    {
        var profile = await _db.CustomerProfiles.FirstOrDefaultAsync(p => p.UserId == user.Id);
        if (profile is not null) return profile;

        profile = new CustomerProfile { UserId = user.Id, FullName = user.Email ?? "Customer" };
        _db.CustomerProfiles.Add(profile);
        await _db.SaveChangesAsync();
        return profile;
    }

    private async Task ClearDefaultAsync(int? exceptId = null)
    {
        var defaults = await _db.Addresses.Where(a => a.UserId == UserId && a.IsDefault && a.Id != exceptId).ToListAsync();
        foreach (var d in defaults) d.IsDefault = false;
    }

    private static void Apply(AddressViewModel model, Address address)
    {
        address.Label = model.Label.Trim();
        address.RecipientName = model.RecipientName.Trim();
        address.PhoneNumber = model.PhoneNumber.Trim();
        address.Line1 = model.Line1.Trim();
        address.City = model.City.Trim();
        address.PostalCode = model.PostalCode.Trim();
    }
}
