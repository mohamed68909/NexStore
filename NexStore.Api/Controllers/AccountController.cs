using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc;
using System.Security.Claims;
using NexStore.Api.DTOs;
using NexStore.Entities.Models;

namespace NexStore.Api.Controllers
{
    [Authorize]
    public class AccountController : BaseApiController
    {
        private readonly UserManager<ApplicationUser> _userManager;

        public AccountController(UserManager<ApplicationUser> userManager)
        {
            _userManager = userManager;
        }

        private string GetUserId() =>
            User.FindFirstValue(ClaimTypes.NameIdentifier) ?? string.Empty;

        /// <summary>GET /api/account/me</summary>
        [HttpGet("me")]
        public async Task<ActionResult<UserProfileDto>> GetMe()
        {
            var user = await _userManager.FindByIdAsync(GetUserId());
            if (user == null) return NotFound();

            return new UserProfileDto
            {
                Id          = user.Id,
                Name        = user.Name,
                Email       = user.Email ?? string.Empty,
                PhoneNumber = user.PhoneNumber,
                Address     = user.Address,
                City        = user.City
            };
        }

        /// <summary>PUT /api/account/profile</summary>
        [HttpPut("profile")]
        public async Task<ActionResult<UserProfileDto>> UpdateProfile(UpdateProfileDto dto)
        {
            var user = await _userManager.FindByIdAsync(GetUserId());
            if (user == null) return NotFound();

            user.Name        = dto.Name;
            user.Address     = dto.Address;
            user.City        = dto.City;
            user.PhoneNumber = dto.PhoneNumber;

            var result = await _userManager.UpdateAsync(user);
            if (!result.Succeeded)
                return BadRequest(result.Errors);

            return new UserProfileDto
            {
                Id          = user.Id,
                Name        = user.Name,
                Email       = user.Email ?? string.Empty,
                PhoneNumber = user.PhoneNumber,
                Address     = user.Address,
                City        = user.City
            };
        }

        /// <summary>POST /api/account/change-password</summary>
        [HttpPost("change-password")]
        public async Task<IActionResult> ChangePassword(ChangePasswordDto dto)
        {
            var user = await _userManager.FindByIdAsync(GetUserId());
            if (user == null) return NotFound();

            var result = await _userManager.ChangePasswordAsync(user, dto.CurrentPassword, dto.NewPassword);
            if (!result.Succeeded)
                return BadRequest(result.Errors);

            return NoContent();
        }
    }
}
