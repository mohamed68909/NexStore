using System;
using System.Collections.Generic;
using System.Linq;
using System.Linq.Expressions;
using FluentAssertions;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.Logging;
using Moq;
using NexStore.Entities.Models;
using NexStore.Entities.Repositories;
using NexStore.Services.Implementation;
using Xunit;

namespace NexStore.Tests.Services
{
    public class CartServiceTests
    {
        private readonly Mock<IUnitOfWork> _mockUow;
        private readonly Mock<ILogger<CartService>> _mockLogger;
        private readonly Mock<IConfiguration> _mockConfig;
        private readonly CartService _cartService;

        public CartServiceTests()
        {
            _mockUow = new Mock<IUnitOfWork> { DefaultValue = DefaultValue.Mock };
            _mockLogger = new Mock<ILogger<CartService>>();
            _mockConfig = new Mock<IConfiguration>();

            _cartService = new CartService(
                _mockUow.Object,
                _mockLogger.Object,
                _mockConfig.Object
            );
        }

        [Theory]
        [InlineData(0)]
        [InlineData(-1)]
        [InlineData(-5)]
        public void AddToCart_WhenCountIsZeroOrNegative_ReturnsFalse(int count)
        {
            // Act
            var result = _cartService.AddToCart("user-1", 10, count);

            // Assert
            result.Should().BeFalse();
            _mockUow.Verify(u => u.ShoppingCart.Add(It.IsAny<ShoppingCart>()), Times.Never);
        }

        [Fact]
        public void AddToCart_WhenProductDoesNotExist_ReturnsFalse()
        {
            // Arrange
            _mockUow.Setup(u => u.Product.GetFirstOrDefault(
                It.IsAny<Expression<Func<Product, bool>>>(),
                It.IsAny<string>()))
                .Returns((Product?)null);

            // Act
            var result = _cartService.AddToCart("user-1", 999, 1);

            // Assert
            result.Should().BeFalse();
            _mockUow.Verify(u => u.ShoppingCart.Add(It.IsAny<ShoppingCart>()), Times.Never);
        }

        [Fact]
        public void AddToCart_WhenProductExistsAndNotAlreadyInCart_AddsNewItemAndReturnsTrue()
        {
            // Arrange
            var product = new Product { Id = 1, Name = "Laptop", Price = 1000m };
            _mockUow.Setup(u => u.Product.GetFirstOrDefault(
                It.IsAny<Expression<Func<Product, bool>>>(),
                It.IsAny<string>()))
                .Returns(product);

            _mockUow.Setup(u => u.ShoppingCart.GetFirstOrDefault(
                It.IsAny<Expression<Func<ShoppingCart, bool>>>(),
                It.IsAny<string>()))
                .Returns((ShoppingCart?)null);

            // Act
            var result = _cartService.AddToCart("user-1", 1, 2);

            // Assert
            result.Should().BeTrue();
            _mockUow.Verify(u => u.ShoppingCart.Add(It.Is<ShoppingCart>(c =>
                c.ApplicationUserId == "user-1" &&
                c.ProductId == 1 &&
                c.Count == 2)), Times.Once);
            _mockUow.Verify(u => u.Complete(), Times.Once);
        }

        [Fact]
        public void AddToCart_WhenProductExistsAndAlreadyInCart_IncreasesCountAndReturnsTrue()
        {
            // Arrange
            var product = new Product { Id = 1, Name = "Laptop", Price = 1000m };
            var existingCart = new ShoppingCart { Id = 5, ApplicationUserId = "user-1", ProductId = 1, Count = 2 };

            _mockUow.Setup(u => u.Product.GetFirstOrDefault(
                It.IsAny<Expression<Func<Product, bool>>>(),
                It.IsAny<string>()))
                .Returns(product);

            _mockUow.Setup(u => u.ShoppingCart.GetFirstOrDefault(
                It.IsAny<Expression<Func<ShoppingCart, bool>>>(),
                It.IsAny<string>()))
                .Returns(existingCart);

            // Act
            var result = _cartService.AddToCart("user-1", 1, 3);

            // Assert
            result.Should().BeTrue();
            _mockUow.Verify(u => u.ShoppingCart.IncreaseCount(existingCart, 3), Times.Once);
            _mockUow.Verify(u => u.Complete(), Times.Once);
        }

