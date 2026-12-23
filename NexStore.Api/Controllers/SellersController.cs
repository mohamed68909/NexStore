using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using System.Security.Claims;
using NexStore.Api.DTOs;
using NexStore.Services.Interfaces;
using NexStore.Utilities;

namespace NexStore.Api.Controllers
{
    [Authorize]
    public class SellersController : BaseApiController
    {
        private readonly ISellerService _sellerService;
        private readonly IProductService _productService;

        public SellersController(ISellerService sellerService, IProductService productService)
        {
            _sellerService = sellerService;
            _productService = productService;
        }

        [HttpPost("apply")]
        public async Task<ActionResult<SellerProfileDto>> Apply(ApplyAsSellerDto dto)
        {
            var userId = User.FindFirstValue(ClaimTypes.NameIdentifier);
            if (string.IsNullOrEmpty(userId)) return Unauthorized();

            try
            {
                var profile = await _sellerService.ApplyAsync(userId, dto.BusinessName, dto.Description);
                return Ok(Map(profile));
            }
            catch (InvalidOperationException ex)
            {
                return Conflict(new { message = ex.Message });
            }
        }

        [HttpGet("me")]
        public async Task<ActionResult<SellerProfileDto>> GetMine()
        {
            var userId = User.FindFirstValue(ClaimTypes.NameIdentifier);
            if (string.IsNullOrEmpty(userId)) return Unauthorized();

            var profile = await _sellerService.GetByUserIdAsync(userId);
            return profile == null ? NotFound() : Ok(Map(profile));
        }

        [HttpGet("admin/applications")]
        [Authorize(Roles = SD.AdminRole)]
        public async Task<ActionResult<IEnumerable<SellerProfileDto>>> GetApplications([FromQuery] string? status = null)
        {
            var allowed = new[] { SD.SellerPending, SD.SellerApproved, SD.SellerRejected };
            if (!string.IsNullOrWhiteSpace(status) && !allowed.Contains(status))
                return BadRequest("Unsupported seller status.");

            var applications = await _sellerService.GetApplicationsAsync(status);
            return Ok(applications.Select(Map));
        }

        [HttpPost("admin/applications/{id:int}/review")]
        [Authorize(Roles = SD.AdminRole)]
        public async Task<IActionResult> Review(int id, ReviewSellerDto dto)
        {
            var reviewerId = User.FindFirstValue(ClaimTypes.NameIdentifier);
            if (string.IsNullOrEmpty(reviewerId)) return Unauthorized();

            var success = await _sellerService.ReviewAsync(id, dto.Approve, reviewerId);
            return success ? NoContent() : NotFound(new { message = "Pending seller application not found." });
        }

        [HttpGet("products")]
        public async Task<ActionResult<IEnumerable<ProductDto>>> GetMyProducts()
        {
            var seller = await GetApprovedSellerAsync();
            if (seller == null) return Forbid();

            var products = await _productService.GetSellerProductsAsync(seller.Id);
            return Ok(products.Select(MapProduct));
        }

        [HttpPost("products")]
        [Consumes("multipart/form-data")]
        [RequestSizeLimit(25_000_000)]
        public async Task<ActionResult<ProductDto>> AddProduct([FromForm] SellerProductInputDto dto)
        {
            var seller = await GetApprovedSellerAsync();
            if (seller == null) return Forbid();
            if (dto.Image is { Length: > 5 * 1024 * 1024 } || (dto.Images != null && dto.Images.Any(f => f.Length > 5 * 1024 * 1024)))
                return BadRequest(new { message = "Product images must be 5 MB or smaller." });

            using var stream = dto.Image?.OpenReadStream();
            var extraStreams = new List<Stream>();
            try
            {
                var extraTuples = new List<(Stream Stream, string FileName)>();
                if (dto.Images is { Count: > 0 })
                {
                    foreach (var file in dto.Images.Take(6))
                    {
                        var s = file.OpenReadStream();
                        extraStreams.Add(s);
                        extraTuples.Add((s, file.FileName));
                    }
                }

                var product = _productService.AddSellerProduct(
                    new NexStore.Entities.Models.Product
                    {
                        Name = dto.Name,
                        Description = dto.Description,
                        Price = dto.Price,
                        CategoryId = dto.CategoryId,
                        StockQuantity = dto.StockQuantity
                    },
                    seller.Id,
                    stream,
                    dto.Image?.FileName,
                    extraTuples);

                return StatusCode(StatusCodes.Status201Created, MapProduct(product));
            }
            catch (InvalidOperationException ex)
            {
                return BadRequest(new { message = ex.Message });
            }
            finally
            {
                foreach (var s in extraStreams) s.Dispose();
            }
        }

        [HttpPut("products/{id:int}")]
        [Consumes("multipart/form-data")]
        [RequestSizeLimit(25_000_000)]
        public async Task<ActionResult<ProductDto>> UpdateProduct(int id, [FromForm] SellerProductInputDto dto)
        {
            var seller = await GetApprovedSellerAsync();
            if (seller == null) return Forbid();
            if (dto.Image is { Length: > 5 * 1024 * 1024 } || (dto.Images != null && dto.Images.Any(f => f.Length > 5 * 1024 * 1024)))
                return BadRequest(new { message = "Product images must be 5 MB or smaller." });

            using var stream = dto.Image?.OpenReadStream();
            var extraStreams = new List<Stream>();
            try
            {
                var extraTuples = new List<(Stream Stream, string FileName)>();
                if (dto.Images is { Count: > 0 })
                {
                    foreach (var file in dto.Images.Take(6))
                    {
                        var s = file.OpenReadStream();
                        extraStreams.Add(s);
                        extraTuples.Add((s, file.FileName));
                    }
                }

                var product = _productService.UpdateSellerProduct(
                    id,
                    seller.Id,
                    new NexStore.Entities.Models.Product
                    {
                        Name = dto.Name,
                        Description = dto.Description,
                        Price = dto.Price,
                        CategoryId = dto.CategoryId,
                        StockQuantity = dto.StockQuantity
                    },
                    stream,
                    dto.Image?.FileName,
                    extraTuples);

                return product == null ? NotFound() : Ok(MapProduct(product));
            }
            catch (InvalidOperationException ex)
            {
                return BadRequest(new { message = ex.Message });
            }
            finally
            {
                foreach (var s in extraStreams) s.Dispose();
            }
        }

        [HttpPost("admin/products/{id:int}/review")]
        [Authorize(Roles = SD.AdminRole)]
        public IActionResult ReviewProduct(int id, ReviewSellerProductDto dto)
        {
            var success = _productService.ReviewSellerProduct(id, dto.Approve);
            return success ? NoContent() : NotFound(new { message = "Seller product not found." });
        }

        private async Task<NexStore.Entities.Models.SellerProfile?> GetApprovedSellerAsync()
        {
            var userId = User.FindFirstValue(ClaimTypes.NameIdentifier);
            if (string.IsNullOrEmpty(userId)) return null;

            var seller = await _sellerService.GetByUserIdAsync(userId);
            return seller?.Status == SD.SellerApproved ? seller : null;
        }

        private static ProductDto MapProduct(NexStore.Entities.Models.Product product) => ProductDto.FromEntity(product);

        private static SellerProfileDto Map(NexStore.Entities.Models.SellerProfile profile) => new()
        {
            Id = profile.Id,
            BusinessName = profile.BusinessName,
            Description = profile.Description,
            Status = profile.Status,
            CreatedAt = profile.CreatedAt,
            ContactName = profile.ApplicationUser?.Name ?? string.Empty,
            ContactEmail = profile.ApplicationUser?.Email ?? string.Empty
        };
    }
}
