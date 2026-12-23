

using NexStore.Entities.Models;

namespace NexStore.Entities.ViewModels
{
    public class OrderVM
    {
        public OrderHeader OrderHeader { get; set; } = default!;

        public IEnumerable<OrderDetail> OrderDetails { get; set; } = new List<OrderDetail>();
    }
}
