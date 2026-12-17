using System.Security.Claims;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using ShoeHub.Web.Services;

namespace ShoeHub.Web.Controllers;

[Authorize]
public class CartController : Controller
{
    private readonly ICartService _cart;

    public CartController(ICartService cart) => _cart = cart;

    private string UserId => User.FindFirstValue(ClaimTypes.NameIdentifier)!;

    public async Task<IActionResult> Index() => View(await _cart.GetCartAsync(UserId));

    [HttpPost]
    public async Task<IActionResult> Add(int productId, int quantity = 1, string? returnUrl = null)
    {
        var result = await _cart.AddAsync(UserId, productId, quantity);
        if (result.Succeeded) TempData["Success"] = "Added to your cart.";
        else TempData["Error"] = result.Error;

        if (!string.IsNullOrEmpty(returnUrl) && Url.IsLocalUrl(returnUrl)) return LocalRedirect(returnUrl);
        return RedirectToAction(nameof(Index));
    }

    [HttpPost]
    public async Task<IActionResult> Update(int productId, int quantity)
    {
        var result = await _cart.UpdateQuantityAsync(UserId, productId, quantity);
        if (!result.Succeeded) TempData["Error"] = result.Error;
        return RedirectToAction(nameof(Index));
    }

    [HttpPost]
    public async Task<IActionResult> Remove(int productId)
    {
        var result = await _cart.RemoveAsync(UserId, productId);
        TempData[result.Succeeded ? "Success" : "Error"] = result.Succeeded ? "Item removed." : result.Error;
        return RedirectToAction(nameof(Index));
    }
}
