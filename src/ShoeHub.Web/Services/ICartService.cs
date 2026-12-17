using ShoeHub.Web.ViewModels;

namespace ShoeHub.Web.Services;

public interface ICartService
{
    Task<CartViewModel> GetCartAsync(string userId);
    Task<int> CountAsync(string userId);
    Task<ServiceResult> AddAsync(string userId, int productId, int quantity);
    Task<ServiceResult> UpdateQuantityAsync(string userId, int productId, int quantity);
    Task<ServiceResult> RemoveAsync(string userId, int productId);
}
