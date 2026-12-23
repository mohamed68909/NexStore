using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using System.Security.Claims;
using NexStore.Api.DTOs;
using NexStore.Services.Interfaces;

namespace NexStore.Api.Controllers
{
    [ApiController]
    [Route("api/products/{productId:int}/reviews")]
    public class ProductReviewsController : ControllerBase
    {
        private readonly IProductReviewService _reviewService;
        private readonly IProductService _productService;

        public ProductReviewsController(IProductReviewService reviewService, IProductService productService)
        {
            _reviewService = reviewService;
            _productService = productService;
        }

        [HttpGet]
        [AllowAnonymous]
        public async Task<ActionResult<ProductReviewListDto>> Get(int productId, [FromQuery] int page = 1, [FromQuery] int pageSize = 10)
        {
            var product = _productService.GetProductById(productId);
            if (product == null || !product.IsApproved) return NotFound();
            page = Math.Max(1, page);
            pageSize = Math.Clamp(pageSize, 1, 50);

            var result = await _reviewService.GetApprovedAsync(productId, page, pageSize);
            return Ok(new ProductReviewListDto
            {
                Items = result.Reviews.Select(review => new ProductReviewDto
                {
                    Id = review.Id,
                    Rating = review.Rating,
                    Title = review.Title,
                    Comment = review.Comment,
                    CustomerName = review.ApplicationUser?.Name ?? "Verified customer",
                    CreatedAt = review.CreatedAt
                }).ToList(),
                TotalCount = result.TotalCount,
                AverageRating = result.AverageRating,
                PageNumber = page,
                PageSize = pageSize
            });
        }

        [HttpGet("eligibility")]
        [Authorize]
        public async Task<ActionResult<ProductReviewEligibilityDto>> GetEligibility(int productId)
        {
            var product = _productService.GetProductById(productId);
            if (product == null || !product.IsApproved) return NotFound();
            var userId = User.FindFirstValue(ClaimTypes.NameIdentifier);
            if (string.IsNullOrWhiteSpace(userId)) return Unauthorized();

            var result = await _reviewService.GetEligibilityAsync(productId, userId);
            return Ok(new ProductReviewEligibilityDto
            {
                HasPurchased = result.HasPurchased,
                MyReviewStatus = result.MyReviewStatus,
                CanReview = result.HasPurchased &&
                    (result.MyReviewStatus == null || result.MyReviewStatus == "Rejected")
            });
        }

        [HttpPost]
        [Authorize]
        public async Task<IActionResult> Submit(int productId, SubmitProductReviewDto dto)
        {
            var product = _productService.GetProductById(productId);
            if (product == null || !product.IsApproved) return NotFound();
            var userId = User.FindFirstValue(ClaimTypes.NameIdentifier);
            if (string.IsNullOrWhiteSpace(userId)) return Unauthorized();

            try
            {
                var review = await _reviewService.SubmitAsync(productId, userId, dto.Rating, dto.Title, dto.Comment);
                return Accepted(new { review.Id, review.Status, message = "Review submitted for moderation." });
            }
            catch (InvalidOperationException ex)
            {
                return Conflict(new { message = ex.Message });
            }
        }
    }
}
