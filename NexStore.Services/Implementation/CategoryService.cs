
using NexStore.Entities.Models;
using NexStore.Entities.Repositories;
using NexStore.Services.Interfaces;

namespace NexStore.Services.Implementation
{
    public class CategoryService : ICategoryService
    {
        private readonly IUnitOfWork _unitOfWork;

        public CategoryService(IUnitOfWork unitOfWork)
        {
            _unitOfWork = unitOfWork;
        }

        public IEnumerable<Category> GetAllCategories()
        {
            return _unitOfWork.Category.GetAll();
        }

        // FIX 11: GetFirstorDefault → GetFirstOrDefault; FIX H-3: returns nullable Category?
        public Category? GetCategoryById(int id)
        {
            return _unitOfWork.Category.GetFirstOrDefault(x => x.Id == id);
        }

        public void CreateCategory(Category category)
        {
            _unitOfWork.Category.Add(category);
            _unitOfWork.Complete();
        }

        public void UpdateCategory(Category category)
        {
            _unitOfWork.Category.Update(category);

            foreach (var product in _unitOfWork.Product.GetAll(item => item.CategoryId == category.Id))
            {
                product.SearchText = string.Join(" ", new[] { product.Name, product.Description, category.Name }
                    .Where(value => !string.IsNullOrWhiteSpace(value)));
                _unitOfWork.Product.Update(product);
            }

            _unitOfWork.Complete();
        }

        public bool DeleteCategory(int id)
        {
            // FIX 11: GetFirstorDefault → GetFirstOrDefault
            var categoryInDb = _unitOfWork.Category.GetFirstOrDefault(x => x.Id == id);
            if (categoryInDb != null)
            {
                _unitOfWork.Category.Remove(categoryInDb);
                _unitOfWork.Complete();
                return true;
            }
            return false;
        }
    }
}
