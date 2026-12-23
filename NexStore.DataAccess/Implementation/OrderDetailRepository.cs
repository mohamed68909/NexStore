using NexStore.DataAccess.Data;
using NexStore.Entities.Models;
using NexStore.Entities.Repositories;

namespace NexStore.DataAccess.Implementation

{
    public class OrderDetailRepository : GenericRepository<OrderDetail>, IOrderDetailRepository
    {
        private readonly ApplicationDbContext _context;
        public OrderDetailRepository(ApplicationDbContext context) : base(context)
        {
            _context = context;
        }

        public void Update(OrderDetail Orderdetail)
        {
            _context.OrderDetails.Update(Orderdetail);
        }
    }
}
