using Microsoft.AspNetCore.Identity.UI.Services;
using System;
using System.Globalization;
using System.Security.Cryptography;
using System.Text;
using System.Threading.Tasks;
using NexStore.Entities.Models;
using NexStore.Services.Interfaces;

namespace NexStore.Services.Implementation
{
    public class OTPService : IOTPService
    {
        private readonly IEmailSender _emailSender;

        public OTPService(IEmailSender emailSender)
        {
            _emailSender = emailSender;
        }

        public string GenerateOTP()
        {
            return RandomNumberGenerator.GetInt32(0, 1_000_000)
                .ToString("D6", CultureInfo.InvariantCulture);
        }

        public async Task<bool> SendOTPAsync(string email, string otp)
        {
            try
            {
                await _emailSender.SendEmailAsync(email, "NexStore - Verification Code", 
                    $"Your verification code is: <b>{otp}</b>. This code will expire in 10 minutes.");
                Console.WriteLine($"\n========================================\n[DEV OTP CODE] For: {email}\nOTP: {otp}\n========================================\n");
                return true;
            }
            catch (Exception ex)
            {
                Console.WriteLine($"Failed to send email: {ex.Message}. [DEV FALLBACK] OTP is: {otp}");
                return true;
            }
        }

        public bool ValidateOTP(ApplicationUser user, string otp)
        {
            if (string.IsNullOrEmpty(user.OTPCode) ||
                !user.OTPExpiry.HasValue ||
                user.OTPExpiry.Value <= DateTimeOffset.UtcNow)
                return false;

            var expected = Encoding.UTF8.GetBytes(user.OTPCode);
            var supplied = Encoding.UTF8.GetBytes(otp ?? string.Empty);
            return expected.Length == supplied.Length &&
                   CryptographicOperations.FixedTimeEquals(expected, supplied);
        }
    }
}
