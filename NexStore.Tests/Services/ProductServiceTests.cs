using System;
using System.Collections.Generic;
using System.Linq;
using System.Linq.Expressions;
using FluentAssertions;
using Microsoft.Extensions.Options;
using Moq;
using NexStore.Entities.Models;
using NexStore.Entities.Repositories;
using NexStore.Services.Implementation;
using Xunit;

namespace NexStore.Tests.Services
{
    public class ProductServiceTests
    {
        private readonly Mock<IUnitOfWork> _mockUow;
        private readonly Mock<IOptions<ImageUploadSettings>> _mockOptions;
        private readonly ProductService _productService;

        public ProductServiceTests()
        {
            _mockUow = new Mock<IUnitOfWork> { DefaultValue = DefaultValue.Mock };
            _mockOptions = new Mock<IOptions<ImageUploadSettings>>();
            _mockOptions.Setup(o => o.Value).Returns(new ImageUploadSettings { WebRootPath = "test" });

            _productService = new ProductService(_mockUow.Object, _mockOptions.Object);
        }

        [Fact]
        public void GetAllProducts_ReturnsProductsFromRepository()
        {
            // Arrange
            var products = new List<Product>
            {
                new Product { Id = 1, Name = "Product 1", Price = 100m },
                new Product { Id = 2, Name = "Product 2", Price = 200m }
            };

            _mockUow.Setup(u => u.Product.GetAll(null, "Category", null))
                .Returns(products);

            // Act
            var result = _productService.GetAllProducts();

            // Assert
            result.Should().HaveCount(2);
        }

        [Fact]
        public void GetProductById_WhenProductExists_ReturnsProduct()
        {
            // Arrange
            var product = new Product { Id = 10, Name = "Smartphone", Price = 500m };
            _mockUow.Setup(u => u.Product.GetFirstOrDefault(
                It.IsAny<Expression<Func<Product, bool>>>(),
                "Category"))
                .Returns(product);

            // Act
            var result = _productService.GetProductById(10);

            // Assert
            result.Should().NotBeNull();
            result!.Id.Should().Be(10);
            result.Name.Should().Be("Smartphone");
        }

        [Fact]
        public void GetProductById_WhenDoesNotExist_ReturnsNull()
        {
            // Arrange
            _mockUow.Setup(u => u.Product.GetFirstOrDefault(
                It.IsAny<Expression<Func<Product, bool>>>(),
                "Category"))
                .Returns((Product?)null);

            // Act
            var result = _productService.GetProductById(999);

            // Assert
            result.Should().BeNull();
        }

        [Fact]
        public void DeleteProduct_WhenProductDoesNotExist_ReturnsFalse()
        {
            // Arrange
            _mockUow.Setup(u => u.Product.GetFirstOrDefault(
                It.IsAny<Expression<Func<Product, bool>>>(),
                null))
                .Returns((Product?)null);

            // Act
            var result = _productService.DeleteProduct(999);

            // Assert
            result.Should().BeFalse();
            _mockUow.Verify(u => u.Product.Remove(It.IsAny<Product>()), Times.Never);
            _mockUow.Verify(u => u.Complete(), Times.Never);
        }

        [Fact]
        public void DeleteProduct_WhenProductExists_RemovesAndReturnsTrue()
        {
            // Arrange
            var product = new Product { Id = 10, Name = "To Delete", Img = "" };
            _mockUow.Setup(u => u.Product.GetFirstOrDefault(
                It.IsAny<Expression<Func<Product, bool>>>(),
                null))
                .Returns(product);

            // Act
            var result = _productService.DeleteProduct(10);

            // Assert
            result.Should().BeTrue();
            _mockUow.Verify(u => u.Product.Remove(product), Times.Once);
            _mockUow.Verify(u => u.Complete(), Times.Once);
        }
    }
}
