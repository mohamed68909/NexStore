using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.RateLimiting;
using Microsoft.EntityFrameworkCore;
using System;
using System.Security.Claims;
using System.Threading.Tasks;
using NexStore.Api.DTOs;
using NexStore.Entities.Models;
using NexStore.Services.Interfaces;
using NexStore.Utilities;

namespace NexStore.Api.Controllers
{
    public class AuthController : BaseApiController
    {
        private readonly UserManager<ApplicationUser> _userManager;
        private readonly SignInManager<ApplicationUser> _signInManager;
        private readonly ITokenService _tokenService;
        private readonly IOTPService _otpService;
        private readonly IWebHostEnvironment _environment;

        public AuthController(
            UserManager<ApplicationUser> userManager,
            SignInManager<ApplicationUser> signInManager,
            ITokenService tokenService,
            IOTPService otpService,
            IWebHostEnvironment environment)
        {
            _userManager = userManager;
            _signInManager = signInManager;
            _tokenService = tokenService;
            _otpService = otpService;
            _environment = environment;
        }

        [HttpPost("register")]
        public async Task<ActionResult<OtpChallengeDto>> Register(RegisterDto registerDto)
        {
            if (await UserExists(registerDto.Email)) return BadRequest("Email is taken");

            var user = new ApplicationUser
            {
                UserName = registerDto.Email.ToLower(),
                Email = registerDto.Email.ToLower(),
                Name = registerDto.Name,
                Address = registerDto.Address,
                City = registerDto.City,
                PhoneNumber = registerDto.PhoneNumber,
                EmailConfirmed = false // Require OTP
            };

            var result = await _userManager.CreateAsync(user, registerDto.Password);

            if (!result.Succeeded) return BadRequest(result.Errors);

            await _userManager.AddToRoleAsync(user, SD.CustomerRole);

            // Generate OTP
            var otp = _otpService.GenerateOTP();
            user.OTPCode = otp;
            user.OTPExpiry = DateTimeOffset.UtcNow.AddMinutes(10);
            user.OTPPurpose = SD.EmailConfirmationOtp;
            user.OTPFailedAttempts = 0;
            await _userManager.UpdateAsync(user);

            if (!await _otpService.SendOTPAsync(user.Email!, otp))
            {
                ClearOTP(user);
                await _userManager.UpdateAsync(user);
                return StatusCode(StatusCodes.Status503ServiceUnavailable, "Verification email could not be sent. Please try again later.");
            }

            return Accepted(new OtpChallengeDto
            {
                Email = user.Email ?? string.Empty,
                DevOtp = _environment.IsDevelopment() ? otp : null
            });
        }

        // FIX 8: Rate limited to 5 requests/min per IP to prevent OTP brute-force
        // FIX 4: lockoutOnFailure must be enabled — configured in Identity options in Program.cs
        [HttpPost("login")]
        [EnableRateLimiting("AuthPolicy")]
        public async Task<ActionResult<OtpChallengeDto>> Login(LoginDto loginDto)
        {
            var user = await _userManager.FindByEmailAsync(loginDto.Email);

            if (user == null) return Unauthorized("Invalid email or password.");

            // FIX 4: lockoutOnFailure: true — failed attempts now count toward lockout
            var result = await _signInManager.CheckPasswordSignInAsync(user, loginDto.Password, lockoutOnFailure: true);

            if (!result.Succeeded) return Unauthorized("Invalid email or password.");

            if (!user.EmailConfirmed)
            {
                return Unauthorized("Please verify your account using OTP.");
            }

            var otp = _otpService.GenerateOTP();
            user.OTPCode = otp;
            user.OTPExpiry = DateTimeOffset.UtcNow.AddMinutes(10);
            user.OTPPurpose = SD.LoginOtp;
            user.OTPFailedAttempts = 0;
            await _userManager.UpdateAsync(user);

            if (!await _otpService.SendOTPAsync(user.Email!, otp))
            {
                ClearOTP(user);
                await _userManager.UpdateAsync(user);
                return StatusCode(StatusCodes.Status503ServiceUnavailable, "Login code could not be sent. Please try again.");
            }

            return Ok(new OtpChallengeDto
            {
                Email = user.Email ?? string.Empty,
                DevOtp = _environment.IsDevelopment() ? otp : null
            });
        }

