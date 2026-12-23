using NexStore.Entities.Models;

namespace NexStore.Entities.ViewModels
{
    public class PagedProductResult
    {
        public List<Product> Items { get; set; } = new();
        public int TotalCount { get; set; }
        public int PageNumber { get; set; }
        public int PageSize { get; set; }
        public int TotalPages => PageSize == 0 ? 0 : (int)Math.Ceiling((double)TotalCount / PageSize);
    }
}
