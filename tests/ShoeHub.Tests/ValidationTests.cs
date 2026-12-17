using System.ComponentModel.DataAnnotations;
using ShoeHub.Web.Models;
using ShoeHub.Web.ViewModels;

namespace ShoeHub.Tests;

/// <summary>Server-side validation rules (the same rules the browser enforces with jQuery validation).</summary>
public class ValidationTests
{
    private static List<ValidationResult> Validate(object model)
    {
        var results = new List<ValidationResult>();
        Validator.TryValidateObject(model, new ValidationContext(model), results, validateAllProperties: true);
        return results;
    }

    private static bool HasErrorFor(List<ValidationResult> results, string member) =>
        results.Any(r => r.MemberNames.Contains(member));

    [Theory]
    [InlineData(-10.0)]
    [InlineData(0.0)]
    public void Product_NegativeOrZeroPrice_IsInvalid(double price)
    {
        var product = new Product { Name = "Shoe", Description = "d", Price = (decimal)price, StockQuantity = 1 };
        Assert.True(HasErrorFor(Validate(product), nameof(Product.Price)));
    }

    [Fact]
    public void Product_NegativeStock_IsInvalid()
    {
        var product = new Product { Name = "Shoe", Description = "d", Price = 10m, StockQuantity = -1 };
        Assert.True(HasErrorFor(Validate(product), nameof(Product.StockQuantity)));
    }

    [Fact]
    public void Product_Valid_HasNoErrors()
    {
        var product = new Product { Name = "Shoe", Description = "d", Price = 10m, StockQuantity = 5 };
        Assert.Empty(Validate(product));
    }

    [Theory]
    [InlineData(0)]
    [InlineData(6)]
    public void Review_RatingOutsideOneToFive_IsInvalid(int rating)
    {
        var review = new Review { Rating = rating, Comment = "ok" };
        Assert.True(HasErrorFor(Validate(review), nameof(Review.Rating)));
    }

    [Fact]
    public void Register_EmptyForm_ShowsRequiredErrors()
    {
        var errors = Validate(new RegisterViewModel());
        Assert.True(HasErrorFor(errors, nameof(RegisterViewModel.FullName)));
        Assert.True(HasErrorFor(errors, nameof(RegisterViewModel.Email)));
        Assert.True(HasErrorFor(errors, nameof(RegisterViewModel.Password)));
    }

    [Fact]
    public void Register_InvalidEmail_IsRejected()
    {
        var model = new RegisterViewModel
        {
            FullName = "Ali", Email = "not-an-email", PhoneNumber = "03001234567",
            Password = "Passw0rd!", ConfirmPassword = "Passw0rd!"
        };
        Assert.True(HasErrorFor(Validate(model), nameof(RegisterViewModel.Email)));
    }

    [Fact]
    public void Register_ShortPassword_IsRejected()
    {
        var model = new RegisterViewModel
        {
            FullName = "Ali", Email = "ali@test.com", PhoneNumber = "03001234567",
            Password = "Ab1!", ConfirmPassword = "Ab1!"
        };
        Assert.True(HasErrorFor(Validate(model), nameof(RegisterViewModel.Password)));
    }

    [Fact]
    public void Register_PasswordMismatch_IsRejected()
    {
        var model = new RegisterViewModel
        {
            FullName = "Ali", Email = "ali@test.com", PhoneNumber = "03001234567",
            Password = "Passw0rd!", ConfirmPassword = "Different1!"
        };
        Assert.True(HasErrorFor(Validate(model), nameof(RegisterViewModel.ConfirmPassword)));
    }

    [Fact]
    public void Register_ValidModel_HasNoErrors()
    {
        var model = new RegisterViewModel
        {
            FullName = "Ali Khan", Email = "ali@test.com", PhoneNumber = "03001234567",
            Password = "Passw0rd!", ConfirmPassword = "Passw0rd!"
        };
        Assert.Empty(Validate(model));
    }

    [Fact]
    public void Address_MissingFields_AreRejected()
    {
        var errors = Validate(new AddressViewModel { Label = "Home" });
        Assert.True(HasErrorFor(errors, nameof(AddressViewModel.Line1)));
        Assert.True(HasErrorFor(errors, nameof(AddressViewModel.City)));
        Assert.True(HasErrorFor(errors, nameof(AddressViewModel.PostalCode)));
    }

    [Fact]
    public void ProductForm_NegativePrice_IsRejected()
    {
        var form = new ProductFormViewModel { Name = "x", Description = "d", Price = -1m, StockQuantity = 1, CategoryId = 1 };
        Assert.True(HasErrorFor(Validate(form), nameof(ProductFormViewModel.Price)));
    }
}
