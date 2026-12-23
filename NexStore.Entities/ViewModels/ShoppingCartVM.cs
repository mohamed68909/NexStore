

using NexStore.Entities.Models;

namespace NexStore.Entities.ViewModels
{
    public class ShoppingCartVM
    {
        public IEnumerable<ShoppingCart> CartsList { get; set; } = new List<ShoppingCart>();
    public OrderHeader OrderHeader { get; set; } = default!;
    public string? CouponCode { get; set; }
    public decimal Subtotal { get; set; }
    public decimal DiscountAmount { get; set; }
    public string? CouponMessage { get; set; }
}
}
