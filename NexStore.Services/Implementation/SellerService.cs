using Microsoft.AspNetCore.Identity;
using Microsoft.EntityFrameworkCore;
using NexStore.DataAccess.Data;
using NexStore.Entities.Models;
using NexStore.Services.Interfaces;
using NexStore.Utilities;

namespace NexStore.Services.Implementation
{
    public class SellerService : ISellerService
    {
        private readonly ApplicationDbContext _context;
        private readonly UserManager<ApplicationUser> _userManager;

        public SellerService(ApplicationDbContext context, UserManager<ApplicationUser> userManager)
        {
            _context = context;
            _userManager = userManager;
        }

        public Task<SellerProfile?> GetByUserIdAsync(string userId) =>
            _context.SellerProfiles.AsNoTracking()
                .FirstOrDefaultAsync(profile => profile.ApplicationUserId == userId);

        public async Task<SellerProfile> ApplyAsync(string userId, string businessName, string? description)
        {
            var existing = await _context.SellerProfiles
                .FirstOrDefaultAsync(profile => profile.ApplicationUserId == userId);

            if (existing != null)
            {
                if (existing.Status != SD.SellerRejected)
                    throw new InvalidOperationException("A seller application is already pending or approved.");

                existing.BusinessName = businessName.Trim();
                existing.Description = description?.Trim() ?? string.Empty;
                existing.Status = SD.SellerPending;
                existing.CreatedAt = DateTimeOffset.UtcNow;
                existing.ReviewedAt = null;
                existing.ReviewedByUserId = null;
            }
            else
            {
                existing = new SellerProfile
                {
                    ApplicationUserId = userId,
                    BusinessName = businessName.Trim(),
                    Description = description?.Trim() ?? string.Empty,
                    Status = SD.SellerPending,
                    CreatedAt = DateTimeOffset.UtcNow
                };
                _context.SellerProfiles.Add(existing);
            }

            await _context.SaveChangesAsync();
            return existing;
        }

        public async Task<IReadOnlyList<SellerProfile>> GetApplicationsAsync(string? status)
        {
            IQueryable<SellerProfile> query = _context.SellerProfiles.AsNoTracking()
                .Include(profile => profile.ApplicationUser);
            if (!string.IsNullOrWhiteSpace(status))
                query = query.Where(profile => profile.Status == status);
            return await query.OrderBy(profile => profile.CreatedAt).ToListAsync();
        }

        public async Task<bool> ReviewAsync(int sellerProfileId, bool approve, string reviewerUserId)
        {
            var profile = await _context.SellerProfiles
                .FirstOrDefaultAsync(item => item.Id == sellerProfileId);
            if (profile == null || profile.Status != SD.SellerPending)
                return false;

            var user = await _userManager.FindByIdAsync(profile.ApplicationUserId);
            if (user == null)
                return false;

            profile.Status = approve ? SD.SellerApproved : SD.SellerRejected;
            profile.ReviewedAt = DateTimeOffset.UtcNow;
            profile.ReviewedByUserId = reviewerUserId;

            if (approve && !await _userManager.IsInRoleAsync(user, SD.SellerRole))
            {
                var roleResult = await _userManager.AddToRoleAsync(user, SD.SellerRole);
                if (!roleResult.Succeeded)
                    throw new InvalidOperationException("Could not assign the seller role.");
            }

            await _context.SaveChangesAsync();
            return true;
        }
    }
}
