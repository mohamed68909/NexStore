using System.ComponentModel.DataAnnotations;

namespace NexStore.Api.DTOs
{
    public class ApplyAsSellerDto
    {
        [Required]
        [MaxLength(120)]
        public string BusinessName { get; set; } = string.Empty;

        [MaxLength(1000)]
        public string? Description { get; set; }
    }

    public class SellerProfileDto
    {
        public int Id { get; set; }
        public string BusinessName { get; set; } = string.Empty;
        public string Description { get; set; } = string.Empty;
        public string Status { get; set; } = string.Empty;
        public DateTimeOffset CreatedAt { get; set; }
        public string ContactName { get; set; } = string.Empty;
        public string ContactEmail { get; set; } = string.Empty;
    }

    public class ReviewSellerDto
    {
        public bool Approve { get; set; }
    }

    public class SellerProductInputDto
    {
        [Required]
        [MaxLength(150)]
        public string Name { get; set; } = string.Empty;

        [MaxLength(2000)]
        public string Description { get; set; } = string.Empty;

        [Range(typeof(decimal), "0.01", "1000000000")]
        public decimal Price { get; set; }

        [Range(1, int.MaxValue)]
        public int CategoryId { get; set; }

        [Range(0, 1000000)]
        public int StockQuantity { get; set; } = 100;

        public IFormFile? Image { get; set; }

        public List<IFormFile>? Images { get; set; }
    }

    public class ReviewSellerProductDto
    {
        public bool Approve { get; set; }
    }
}
