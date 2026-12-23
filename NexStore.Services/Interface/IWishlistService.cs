using NexStore.Entities.Models;

namespace NexStore.Services.Interfaces
{
    public interface IWishlistService
    {
        Task<IReadOnlyList<Product>> GetProductsAsync(string userId);
        Task<bool> AddAsync(string userId, int productId);
        Task<bool> RemoveAsync(string userId, int productId);
    }
}
