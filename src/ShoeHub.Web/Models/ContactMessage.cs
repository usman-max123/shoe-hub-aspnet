using System.ComponentModel.DataAnnotations;

namespace ShoeHub.Web.Models;

/// <summary>
/// A message sent from the Contact page. Only logged-in customers can send one,
/// so name and email are taken from their account (nothing is stored twice).
/// </summary>
public class ContactMessage
{
    public int Id { get; set; }

    public string UserId { get; set; } = string.Empty;
    public ApplicationUser? User { get; set; }

    [Required, StringLength(100)]
    public string Subject { get; set; } = string.Empty;

    [Required, StringLength(2000)]
    public string Message { get; set; } = string.Empty;

    public DateTime CreatedAt { get; set; } = DateTime.UtcNow;
    public bool IsRead { get; set; }
}
