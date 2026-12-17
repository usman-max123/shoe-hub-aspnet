using ShoeHub.Web.Models;

namespace ShoeHub.Web.Services;

public interface IOrderService
{
    /// <summary>Validates stock, creates the order + payment, reduces stock and empties the cart.</summary>
    Task<ServiceResult<Order>> PlaceOrderAsync(string userId, int addressId);

    /// <summary>Cancels an order and returns the items to stock.</summary>
    Task<ServiceResult> CancelAsync(int orderId, string? userId, bool isAdmin);

    /// <summary>Admin: move an order to a new status.</summary>
    Task<ServiceResult> UpdateStatusAsync(int orderId, OrderStatus newStatus);
}
