using System.Collections.Generic;
using FluentAssertions;
using Microsoft.AspNetCore.Mvc;
using Moq;
using NexStore.Api.Controllers;
using NexStore.Entities.Models;
using NexStore.Services.Interfaces;
using Xunit;

namespace NexStore.Tests.Controllers
{
    public class CategoriesControllerTests
    {
        private readonly Mock<ICategoryService> _mockCategoryService;
        private readonly CategoriesController _controller;

        public CategoriesControllerTests()
        {
            _mockCategoryService = new Mock<ICategoryService>();
            _controller = new CategoriesController(_mockCategoryService.Object);
        }

        [Fact]
        public void Get_ReturnsAllCategoriesWithOkStatus()
        {
            // Arrange
            var categories = new List<Category>
            {
                new Category { Id = 1, Name = "Laptops" },
                new Category { Id = 2, Name = "Smartphones" }
            };
            _mockCategoryService.Setup(s => s.GetAllCategories()).Returns(categories);

            // Act
            var result = _controller.Get();

            // Assert
            var okResult = result as OkObjectResult;
            okResult.Should().NotBeNull();
            okResult!.StatusCode.Should().Be(200);
        }

        [Fact]
        public void GetById_WhenCategoryExists_ReturnsOk()
        {
            // Arrange
            var category = new Category { Id = 1, Name = "Laptops" };
            _mockCategoryService.Setup(s => s.GetCategoryById(1)).Returns(category);

            // Act
            var result = _controller.Get(1);

            // Assert
            var okResult = result as OkObjectResult;
            okResult.Should().NotBeNull();
            okResult!.StatusCode.Should().Be(200);
        }

        [Fact]
        public void GetById_WhenCategoryDoesNotExist_ReturnsNotFound()
        {
            // Arrange
            _mockCategoryService.Setup(s => s.GetCategoryById(999)).Returns((Category?)null);

            // Act
            var result = _controller.Get(999);

            // Assert
            var notFoundResult = result as NotFoundObjectResult;
            notFoundResult.Should().NotBeNull();
            notFoundResult!.StatusCode.Should().Be(404);
        }
    }
}
