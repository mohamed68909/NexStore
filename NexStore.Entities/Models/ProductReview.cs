using System.ComponentModel.DataAnnotations;
using Microsoft.AspNetCore.Mvc.ModelBinding.Validation;

namespace NexStore.Entities.Models
{
    public class ProductReview
    {
        public int Id { get; set; }

        public int ProductId { get; set; }
        [ValidateNever]
        public Product Product { get; set; } = default!;

        [Required, MaxLength(450)]
        public string ApplicationUserId { get; set; } = string.Empty;
        [ValidateNever]
        public ApplicationUser ApplicationUser { get; set; } = default!;

        public int? VerifiedOrderId { get; set; }
        [ValidateNever]
        public OrderHeader? VerifiedOrder { get; set; }

        [Range(1, 5)]
        public int Rating { get; set; }

        [MaxLength(120)]
        public string Title { get; set; } = string.Empty;

        [Required, MaxLength(1500)]
        public string Comment { get; set; } = string.Empty;

        [MaxLength(20)]
        public string Status { get; set; } = "Pending";

        public DateTimeOffset CreatedAt { get; set; } = DateTimeOffset.UtcNow;
        public DateTimeOffset? ReviewedAt { get; set; }

        [MaxLength(450)]
        public string? ReviewedByUserId { get; set; }
    }
}
