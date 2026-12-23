using Microsoft.EntityFrameworkCore;
using NexStore.DataAccess.Data;
using NexStore.Entities.Models;
using NexStore.Services.Interfaces;
using NexStore.Utilities;

namespace NexStore.Services.Implementation
{
    public class ProductReviewService : IProductReviewService
    {
        private readonly ApplicationDbContext _context;

        public ProductReviewService(ApplicationDbContext context) => _context = context;

        public async Task<(IReadOnlyList<ProductReview> Reviews, int TotalCount, double AverageRating)> GetApprovedAsync(
            int productId, int page, int pageSize)
        {
            var query = _context.ProductReviews.AsNoTracking()
                .Where(review => review.ProductId == productId && review.Status == SD.ReviewApproved);
            var total = await query.CountAsync();
            var average = total == 0 ? 0 : await query.AverageAsync(review => (double)review.Rating);
            var reviews = await query
                .Include(review => review.ApplicationUser)
                .OrderByDescending(review => review.CreatedAt)
                .Skip((page - 1) * pageSize)
                .Take(pageSize)
                .ToListAsync();
            return (reviews, total, average);
        }

        public async Task<(bool HasPurchased, string? MyReviewStatus)> GetEligibilityAsync(int productId, string userId)
        {
            var hasPurchased = await GetVerifiedOrderIdAsync(productId, userId) != null;
            var myReviewStatus = await _context.ProductReviews.AsNoTracking()
                .Where(review => review.ProductId == productId && review.ApplicationUserId == userId)
                .Select(review => review.Status)
                .FirstOrDefaultAsync();
            return (hasPurchased, myReviewStatus);
        }

        public async Task<ProductReview> SubmitAsync(int productId, string userId, int rating, string title, string comment)
        {
            var verifiedOrderId = await GetVerifiedOrderIdAsync(productId, userId);
            if (verifiedOrderId == null)
                throw new InvalidOperationException("Only customers who completed a purchase can review this product.");

            var review = await _context.ProductReviews.FirstOrDefaultAsync(item =>
                item.ProductId == productId && item.ApplicationUserId == userId);
            if (review != null && review.Status != SD.ReviewRejected)
                throw new InvalidOperationException(review.Status == SD.ReviewPending
                    ? "Your review is already waiting for approval."
                    : "You already have a published review for this product.");

            if (review == null)
            {
                review = new ProductReview
                {
                    ProductId = productId,
                    ApplicationUserId = userId,
                    CreatedAt = DateTimeOffset.UtcNow
                };
                _context.ProductReviews.Add(review);
            }

            review.VerifiedOrderId = verifiedOrderId;
            review.Rating = rating;
            review.Title = title.Trim();
            review.Comment = comment.Trim();
            review.Status = SD.ReviewPending;
            review.CreatedAt = DateTimeOffset.UtcNow;
            review.ReviewedAt = null;
            review.ReviewedByUserId = null;

            await _context.SaveChangesAsync();
            return review;
        }

        public async Task<IReadOnlyList<ProductReview>> GetPendingAsync() =>
            await _context.ProductReviews.AsNoTracking()
                .Include(review => review.Product)
                .Include(review => review.ApplicationUser)
                .Where(review => review.Status == SD.ReviewPending)
                .OrderBy(review => review.CreatedAt)
                .ToListAsync();

        public async Task<bool> ModerateAsync(int reviewId, bool approve, string reviewerId)
        {
            var review = await _context.ProductReviews.FirstOrDefaultAsync(item =>
                item.Id == reviewId && item.Status == SD.ReviewPending);
            if (review == null) return false;

            review.Status = approve ? SD.ReviewApproved : SD.ReviewRejected;
            review.ReviewedAt = DateTimeOffset.UtcNow;
            review.ReviewedByUserId = reviewerId;
            await _context.SaveChangesAsync();
            return true;
        }

        private Task<int?> GetVerifiedOrderIdAsync(int productId, string userId) =>
            _context.OrderDetails.AsNoTracking()
                .Where(detail => detail.ProductId == productId &&
                    detail.OrderHeader.ApplicationUserId == userId &&
                    detail.OrderHeader.PaymentStatus == SD.Approve &&
                    detail.OrderHeader.OrderStatus != SD.Cancelled)
                .OrderByDescending(detail => detail.OrderHeader.OrderDate)
                .Select(detail => (int?)detail.OrderHeaderId)
                .FirstOrDefaultAsync();
    }
}
