using System.ComponentModel.DataAnnotations;

namespace NexStore.Entities.Models
{
    public class WishlistItem
    {
        public int Id { get; set; }

        [Required, MaxLength(450)]
        public string ApplicationUserId { get; set; } = string.Empty;
        public ApplicationUser ApplicationUser { get; set; } = default!;

        public int ProductId { get; set; }
        public Product Product { get; set; } = default!;

        public DateTimeOffset CreatedAt { get; set; } = DateTimeOffset.UtcNow;
    }
}
