using System.ComponentModel.DataAnnotations;

namespace ShoeHub.Web.Models;

/// <summary>Personal and contact information (1-to-1 with ApplicationUser).</summary>
public class CustomerProfile
{
    public int Id { get; set; }

    [Required]
    public string UserId { get; set; } = string.Empty;
    public ApplicationUser? User { get; set; }

    [Required, StringLength(100)]
    public string FullName { get; set; } = string.Empty;

    [Phone, StringLength(20)]
    public string? PhoneNumber { get; set; }

    [Phone, StringLength(20)]
    public string? AlternatePhone { get; set; }

    [StringLength(10)]
    public string? Gender { get; set; }

    public DateTime? DateOfBirth { get; set; }
}
