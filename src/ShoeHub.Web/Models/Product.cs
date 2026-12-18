using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;

namespace ShoeHub.Web.Models;

public class Product
{
    public int Id { get; set; }

    [Required, StringLength(150)]
    public string Name { get; set; } = string.Empty;

    [Required, StringLength(2000)]
    public string Description { get; set; } = string.Empty;

    [Range(0.01, 1000000, ErrorMessage = "Price must be greater than zero.")]
    public decimal Price { get; set; }

    /// <summary>
    /// Marked as a concurrency token: if two customers buy the last pair at the same moment,
    /// the second SaveChanges fails instead of overselling.
    /// </summary>
    [Range(0, 100000, ErrorMessage = "Stock cannot be negative.")]
    [ConcurrencyCheck]
    public int StockQuantity { get; set; }

    [StringLength(300)]
    public string? ImagePath { get; set; }

    /// <summary>Admin switch to hide a product from the shop without deleting it.</summary>
    public bool IsAvailable { get; set; } = true;

    public DateTime CreatedAt { get; set; } = DateTime.UtcNow;

    public int CategoryId { get; set; }
    public Category? Category { get; set; }

    public ICollection<Review> Reviews { get; set; } = new List<Review>();

    [NotMapped]
    public bool InStock => IsAvailable && StockQuantity > 0;

    [NotMapped]
    public string ImageUrl => string.IsNullOrWhiteSpace(ImagePath) ? "/images/logo.png" : ImagePath;
}
