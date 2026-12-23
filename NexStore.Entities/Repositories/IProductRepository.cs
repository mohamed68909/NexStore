
using NexStore.Entities.Models;

namespace NexStore.Entities.Repositories
{
    public interface IProductRepository : IGenericRepository<Product>
    {
        void Update(Product product);
    }
}
