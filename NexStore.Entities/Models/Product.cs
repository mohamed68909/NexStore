using Microsoft.AspNetCore.Mvc.ModelBinding.Validation;
using System.ComponentModel;
using System.ComponentModel.DataAnnotations;

namespace NexStore.Entities.Models
{
    public class Product
    {
        public int Id { get; set; }

        [Required]
        [MaxLength(150)]
        public string Name { get; set; } = string.Empty;

        [MaxLength(2000)]
        public string Description { get; set; } = string.Empty;

        // Denormalized text kept in sync with the product name, description, and category
        // so SQL Server Full-Text Search can index catalog content in one document.
        [MaxLength(2500)]
        public string SearchText { get; set; } = string.Empty;

        [DisplayName("Image")]
        [ValidateNever]
        [MaxLength(500)]
        public string Img { get; set; } = string.Empty;

        [Required]
        public decimal Price { get; set; }

        [Range(0, 1000000)]
        public int StockQuantity { get; set; } = 100;

        [Required]
        [DisplayName("Category")]
        public int CategoryId { get; set; }
        [ValidateNever]
        public Category Category { get; set; } = default!;

        public int? SellerProfileId { get; set; }

        [ValidateNever]
        public SellerProfile? SellerProfile { get; set; }

        // Existing administrator-managed products remain publicly visible.
        public bool IsApproved { get; set; } = true;

        [ValidateNever]
        public ICollection<ProductImage> Images { get; set; } = new List<ProductImage>();
    }
}
