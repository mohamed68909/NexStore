using NexStore.Entities.Models;

namespace NexStore.Services.Interfaces
{
    public interface IProductReviewService
    {
        Task<(IReadOnlyList<ProductReview> Reviews, int TotalCount, double AverageRating)> GetApprovedAsync(int productId, int page, int pageSize);
        Task<(bool HasPurchased, string? MyReviewStatus)> GetEligibilityAsync(int productId, string userId);
        Task<ProductReview> SubmitAsync(int productId, string userId, int rating, string title, string comment);
        Task<IReadOnlyList<ProductReview>> GetPendingAsync();
        Task<bool> ModerateAsync(int reviewId, bool approve, string reviewerId);
    }
}
