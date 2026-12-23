using System.ComponentModel.DataAnnotations;

namespace NexStore.Api.DTOs
{
    public class SubmitProductReviewDto
    {
        [Range(1, 5)]
        public int Rating { get; set; }

        [MaxLength(120)]
        public string Title { get; set; } = string.Empty;

        [Required]
        [MinLength(5)]
        [MaxLength(1500)]
        public string Comment { get; set; } = string.Empty;
    }

    public class ProductReviewDto
    {
        public int Id { get; set; }
        public int Rating { get; set; }
        public string Title { get; set; } = string.Empty;
        public string Comment { get; set; } = string.Empty;
        public string CustomerName { get; set; } = string.Empty;
        public DateTimeOffset CreatedAt { get; set; }
        public bool VerifiedPurchase { get; set; } = true;
    }

    public class ProductReviewListDto
    {
        public IReadOnlyList<ProductReviewDto> Items { get; set; } = [];
        public int TotalCount { get; set; }
        public double AverageRating { get; set; }
        public int PageNumber { get; set; }
        public int PageSize { get; set; }
    }

    public class ProductReviewEligibilityDto
    {
        public bool HasPurchased { get; set; }
        public bool CanReview { get; set; }
        public string? MyReviewStatus { get; set; }
    }
}
