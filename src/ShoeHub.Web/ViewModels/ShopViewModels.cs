using System.ComponentModel.DataAnnotations;
using ShoeHub.Web.Models;

namespace ShoeHub.Web.ViewModels;

public class HomeViewModel
{
    public List<Product> NewArrivals { get; set; } = new();
    public List<Category> Categories { get; set; } = new();
    public int ProductCount { get; set; }
}

public class ProductListViewModel
{
    public List<Product> Products { get; set; } = new();
    public List<Category> Categories { get; set; } = new();
    public string? Search { get; set; }
    public int? CategoryId { get; set; }
    public string Sort { get; set; } = "newest";
    public int Page { get; set; } = 1;
    public int TotalPages { get; set; } = 1;
    public int TotalCount { get; set; }
}

public class ProductDetailsViewModel
{
    public Product Product { get; set; } = new();
    public List<Review> Reviews { get; set; } = new();
    public double AverageRating { get; set; }
    public bool CanReview { get; set; }
    public bool AlreadyReviewed { get; set; }
}

public class CreateReviewViewModel
{
    public int ProductId { get; set; }

    [Range(1, 5, ErrorMessage = "Choose a rating from 1 to 5.")]
    public int Rating { get; set; }

    [Required(ErrorMessage = "Please write a short review."), StringLength(1000)]
    public string Comment { get; set; } = string.Empty;
}

public class CartLineViewModel
{
    public int ProductId { get; set; }
    public string Name { get; set; } = string.Empty;
    public string ImageUrl { get; set; } = string.Empty;
    public decimal UnitPrice { get; set; }
    public int Quantity { get; set; }
    public int StockQuantity { get; set; }
    public bool IsAvailable { get; set; }
    public decimal LineTotal => UnitPrice * Quantity;
    public bool HasStockIssue => !IsAvailable || Quantity > StockQuantity;
}

public class CartViewModel
{
    public List<CartLineViewModel> Lines { get; set; } = new();
    public decimal SubTotal { get; set; }
    public decimal ShippingFee { get; set; }
    public decimal Total { get; set; }
    public decimal FreeShippingThreshold { get; set; }
    public bool IsEmpty => Lines.Count == 0;
    public bool HasStockIssues => Lines.Any(l => l.HasStockIssue);
}

public class CheckoutViewModel
{
    public CartViewModel Cart { get; set; } = new();
    public List<Address> Addresses { get; set; } = new();
    public int SelectedAddressId { get; set; }
}

public class ErrorViewModel
{
    public string? RequestId { get; set; }
    public int? StatusCode { get; set; }
    public string Title { get; set; } = "Something went wrong";
    public string Message { get; set; } = "An unexpected error occurred. Please try again.";
}

public class ContactViewModel
{
    [Required(ErrorMessage = "Please enter a subject."), StringLength(100)]
    public string Subject { get; set; } = string.Empty;

    [Required(ErrorMessage = "Please write your message."), StringLength(2000, MinimumLength = 10, ErrorMessage = "Message must be at least 10 characters.")]
    public string Message { get; set; } = string.Empty;
}
