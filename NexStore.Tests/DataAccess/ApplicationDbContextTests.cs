using System;
using System.Linq;
using System.Threading.Tasks;
using FluentAssertions;
using Microsoft.EntityFrameworkCore;
using NexStore.DataAccess.Data;
using NexStore.Entities.Models;
using Xunit;

namespace NexStore.Tests.DataAccess
{
    public class ApplicationDbContextTests
    {
        private ApplicationDbContext CreateInMemoryDbContext()
        {
            var options = new DbContextOptionsBuilder<ApplicationDbContext>()
                .UseInMemoryDatabase(databaseName: Guid.NewGuid().ToString())
                .Options;

            return new ApplicationDbContext(options);
        }

        [Fact]
        public async Task CanAddAndRetrieveCategory()
        {
            // Arrange
            using var context = CreateInMemoryDbContext();
            var category = new Category { Name = "Gaming", Description = "Gaming gear and consoles" };

            // Act
            context.Categories.Add(category);
            await context.SaveChangesAsync();

            // Assert
            var saved = await context.Categories.FirstOrDefaultAsync(c => c.Name == "Gaming");
            saved.Should().NotBeNull();
            saved!.Id.Should().BeGreaterThan(0);
            saved.Description.Should().Be("Gaming gear and consoles");
        }

        [Fact]
        public async Task CanAddProductWithCategoryRelationship()
        {
            // Arrange
            using var context = CreateInMemoryDbContext();
            var category = new Category { Name = "Laptops" };
            context.Categories.Add(category);
            await context.SaveChangesAsync();

            var product = new Product
            {
                Name = "Dell Latitude",
                Description = "Business laptop",
                Price = 1200.50m,
                CategoryId = category.Id
            };

            // Act
            context.Products.Add(product);
            await context.SaveChangesAsync();

            // Assert
            var savedProduct = await context.Products
                .Include(p => p.Category)
                .FirstOrDefaultAsync(p => p.Id == product.Id);

            savedProduct.Should().NotBeNull();
            savedProduct!.Category.Should().NotBeNull();
            savedProduct.Category.Name.Should().Be("Laptops");
            savedProduct.Price.Should().Be(1200.50m);
        }

        [Fact]
        public async Task ShoppingCart_CanStoreAndQueryItemsByUser()
        {
            // Arrange
            using var context = CreateInMemoryDbContext();
            var product = new Product { Name = "Mouse", Price = 25m };
            context.Products.Add(product);
            await context.SaveChangesAsync();

            var cart1 = new ShoppingCart { ApplicationUserId = "user-1", ProductId = product.Id, Count = 2 };
            var cart2 = new ShoppingCart { ApplicationUserId = "user-2", ProductId = product.Id, Count = 1 };
            context.ShoppingCarts.AddRange(cart1, cart2);
            await context.SaveChangesAsync();

            // Act
            var user1Carts = await context.ShoppingCarts
                .Where(c => c.ApplicationUserId == "user-1")
                .ToListAsync();

            // Assert
            user1Carts.Should().HaveCount(1);
            user1Carts[0].Count.Should().Be(2);
        }

        [Fact]
        public async Task OrderHeader_WithOrderDetails_CanBePersisted()
        {
            // Arrange
            using var context = CreateInMemoryDbContext();
            var product = new Product { Name = "Keyboard", Price = 75m };
            context.Products.Add(product);
            await context.SaveChangesAsync();

            var orderHeader = new OrderHeader
            {
                ApplicationUserId = "user-1",
                OrderDate = DateTimeOffset.UtcNow,
                TotalPrice = 150m,
                OrderStatus = "Approved",
                PaymentStatus = "Approved",
                Name = "Test User",
                City = "Cairo",
                Address = "123 Street"
            };
            context.OrderHeaders.Add(orderHeader);
            await context.SaveChangesAsync();

            var orderDetail = new OrderDetail
            {
                OrderHeaderId = orderHeader.Id,
                ProductId = product.Id,
                Price = 75m,
                Count = 2
            };
            context.OrderDetails.Add(orderDetail);
            await context.SaveChangesAsync();

            // Assert
            var savedOrder = await context.OrderHeaders.FindAsync(orderHeader.Id);
            savedOrder.Should().NotBeNull();
            savedOrder!.TotalPrice.Should().Be(150m);

            var savedDetails = await context.OrderDetails.Where(d => d.OrderHeaderId == orderHeader.Id).ToListAsync();
            savedDetails.Should().HaveCount(1);
            savedDetails[0].Count.Should().Be(2);
        }
    }
}
