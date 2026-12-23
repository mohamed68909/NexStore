using NexStore.Entities.Models;
using NexStore.Entities.ViewModels;

public interface IProductService
{
    IEnumerable<Product> GetAllProducts();
    Product? GetProductById(int id);
    IEnumerable<Product> GetProductsByCategoryId(int categoryId);
    Task<PagedProductResult> SearchProductsAsync(string term, int? categoryId, int page, int pageSize);
    Task<IReadOnlyList<Product>> GetSellerProductsAsync(int sellerProfileId);
    Product AddSellerProduct(
        Product product,
        int sellerProfileId,
        Stream? imageStream,
        string? imageFileName,
        IReadOnlyList<(Stream Stream, string FileName)>? extraImages = null);
    Product? UpdateSellerProduct(
        int productId,
        int sellerProfileId,
        Product updatedProduct,
        Stream? imageStream,
        string? imageFileName,
        IReadOnlyList<(Stream Stream, string FileName)>? extraImages = null);
    bool ReviewSellerProduct(int productId, bool approve);
    ProductVM GetProductForCreate();
    ProductVM GetProductForEdit(int id);
    void AddProduct(ProductVM productVM, Stream? fileStream, string? fileName);
    void UpdateProduct(ProductVM productVM, Stream? fileStream, string? fileName);
    bool DeleteProduct(int id);
}