        // FIX 8: Rate limited to 5 requests/min per IP to prevent OTP enumeration
        [HttpPost("verify-otp")]
        [EnableRateLimiting("AuthPolicy")]
        public async Task<ActionResult> VerifyOTP(VerifyOTPDto verifyDto)
        {
            var user = await _userManager.FindByEmailAsync(verifyDto.Email);
            if (user == null) return BadRequest("Invalid or expired OTP");

            if (user.OTPPurpose == SD.EmailConfirmationOtp && TryConsumeOTP(user, verifyDto.OTP))
            {
                user.EmailConfirmed = true;
                ClearOTP(user);
                await _userManager.UpdateAsync(user);
                return Ok("Account verified successfully");
            }

            await _userManager.UpdateAsync(user);
            return BadRequest("Invalid or expired OTP");
        }

        [HttpPost("verify-login-otp")]
        [EnableRateLimiting("AuthPolicy")]
        public async Task<ActionResult<UserDto>> VerifyLoginOTP(VerifyLoginOTPDto verifyDto)
        {
            var user = await _userManager.FindByEmailAsync(verifyDto.Email);
            if (user == null || !user.EmailConfirmed || user.OTPPurpose != SD.LoginOtp)
                return Unauthorized("Invalid or expired login code.");

            if (!TryConsumeOTP(user, verifyDto.OTP))
            {
                await _userManager.UpdateAsync(user);
                return Unauthorized("Invalid or expired login code.");
            }

            ClearOTP(user);
            await _userManager.UpdateAsync(user);

            var roles = await _userManager.GetRolesAsync(user);
            return Ok(new UserDto
            {
                Id = user.Id,
                Email = user.Email ?? string.Empty,
                Name = user.Name,
                Token = _tokenService.CreateToken(user, roles)
            });
        }

        [HttpPost("resend-verification")]
        [EnableRateLimiting("AuthPolicy")]
        public async Task<IActionResult> ResendVerification(ResendOTPDto resendDto)
        {
            var user = await _userManager.FindByEmailAsync(resendDto.Email);
            // Keep the response the same whether the address exists or is already confirmed.
            if (user == null || user.EmailConfirmed)
                return Ok(new { message = "If the account needs verification, a new code has been sent." });

            var otp = _otpService.GenerateOTP();
            user.OTPCode = otp;
            user.OTPExpiry = DateTimeOffset.UtcNow.AddMinutes(10);
            user.OTPPurpose = SD.EmailConfirmationOtp;
            user.OTPFailedAttempts = 0;
            await _userManager.UpdateAsync(user);

            if (!await _otpService.SendOTPAsync(user.Email!, otp))
            {
                ClearOTP(user);
                await _userManager.UpdateAsync(user);
                return StatusCode(StatusCodes.Status503ServiceUnavailable, "Verification email could not be sent. Please try again later.");
            }

            return Ok(new { message = "If the account needs verification, a new code has been sent." });
        }

        // GET /api/auth/me - returns current user info from JWT
        [HttpGet("me")]
        [Microsoft.AspNetCore.Authorization.Authorize]
        public async Task<ActionResult<UserDto>> Me()
        {
            var userId = User.FindFirstValue(System.Security.Claims.ClaimTypes.NameIdentifier);
            if (string.IsNullOrEmpty(userId)) return Unauthorized();

            var user = await _userManager.FindByIdAsync(userId);
            if (user == null) return NotFound();

            var roles = await _userManager.GetRolesAsync(user);

            return new UserDto
            {
                Id    = user.Id,
                Email = user.Email ?? string.Empty,
                Name  = user.Name ?? string.Empty,
                Token = _tokenService.CreateToken(user, roles)
            };
        }

        private async Task<bool> UserExists(string email)
        {
            return await _userManager.Users.AnyAsync(x => x.Email == email.ToLower());
        }

        private bool TryConsumeOTP(ApplicationUser user, string otp)
        {
            if (user.OTPFailedAttempts >= 5 || !_otpService.ValidateOTP(user, otp))
            {
                user.OTPFailedAttempts++;
                if (user.OTPFailedAttempts >= 5)
                    ClearOTP(user);
                return false;
            }

            return true;
        }

        private static void ClearOTP(ApplicationUser user)
        {
            user.OTPCode = null;
            user.OTPExpiry = null;
            user.OTPPurpose = null;
            user.OTPFailedAttempts = 0;
        }
    }
}
