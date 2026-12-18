namespace ShoeHub.Web.Models;

/// <summary>
/// Payment record for an order. Only Cash on Delivery is supported,
/// so NO card details are ever collected or stored.
/// </summary>
public class Payment
{
    public int Id { get; set; }
    public int OrderId { get; set; }
    public Order? Order { get; set; }
    public PaymentMethod Method { get; set; } = PaymentMethod.CashOnDelivery;
    public PaymentStatus Status { get; set; } = PaymentStatus.Pending;
    public decimal Amount { get; set; }
    public DateTime? PaidAt { get; set; }
}
