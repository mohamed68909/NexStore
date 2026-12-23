using System.Collections.Generic;
using FluentAssertions;
using Microsoft.AspNetCore.Mvc;
using Moq;
using NexStore.Api.Controllers;
using NexStore.Api.DTOs;
using NexStore.Entities.Models;
using NexStore.Services.Interfaces;
using Xunit;

namespace NexStore.Tests.Controllers
{
    public class ProductsControllerTests
    {
        private readonly Mock<IProductService> _mockProductService;
        private readonly ProductsController _controller;

        public ProductsControllerTests()
        {
            _mockProductService = new Mock<IProductService>();
            _controller = new ProductsController(_mockProductService.Object);
        }

        [Fact]
        public void Get_ReturnsPagedProductsDto_WithCorrectTotalCount()
        {
            // Arrange
            var products = new List<Product>
            {
                new Product { Id = 1, Name = "Laptop A", Price = 1000m, Category = new Category { Name = "Laptops" } },
                new Product { Id = 2, Name = "Laptop B", Price = 1500m, Category = new Category { Name = "Laptops" } },
                new Product { Id = 3, Name = "Phone C", Price = 800m, Category = new Category { Name = "Phones" } }
            };

            _mockProductService.Setup(s => s.GetAllProducts()).Returns(products);

            // Act
            var result = _controller.Get(page: 1, pageSize: 2);

            // Assert
            var okResult = result as OkObjectResult;
            okResult.Should().NotBeNull();
            okResult!.StatusCode.Should().Be(200);

            var pagedDto = okResult.Value as PagedProductsDto;
            pagedDto.Should().NotBeNull();
            pagedDto!.TotalCount.Should().Be(3);
            pagedDto.Items.Should().HaveCount(2);
            pagedDto.PageNumber.Should().Be(1);
            pagedDto.PageSize.Should().Be(2);
            pagedDto.TotalPages.Should().Be(2);
        }

        [Fact]
        public void GetById_WhenProductExists_ReturnsOkWithProductDto()
        {
            // Arrange
            var product = new Product
            {
                Id = 1,
                Name = "MacBook Pro",
                Description = "Apple M3 Chip",
                Price = 2000m,
                Img = "/Images/Products/mac.webp",
                CategoryId = 2,
                Category = new Category { Id = 2, Name = "Laptops" }
            };

            _mockProductService.Setup(s => s.GetProductById(1)).Returns(product);

            // Act
            var result = _controller.GetById(1);

            // Assert
            var okResult = result as OkObjectResult;
            okResult.Should().NotBeNull();
            okResult!.StatusCode.Should().Be(200);

            var dto = okResult.Value as ProductDto;
            dto.Should().NotBeNull();
            dto!.Id.Should().Be(1);
            dto.Name.Should().Be("MacBook Pro");
            dto.CategoryName.Should().Be("Laptops");
            dto.Price.Should().Be(2000m);
        }

        [Fact]
        public void GetById_WhenProductDoesNotExist_ReturnsNotFound()
        {
            // Arrange
            _mockProductService.Setup(s => s.GetProductById(999)).Returns((Product?)null);

            // Act
            var result = _controller.GetById(999);

            // Assert
            var notFoundResult = result as NotFoundObjectResult;
            notFoundResult.Should().NotBeNull();
            notFoundResult!.StatusCode.Should().Be(404);
        }

        [Fact]
        public void Search_FiltersByQueryTerm()
        {
            // Arrange
            var products = new List<Product>
            {
                new Product { Id = 1, Name = "Dell XPS", Description = "Powerful laptop" },
                new Product { Id = 2, Name = "iPhone 15", Description = "Apple smartphone" },
                new Product { Id = 3, Name = "Dell Monitor", Description = "4K display" }
            };

            _mockProductService.Setup(s => s.GetAllProducts()).Returns(products);

            // Act
            var result = _controller.Search(q: "dell", page: 1, pageSize: 10);

            // Assert
            var okResult = result as OkObjectResult;
            okResult.Should().NotBeNull();

            var pagedDto = okResult!.Value as PagedProductsDto;
            pagedDto.Should().NotBeNull();
            pagedDto!.TotalCount.Should().Be(2);
            pagedDto.Items.Should().Contain(p => p.Name == "Dell XPS");
            pagedDto.Items.Should().Contain(p => p.Name == "Dell Monitor");
            pagedDto.Items.Should().NotContain(p => p.Name == "iPhone 15");
        }

        [Fact]
        public void GetByCategory_ReturnsProductsFilteredByCategory()
        {
            // Arrange
            var categoryProducts = new List<Product>
            {
                new Product { Id = 1, Name = "Dell XPS", CategoryId = 5 }
            };

            _mockProductService.Setup(s => s.GetProductsByCategoryId(5)).Returns(categoryProducts);

            // Act
            var result = _controller.GetByCategory(5, page: 1, pageSize: 10);

            // Assert
            var okResult = result as OkObjectResult;
            okResult.Should().NotBeNull();

            var pagedDto = okResult!.Value as PagedProductsDto;
            pagedDto.Should().NotBeNull();
            pagedDto!.TotalCount.Should().Be(1);
            pagedDto.Items[0].Id.Should().Be(1);
        }
    }
}
