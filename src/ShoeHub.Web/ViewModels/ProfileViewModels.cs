using System.ComponentModel.DataAnnotations;
using ShoeHub.Web.Models;

namespace ShoeHub.Web.ViewModels;

public class ProfileViewModel
{
    public string Email { get; set; } = string.Empty;
    public DateTime MemberSince { get; set; }
    public CustomerProfile Profile { get; set; } = new();
    public List<Address> Addresses { get; set; } = new();
    public int OrderCount { get; set; }
}

public class EditProfileViewModel
{
    public string Email { get; set; } = string.Empty;

    [Required(ErrorMessage = "Full name is required."), StringLength(100)]
    [Display(Name = "Full name")]
    public string FullName { get; set; } = string.Empty;

    [StringLength(10)]
    public string? Gender { get; set; }

    [DataType(DataType.Date), Display(Name = "Date of birth")]
    public DateTime? DateOfBirth { get; set; }

    [Required(ErrorMessage = "Phone number is required."), Phone(ErrorMessage = "Enter a valid phone number."), StringLength(20)]
    [Display(Name = "Phone number")]
    public string PhoneNumber { get; set; } = string.Empty;

    [Phone(ErrorMessage = "Enter a valid phone number."), StringLength(20)]
    [Display(Name = "Alternate phone")]
    public string? AlternatePhone { get; set; }
}

public class ChangePasswordViewModel
{
    [Required(ErrorMessage = "Enter your current password."), DataType(DataType.Password)]
    [Display(Name = "Current password")]
    public string CurrentPassword { get; set; } = string.Empty;

    [Required(ErrorMessage = "Enter a new password."), DataType(DataType.Password)]
    [StringLength(100, MinimumLength = 8, ErrorMessage = "Password must be at least 8 characters.")]
    [Display(Name = "New password")]
    public string NewPassword { get; set; } = string.Empty;

    [DataType(DataType.Password), Display(Name = "Confirm new password")]
    [Compare(nameof(NewPassword), ErrorMessage = "Passwords do not match.")]
    public string ConfirmPassword { get; set; } = string.Empty;
}

public class AddressViewModel
{
    public int Id { get; set; }

    [Required, StringLength(30)]
    [Display(Name = "Label (Home, Office...)")]
    public string Label { get; set; } = "Home";

    [Required(ErrorMessage = "Recipient name is required."), StringLength(100)]
    [Display(Name = "Recipient name")]
    public string RecipientName { get; set; } = string.Empty;

    [Required(ErrorMessage = "Phone number is required."), Phone(ErrorMessage = "Enter a valid phone number."), StringLength(20)]
    [Display(Name = "Phone number")]
    public string PhoneNumber { get; set; } = string.Empty;

    [Required(ErrorMessage = "Address is required."), StringLength(200)]
    [Display(Name = "Street address")]
    public string Line1 { get; set; } = string.Empty;

    [Required(ErrorMessage = "City is required."), StringLength(80)]
    public string City { get; set; } = string.Empty;

    [Required(ErrorMessage = "Postal code is required."), StringLength(10)]
    [Display(Name = "Postal code")]
    public string PostalCode { get; set; } = string.Empty;

    [Display(Name = "Make this my default address")]
    public bool IsDefault { get; set; }

    public string? ReturnUrl { get; set; }
}
