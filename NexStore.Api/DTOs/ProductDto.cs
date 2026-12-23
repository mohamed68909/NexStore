using NexStore.Entities.Models;

namespace NexStore.Api.DTOs
{
    public class ProductDto
    {
        public int Id { get; set; }
        public string Name { get; set; } = string.Empty;
        public string Description { get; set; } = string.Empty;
        public decimal Price { get; set; }
        public int StockQuantity { get; set; }
        public string ImageUrl { get; set; } = string.Empty;
        public List<string> ImageUrls { get; set; } = new();
        public int CategoryId { get; set; }
        public string CategoryName { get; set; } = string.Empty;
        public bool IsApproved { get; set; }

        public static ProductDto FromEntity(Product p)
        {
            var urls = new List<string>();
            if (!string.IsNullOrWhiteSpace(p.Img))
            {
                urls.Add(p.Img);
            }

            if (p.Images is { Count: > 0 })
            {
                foreach (var img in p.Images.OrderBy(i => i.DisplayOrder).ThenBy(i => i.Id))
                {
                    if (!string.IsNullOrWhiteSpace(img.ImageUrl) &&
                        !urls.Contains(img.ImageUrl, StringComparer.OrdinalIgnoreCase))
                    {
                        urls.Add(img.ImageUrl);
                    }
                }
            }

            var primary = urls.Count > 0 ? urls[0] : p.Img;

            return new ProductDto
            {
                Id = p.Id,
                Name = p.Name,
                Description = p.Description,
                Price = p.Price,
                StockQuantity = p.StockQuantity,
                ImageUrl = primary,
                ImageUrls = urls,
                CategoryId = p.CategoryId,
                CategoryName = p.Category?.Name ?? string.Empty,
                IsApproved = p.IsApproved
            };
        }
    }

    public class PagedProductsDto
    {
        public List<ProductDto> Items { get; set; } = new();
        public int TotalCount { get; set; }
        public int PageNumber { get; set; }
        public int PageSize { get; set; }
        public int TotalPages => (int)Math.Ceiling((double)TotalCount / PageSize);
    }
}
