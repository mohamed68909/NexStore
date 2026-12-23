

using Microsoft.AspNetCore.Mvc.ModelBinding.Validation;
using Microsoft.AspNetCore.Mvc.Rendering;
using NexStore.Entities.Models;

namespace NexStore.Entities.ViewModels
{
    public class ProductVM
    {
        public Product Product { get; set; } = default!;
        [ValidateNever]
        public IEnumerable<SelectListItem> CategoryList { get; set; } = Enumerable.Empty<SelectListItem>();
    }
}
