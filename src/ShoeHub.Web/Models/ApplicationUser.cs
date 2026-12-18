using Microsoft.AspNetCore.Identity;

namespace ShoeHub.Web.Models;

/// <summary>
/// Login account (extends ASP.NET Core Identity). Passwords are hashed by Identity (PBKDF2), never stored as text.
/// Roles ("Admin", "Customer") live in the Identity Role table.
/// </summary>
public class ApplicationUser : IdentityUser
{
    public DateTime CreatedAt { get; set; } = DateTime.UtcNow;

    /// <summary>Admin can deactivate a customer; inactive users cannot log in.</summary>
    public bool IsActive { get; set; } = true;

    public CustomerProfile? Profile { get; set; }
    public Cart? Cart { get; set; }
    public ICollection<Address> Addresses { get; set; } = new List<Address>();
    public ICollection<Order> Orders { get; set; } = new List<Order>();
    public ICollection<Review> Reviews { get; set; } = new List<Review>();
}
