using System.ComponentModel.DataAnnotations;
using Microsoft.AspNetCore.Http;
using ShoeHub.Web.Models;

namespace ShoeHub.Web.ViewModels;

public class DashboardViewModel
{
    public int TotalCustomers { get; set; }
    public int TotalProducts { get; set; }
    public int TotalOrders { get; set; }
    public decimal TotalSales { get; set; }
    public int PendingOrders { get; set; }
    public List<Order> RecentOrders { get; set; } = new();
    public List<Product> LowStock { get; set; } = new();
}

public class ProductFormViewModel
{
    public int Id { get; set; }

    [Required(ErrorMessage = "Product name is required."), StringLength(150)]
    public string Name { get; set; } = string.Empty;

    [Required(ErrorMessage = "Description is required."), StringLength(2000)]
    public string Description { get; set; } = string.Empty;

    [Range(0.01, 1000000, ErrorMessage = "Price must be greater than zero.")]
    public decimal Price { get; set; }

    [Range(0, 100000, ErrorMessage = "Stock cannot be negative.")]
    [Display(Name = "Stock quantity")]
    public int StockQuantity { get; set; }

    [Display(Name = "Visible in shop")]
    public bool IsAvailable { get; set; } = true;

    [Range(1, int.MaxValue, ErrorMessage = "Please choose a category.")]
    [Display(Name = "Category")]
    public int CategoryId { get; set; }

    [Display(Name = "Product image (JPG, PNG or WEBP, max 2 MB)")]
    public IFormFile? Image { get; set; }

    public string? ExistingImagePath { get; set; }
    public List<Category> Categories { get; set; } = new();
}

public class CategoryFormViewModel
{
    public int Id { get; set; }

    [Required(ErrorMessage = "Category name is required."), StringLength(80)]
    public string Name { get; set; } = string.Empty;

    [StringLength(300)]
    public string? Description { get; set; }
}

public class CustomerRowViewModel
{
    public string Id { get; set; } = string.Empty;
    public string FullName { get; set; } = string.Empty;
    public string Email { get; set; } = string.Empty;
    public string? PhoneNumber { get; set; }
    public DateTime JoinedAt { get; set; }
    public bool IsActive { get; set; }
    public int OrderCount { get; set; }
    public bool IsAdmin { get; set; }
}

public class CustomerDetailsViewModel
{
    public CustomerRowViewModel Customer { get; set; } = new();
    public List<Address> Addresses { get; set; } = new();
    public List<Order> Orders { get; set; } = new();
}

public class SalesByDayRow
{
    public DateTime Day { get; set; }
    public int Orders { get; set; }
    public decimal Revenue { get; set; }
}

public class ProductSalesRow
{
    public string ProductName { get; set; } = string.Empty;
    public int UnitsSold { get; set; }
    public decimal Revenue { get; set; }
}

public class StatusCountRow
{
    public OrderStatus Status { get; set; }
    public int Count { get; set; }
    public decimal Amount { get; set; }
}

public class ReportsViewModel
{
    public DateTime From { get; set; }
    public DateTime To { get; set; }
    public decimal TotalRevenue { get; set; }
    public int TotalOrders { get; set; }
    public decimal AverageOrderValue { get; set; }
    public List<SalesByDayRow> SalesByDay { get; set; } = new();
    public List<ProductSalesRow> ProductSales { get; set; } = new();
    public List<StatusCountRow> StatusReport { get; set; } = new();
}
