using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using System.Security.Claims;
using NexStore.Api.DTOs;
using NexStore.Services.Interfaces;

namespace NexStore.Api.Controllers
{
    [Authorize]
    public class WishlistController : BaseApiController
    {
        private readonly IWishlistService _wishlistService;

        public WishlistController(IWishlistService wishlistService) => _wishlistService = wishlistService;

        [HttpGet]
        public async Task<ActionResult<IEnumerable<ProductDto>>> GetMine()
        {
            var userId = User.FindFirstValue(ClaimTypes.NameIdentifier);
            if (string.IsNullOrEmpty(userId)) return Unauthorized();

            var products = await _wishlistService.GetProductsAsync(userId);
            return Ok(products.Select(product => new ProductDto
            {
                Id = product.Id,
                Name = product.Name,
                Description = product.Description,
                Price = product.Price,
                StockQuantity = product.StockQuantity,
                ImageUrl = product.Img,
                CategoryId = product.CategoryId,
                CategoryName = product.Category?.Name ?? string.Empty,
                IsApproved = product.IsApproved
            }));
        }

        [HttpPost("{productId:int}")]
        public async Task<IActionResult> Add(int productId)
        {
            var userId = User.FindFirstValue(ClaimTypes.NameIdentifier);
            if (string.IsNullOrEmpty(userId)) return Unauthorized();

            var added = await _wishlistService.AddAsync(userId, productId);
            return added ? Ok(new { message = "Product saved to your wishlist." }) : NotFound();
        }

        [HttpDelete("{productId:int}")]
        public async Task<IActionResult> Remove(int productId)
        {
            var userId = User.FindFirstValue(ClaimTypes.NameIdentifier);
            if (string.IsNullOrEmpty(userId)) return Unauthorized();

            var removed = await _wishlistService.RemoveAsync(userId, productId);
            return removed ? NoContent() : NotFound();
        }
    }
}