        [Fact]
        public void IncrementItem_WhenItemNotFoundOrWrongUser_ReturnsZero()
        {
            // Arrange
            _mockUow.Setup(u => u.ShoppingCart.GetFirstOrDefault(
                It.IsAny<Expression<Func<ShoppingCart, bool>>>(),
                It.IsAny<string>()))
                .Returns((ShoppingCart?)null);

            // Act
            var result = _cartService.IncrementItem(10, "user-1");

            // Assert
            result.Should().Be(0);
        }

        [Fact]
        public void IncrementItem_WhenValid_IncreasesCountAndReturnsNewCount()
        {
            // Arrange
            var cart = new ShoppingCart { Id = 10, ApplicationUserId = "user-1", Count = 3 };
            _mockUow.Setup(u => u.ShoppingCart.GetFirstOrDefault(
                It.IsAny<Expression<Func<ShoppingCart, bool>>>(),
                It.IsAny<string>()))
                .Returns(cart);

            _mockUow.Setup(u => u.ShoppingCart.IncreaseCount(cart, 1))
                .Callback<ShoppingCart, int>((c, i) => c.Count += i)
                .Returns(4);

            // Act
            var result = _cartService.IncrementItem(10, "user-1");

            // Assert
            result.Should().Be(4);
            _mockUow.Verify(u => u.Complete(), Times.Once);
        }

        [Fact]
        public void DecrementItem_WhenCountIsOne_RemovesItemAndReturnsZero()
        {
            // Arrange
            var cart = new ShoppingCart { Id = 10, ApplicationUserId = "user-1", Count = 1 };
            _mockUow.Setup(u => u.ShoppingCart.GetFirstOrDefault(
                It.IsAny<Expression<Func<ShoppingCart, bool>>>(),
                It.IsAny<string>()))
                .Returns(cart);

            // Act
            var result = _cartService.DecrementItem(10, "user-1");

            // Assert
            result.Should().Be(0);
            _mockUow.Verify(u => u.ShoppingCart.Remove(cart), Times.Once);
            _mockUow.Verify(u => u.Complete(), Times.Once);
        }

        [Fact]
        public void DecrementItem_WhenCountGreaterThanOne_DecreasesCountAndReturnsNewCount()
        {
            // Arrange
            var cart = new ShoppingCart { Id = 10, ApplicationUserId = "user-1", Count = 3 };
            _mockUow.Setup(u => u.ShoppingCart.GetFirstOrDefault(
                It.IsAny<Expression<Func<ShoppingCart, bool>>>(),
                It.IsAny<string>()))
                .Returns(cart);

            _mockUow.Setup(u => u.ShoppingCart.DecreaseCount(cart, 1))
                .Callback<ShoppingCart, int>((c, i) => c.Count -= i)
                .Returns(2);

            // Act
            var result = _cartService.DecrementItem(10, "user-1");

            // Assert
            result.Should().Be(2);
            _mockUow.Verify(u => u.Complete(), Times.Once);
        }

        [Fact]
        public void RemoveItem_WhenItemBelongsToUser_RemovesItemAndReturnsRemainingCount()
        {
            // Arrange
            var cart = new ShoppingCart { Id = 10, ApplicationUserId = "user-1", Count = 2 };
            _mockUow.Setup(u => u.ShoppingCart.GetFirstOrDefault(
                It.IsAny<Expression<Func<ShoppingCart, bool>>>(),
                It.IsAny<string>()))
                .Returns(cart);

            _mockUow.Setup(u => u.ShoppingCart.Count(It.IsAny<Expression<Func<ShoppingCart, bool>>>()))
                .Returns(0);

            // Act
            var result = _cartService.RemoveItem(10, "user-1");

            // Assert
            result.Should().Be(0);
            _mockUow.Verify(u => u.ShoppingCart.Remove(cart), Times.Once);
            _mockUow.Verify(u => u.Complete(), Times.Once);
        }

        [Fact]
        public void GetCartViewModel_CalculatesTotalPriceCorrectly()
        {
            // Arrange
            var items = new List<ShoppingCart>
            {
                new ShoppingCart { Product = new Product { Price = 100m }, Count = 2 },
                new ShoppingCart { Product = new Product { Price = 50m }, Count = 3 }
            };

            _mockUow.Setup(u => u.ShoppingCart.GetAll(
                It.IsAny<Expression<Func<ShoppingCart, bool>>>(),
                "Product",
                null))
                .Returns(items);

            // Act
            var vm = _cartService.GetCartViewModel("user-1");

            // Assert
            vm.Should().NotBeNull();
            vm.CartsList.Should().HaveCount(2);
            // 100*2 + 50*3 = 350
            vm.OrderHeader.TotalPrice.Should().Be(350m);
        }
    }
}
