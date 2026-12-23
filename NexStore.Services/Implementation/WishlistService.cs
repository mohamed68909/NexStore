using Microsoft.EntityFrameworkCore;
using NexStore.DataAccess.Data;
using NexStore.Entities.Models;
using NexStore.Services.Interfaces;

namespace NexStore.Services.Implementation
{
    public class WishlistService : IWishlistService
    {
        private readonly ApplicationDbContext _context;

        public WishlistService(ApplicationDbContext context) => _context = context;

        public async Task<IReadOnlyList<Product>> GetProductsAsync(string userId) =>
            await _context.WishlistItems.AsNoTracking()
                .Include(item => item.Product)
                    .ThenInclude(product => product.Category)
                .Where(item => item.ApplicationUserId == userId && item.Product.IsApproved)
                .OrderByDescending(item => item.CreatedAt)
                .Select(item => item.Product)
                .ToListAsync();

        public async Task<bool> AddAsync(string userId, int productId)
        {
            var productExists = await _context.Products.AnyAsync(product =>
                product.Id == productId && product.IsApproved);
            if (!productExists) return false;

            var alreadySaved = await _context.WishlistItems.AnyAsync(item =>
                item.ApplicationUserId == userId && item.ProductId == productId);
            if (alreadySaved) return true;

            var wishlistItem = new WishlistItem
            {
                ApplicationUserId = userId,
                ProductId = productId,
                CreatedAt = DateTimeOffset.UtcNow
            };
            _context.WishlistItems.Add(wishlistItem);

            try
            {
                await _context.SaveChangesAsync();
                return true;
            }
            catch (DbUpdateException)
            {
                // Concurrent duplicate saves are idempotent because of the unique index.
                _context.Entry(wishlistItem).State = EntityState.Detached;
                if (await _context.WishlistItems.AnyAsync(item =>
                    item.ApplicationUserId == userId && item.ProductId == productId))
                    return true;
                throw;
            }
        }

        public async Task<bool> RemoveAsync(string userId, int productId)
        {
            var item = await _context.WishlistItems.FirstOrDefaultAsync(entry =>
                entry.ApplicationUserId == userId && entry.ProductId == productId);
            if (item == null) return false;

            _context.WishlistItems.Remove(item);
            await _context.SaveChangesAsync();
            return true;
        }
    }
}
