using Microsoft.AspNetCore.Mvc;
using NexStore.Api.DTOs;
using NexStore.Services.Interfaces;

namespace NexStore.Api.Controllers
{
    public class ProductsController : BaseApiController
    {
        private readonly IProductService _productService;

        public ProductsController(IProductService productService)
        {
            _productService = productService;
        }

        private static ProductDto MapToDto(NexStore.Entities.Models.Product p) => ProductDto.FromEntity(p);

        /// <summary>GET /api/products?page=1&pageSize=12&sortBy=name&sortDesc=false</summary>
        [HttpGet]
        public IActionResult Get(
            [FromQuery] int page = 1,
            [FromQuery] int pageSize = 12,
            [FromQuery] string? sortBy = null,
            [FromQuery] bool sortDesc = false)
        {
            if (page < 1) page = 1;
            if (pageSize < 1 || pageSize > 100) pageSize = 12;

            var all = _productService.GetAllProducts().Where(product => product.IsApproved);

            // Sort
            all = sortBy?.ToLowerInvariant() switch
            {
                "price" => sortDesc ? all.OrderByDescending(p => p.Price) : all.OrderBy(p => p.Price),
                "name"  => sortDesc ? all.OrderByDescending(p => p.Name)  : all.OrderBy(p => p.Name),
                _       => all.OrderByDescending(p => p.Id)
            };

            var totalCount = all.Count();
            var items = all.Skip((page - 1) * pageSize).Take(pageSize).Select(MapToDto).ToList();

            return Ok(new PagedProductsDto
            {
                Items      = items,
                TotalCount = totalCount,
                PageNumber = page,
                PageSize   = pageSize
            });
        }

        /// <summary>GET /api/products/{id}</summary>
        [HttpGet("{id:int}")]
        public IActionResult GetById(int id)
        {
            var product = _productService.GetProductById(id);
            if (product == null || !product.IsApproved)
                return NotFound(new { success = false, message = "Product not found" });
            return Ok(MapToDto(product));
        }

        /// <summary>GET /api/products/category/{categoryId}?page=1&pageSize=12</summary>
        [HttpGet("category/{categoryId:int}")]
        public IActionResult GetByCategory(
            int categoryId,
            [FromQuery] int page = 1,
            [FromQuery] int pageSize = 12)
        {
            if (page < 1) page = 1;
            if (pageSize < 1 || pageSize > 100) pageSize = 12;

            var all = _productService.GetProductsByCategoryId(categoryId).Where(product => product.IsApproved);
            var totalCount = all.Count();
            var items = all.Skip((page - 1) * pageSize).Take(pageSize).Select(MapToDto).ToList();

            return Ok(new PagedProductsDto
            {
                Items      = items,
                TotalCount = totalCount,
                PageNumber = page,
                PageSize   = pageSize
            });
        }

        // Kept for source compatibility with in-process callers; the HTTP route uses SQL Full-Text Search below.
        [NonAction]
        public IActionResult Search(
            string? q,
            int page = 1,
            int pageSize = 12,
            int? categoryId = null)
        {
            if (page < 1) page = 1;
            if (pageSize < 1 || pageSize > 100) pageSize = 12;

            var all = _productService.GetAllProducts().Where(product => product.IsApproved);
            if (!string.IsNullOrWhiteSpace(q))
            {
                var term = q.Trim();
                all = all.Where(p =>
                    p.Name.Contains(term, StringComparison.OrdinalIgnoreCase) ||
                    p.Description.Contains(term, StringComparison.OrdinalIgnoreCase));
            }
            if (categoryId.HasValue)
                all = all.Where(p => p.CategoryId == categoryId.Value);

            var totalCount = all.Count();
            var items = all.OrderByDescending(p => p.Id)
                .Skip((page - 1) * pageSize)
                .Take(pageSize)
                .Select(MapToDto)
                .ToList();

            return Ok(new PagedProductsDto
            {
                Items = items,
                TotalCount = totalCount,
                PageNumber = page,
                PageSize = pageSize
            });
        }

        /// <summary>GET /api/products/search?q=laptop&page=1&pageSize=12&categoryId=2</summary>
        [HttpGet("search")]
        public async Task<IActionResult> SearchFullText(
            [FromQuery] string? q,
            [FromQuery] int page = 1,
            [FromQuery] int pageSize = 12,
            [FromQuery] int? categoryId = null)
        {
            if (page < 1) page = 1;
            if (pageSize < 1 || pageSize > 100) pageSize = 12;

            if (string.IsNullOrWhiteSpace(q))
            {
                var all = _productService.GetAllProducts().Where(product => product.IsApproved);
                if (categoryId.HasValue)
                    all = all.Where(p => p.CategoryId == categoryId.Value);

                var total = all.Count();
                var emptyQueryItems = all.OrderByDescending(p => p.Id)
                    .Skip((page - 1) * pageSize)
                    .Take(pageSize)
                    .Select(MapToDto)
                    .ToList();

                return Ok(new PagedProductsDto
                {
                    Items = emptyQueryItems,
                    TotalCount = total,
                    PageNumber = page,
                    PageSize = pageSize
                });
            }

            var result = await _productService.SearchProductsAsync(q, categoryId, page, pageSize);

            return Ok(new PagedProductsDto
            {
                Items = result.Items.Select(MapToDto).ToList(),
                TotalCount = result.TotalCount,
                PageNumber = result.PageNumber,
                PageSize = result.PageSize
            });
        }
    }
}
