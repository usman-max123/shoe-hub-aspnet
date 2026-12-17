using System.ComponentModel.DataAnnotations;

namespace ShoeHub.Web.Models;

/// <summary>A saved delivery address. A customer can have many.</summary>
public class Address
{
    public int Id { get; set; }

    [Required]
    public string UserId { get; set; } = string.Empty;
    public ApplicationUser? User { get; set; }

    [Required, StringLength(30)]
    public string Label { get; set; } = "Home";

    [Required, StringLength(100)]
    public string RecipientName { get; set; } = string.Empty;

    [Required, Phone, StringLength(20)]
    public string PhoneNumber { get; set; } = string.Empty;

    [Required, StringLength(200)]
    public string Line1 { get; set; } = string.Empty;

    [Required, StringLength(80)]
    public string City { get; set; } = string.Empty;

    [Required, StringLength(10)]
    public string PostalCode { get; set; } = string.Empty;

    public bool IsDefault { get; set; }

    /// <summary>One-line text saved on the order so history never changes when an address is edited.</summary>
    public string ToSingleLine() => $"{Line1}, {City} {PostalCode}";
}
