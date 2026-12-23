using Microsoft.AspNetCore.Identity.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore;
using NexStore.Entities.Models;

namespace NexStore.DataAccess.Data
{
    // FIX 1: Use generic IdentityDbContext<ApplicationUser> so that custom
    // columns (Name, Address, City, OTPCode, OTPExpiry) are correctly mapped
    // to the AspNetUsers table. Using the non-generic base ignores our custom type.
    public class ApplicationDbContext : IdentityDbContext<ApplicationUser>
    {
        public ApplicationDbContext(DbContextOptions<ApplicationDbContext> options) : base(options)
        {
        }

        protected override void OnModelCreating(ModelBuilder builder)
        {
            base.OnModelCreating(builder);

            // Decimal precision for financial columns
            builder.Entity<Product>().Property(p => p.Price).HasColumnType("decimal(18,2)");
            builder.Entity<OrderHeader>().Property(o => o.TotalPrice).HasColumnType("decimal(18,2)");
            builder.Entity<OrderHeader>().Property(o => o.DiscountAmount).HasColumnType("decimal(18,2)");
            builder.Entity<OrderDetail>().Property(o => o.Price).HasColumnType("decimal(18,2)");
            builder.Entity<Coupon>().Property(c => c.DiscountValue).HasColumnType("decimal(18,2)");
            builder.Entity<Coupon>().Property(c => c.MinimumOrderAmount).HasColumnType("decimal(18,2)");

            // FIX 12: Add indexes on high-frequency foreign-key and filter columns.
            // Without explicit indexes SQL Server scans the entire table for each query.

            // Orders are frequently filtered/joined by user
            builder.Entity<OrderHeader>()
                .HasIndex(o => o.ApplicationUserId)
                .HasDatabaseName("IX_OrderHeaders_ApplicationUserId");

            builder.Entity<OrderHeader>()
                .HasIndex(o => new { o.PaymentStatus, o.OrderDate })
                .HasDatabaseName("IX_OrderHeaders_PaymentStatus_OrderDate");

            // Cart items are always queried by user and by product
            builder.Entity<ShoppingCart>()
                .HasIndex(c => c.ApplicationUserId)
                .HasDatabaseName("IX_ShoppingCarts_ApplicationUserId");

            builder.Entity<ShoppingCart>()
                .HasIndex(c => c.ProductId)
                .HasDatabaseName("IX_ShoppingCarts_ProductId");

            // Products are regularly filtered by category
            builder.Entity<Product>()
                .HasIndex(p => p.CategoryId)
                .HasDatabaseName("IX_Products_CategoryId");

            // Category name should be unique to prevent duplicates
            builder.Entity<Category>()
                .HasIndex(c => c.Name)
                .IsUnique()
                .HasDatabaseName("IX_Categories_Name_Unique");

            builder.Entity<SellerProfile>()
                .HasIndex(s => s.ApplicationUserId)
                .IsUnique()
                .HasDatabaseName("IX_SellerProfiles_ApplicationUserId_Unique");

            builder.Entity<SellerProfile>()
                .HasOne(s => s.ApplicationUser)
                .WithMany()
                .HasForeignKey(s => s.ApplicationUserId)
                .OnDelete(DeleteBehavior.Cascade);

            builder.Entity<Product>()
                .HasOne(p => p.SellerProfile)
                .WithMany()
                .HasForeignKey(p => p.SellerProfileId)
                .OnDelete(DeleteBehavior.SetNull);

            builder.Entity<WishlistItem>()
                .HasIndex(item => new { item.ApplicationUserId, item.ProductId })
                .IsUnique();

            builder.Entity<WishlistItem>()
                .HasOne(item => item.ApplicationUser)
                .WithMany()
                .HasForeignKey(item => item.ApplicationUserId)
                .OnDelete(DeleteBehavior.Cascade);

            builder.Entity<ProductReview>()
                .HasIndex(review => new { review.ApplicationUserId, review.ProductId })
                .IsUnique();

            builder.Entity<ProductReview>()
                .HasIndex(review => new { review.ProductId, review.Status });

            builder.Entity<ProductReview>()
                .HasOne(review => review.VerifiedOrder)
                .WithMany()
                .HasForeignKey(review => review.VerifiedOrderId)
                .OnDelete(DeleteBehavior.SetNull);

            builder.Entity<Coupon>()
                .HasIndex(coupon => coupon.Code)
                .IsUnique();

            builder.Entity<WishlistItem>()
                .HasOne(item => item.Product)
                .WithMany()
                .HasForeignKey(item => item.ProductId)
                .OnDelete(DeleteBehavior.Cascade);

            builder.Entity<ProductImage>()
                .HasOne(img => img.Product)
                .WithMany(p => p.Images)
                .HasForeignKey(img => img.ProductId)
                .OnDelete(DeleteBehavior.Cascade);

            builder.Entity<ProductImage>()
                .HasIndex(img => new { img.ProductId, img.DisplayOrder })
                .HasDatabaseName("IX_ProductImages_ProductId_DisplayOrder");
        }

        public DbSet<Category> Categories { get; set; }
        public DbSet<Product> Products { get; set; }
        public DbSet<ApplicationUser> ApplicationUsers { get; set; }
        public DbSet<ShoppingCart> ShoppingCarts { get; set; }
        public DbSet<OrderHeader> OrderHeaders { get; set; }
        public DbSet<OrderDetail> OrderDetails { get; set; }
        public DbSet<SellerProfile> SellerProfiles { get; set; }
        public DbSet<WishlistItem> WishlistItems { get; set; }
        public DbSet<ProductReview> ProductReviews { get; set; }
        public DbSet<Coupon> Coupons { get; set; }
        public DbSet<ProductImage> ProductImages { get; set; }
    }
}
