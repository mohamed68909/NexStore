using System;
using System.Collections.Generic;
using System.Linq;
using System.Linq.Expressions;
using FluentAssertions;
using Moq;
using NexStore.Entities.Models;
using NexStore.Entities.Repositories;
using NexStore.Services.Implementation;
using Xunit;

namespace NexStore.Tests.Services
{
    public class CategoryServiceTests
    {
        private readonly Mock<IUnitOfWork> _mockUow;
        private readonly CategoryService _categoryService;

        public CategoryServiceTests()
        {
            _mockUow = new Mock<IUnitOfWork> { DefaultValue = DefaultValue.Mock };
            _categoryService = new CategoryService(_mockUow.Object);
        }

        [Fact]
        public void GetAllCategories_ReturnsAllCategoriesFromRepository()
        {
            // Arrange
            var categories = new List<Category>
            {
                new Category { Id = 1, Name = "Laptops" },
                new Category { Id = 2, Name = "Phones" }
            };

            _mockUow.Setup(u => u.Category.GetAll(null, null, null))
                .Returns(categories);

            // Act
            var result = _categoryService.GetAllCategories();

            // Assert
            result.Should().HaveCount(2);
            result.Select(c => c.Name).Should().Contain(new[] { "Laptops", "Phones" });
        }

        [Fact]
        public void GetCategoryById_WhenExists_ReturnsCategory()
        {
            // Arrange
            var category = new Category { Id = 1, Name = "Laptops" };
            _mockUow.Setup(u => u.Category.GetFirstOrDefault(
                It.IsAny<Expression<Func<Category, bool>>>(),
                null))
                .Returns(category);

            // Act
            var result = _categoryService.GetCategoryById(1);

            // Assert
            result.Should().NotBeNull();
            result!.Id.Should().Be(1);
            result.Name.Should().Be("Laptops");
        }

        [Fact]
        public void GetCategoryById_WhenDoesNotExist_ReturnsNull()
        {
            // Arrange
            _mockUow.Setup(u => u.Category.GetFirstOrDefault(
                It.IsAny<Expression<Func<Category, bool>>>(),
                null))
                .Returns((Category?)null);

            // Act
            var result = _categoryService.GetCategoryById(999);

            // Assert
            result.Should().BeNull();
        }

        [Fact]
        public void CreateCategory_AddsCategoryAndSaves()
        {
            // Arrange
            var category = new Category { Name = "Accessories" };

            // Act
            _categoryService.CreateCategory(category);

            // Assert
            _mockUow.Verify(u => u.Category.Add(category), Times.Once);
            _mockUow.Verify(u => u.Complete(), Times.Once);
        }

        [Fact]
        public void DeleteCategory_WhenExists_RemovesAndReturnsTrue()
        {
            // Arrange
            var category = new Category { Id = 1, Name = "To Delete" };
            _mockUow.Setup(u => u.Category.GetFirstOrDefault(
                It.IsAny<Expression<Func<Category, bool>>>(),
                null))
                .Returns(category);

            // Act
            var result = _categoryService.DeleteCategory(1);

            // Assert
            result.Should().BeTrue();
            _mockUow.Verify(u => u.Category.Remove(category), Times.Once);
            _mockUow.Verify(u => u.Complete(), Times.Once);
        }

        [Fact]
        public void DeleteCategory_WhenDoesNotExist_ReturnsFalse()
        {
            // Arrange
            _mockUow.Setup(u => u.Category.GetFirstOrDefault(
                It.IsAny<Expression<Func<Category, bool>>>(),
                null))
                .Returns((Category?)null);

            // Act
            var result = _categoryService.DeleteCategory(999);

            // Assert
            result.Should().BeFalse();
            _mockUow.Verify(u => u.Category.Remove(It.IsAny<Category>()), Times.Never);
            _mockUow.Verify(u => u.Complete(), Times.Never);
        }
    }
}
