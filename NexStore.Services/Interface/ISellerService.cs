using NexStore.Entities.Models;

namespace NexStore.Services.Interfaces
{
    public interface ISellerService
    {
        Task<SellerProfile?> GetByUserIdAsync(string userId);
        Task<SellerProfile> ApplyAsync(string userId, string businessName, string? description);
        Task<IReadOnlyList<SellerProfile>> GetApplicationsAsync(string? status);
        Task<bool> ReviewAsync(int sellerProfileId, bool approve, string reviewerUserId);
    }
}
