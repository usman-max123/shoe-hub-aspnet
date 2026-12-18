using System.ComponentModel.DataAnnotations.Schema;

namespace ShoeHub.Web.Models;

public class Order
{
    public int Id { get; set; }

    /// <summary>Unique, human-friendly number shown to the customer, e.g. SH-20260115-A1B2C3.</summary>
    public string OrderNumber { get; set; } = string.Empty;

    public string UserId { get; set; } = string.Empty;
    public ApplicationUser? User { get; set; }

    public OrderStatus Status { get; set; } = OrderStatus.Pending;

    public decimal SubTotal { get; set; }
    public decimal ShippingFee { get; set; }
    public decimal TotalAmount { get; set; }

    // Address snapshot: copied at checkout so later address edits do not change old orders.
    public string ShippingRecipient { get; set; } = string.Empty;
    public string ShippingPhone { get; set; } = string.Empty;
    public string ShippingAddress { get; set; } = string.Empty;

    public DateTime CreatedAt { get; set; } = DateTime.UtcNow;
    public DateTime? UpdatedAt { get; set; }

    public ICollection<OrderItem> Items { get; set; } = new List<OrderItem>();
    public Payment? Payment { get; set; }

    [NotMapped]
    public bool CanBeCancelledByCustomer => Status is OrderStatus.Pending or OrderStatus.Confirmed;
}

public class OrderItem
{
    public int Id { get; set; }
    public int OrderId { get; set; }
    public Order? Order { get; set; }
    public int ProductId { get; set; }
    public Product? Product { get; set; }

    // Snapshot of name/price at purchase time.
    public string ProductName { get; set; } = string.Empty;
    public decimal UnitPrice { get; set; }
    public int Quantity { get; set; }

    [NotMapped]
    public decimal LineTotal => UnitPrice * Quantity;
}
