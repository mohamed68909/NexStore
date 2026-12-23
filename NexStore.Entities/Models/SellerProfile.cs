using System.ComponentModel.DataAnnotations;

namespace NexStore.Entities.Models
{
    public class SellerProfile
    {
        public int Id { get; set; }

        [Required]
        [MaxLength(450)]
        public string ApplicationUserId { get; set; } = string.Empty;

        public ApplicationUser ApplicationUser { get; set; } = default!;

        [Required]
        [MaxLength(120)]
        public string BusinessName { get; set; } = string.Empty;

        [MaxLength(1000)]
        public string Description { get; set; } = string.Empty;

        [Required]
        [MaxLength(24)]
        public string Status { get; set; } = "Pending";

        public DateTimeOffset CreatedAt { get; set; } = DateTimeOffset.UtcNow;
        public DateTimeOffset? ReviewedAt { get; set; }

        [MaxLength(450)]
        public string? ReviewedByUserId { get; set; }
    }
}
